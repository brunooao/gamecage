// Desenha a cena do simulador por software, imitando o material e o pós-processamento.
// É uma APROXIMAÇÃO para conferir geometria, escala e composição: não é o Unity.
// Uso: dotnet run -c Release -- retrato <pasta de saída>
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

class Image
{
    public int W, H;
    public byte[] Data;

    // Leitor mínimo de PNG RGBA de 8 bits.
    public static Image Load(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var packed = new MemoryStream();
        var image = new Image();
        for (int at = 8; at < bytes.Length;)
        {
            int length = (bytes[at] << 24) | (bytes[at + 1] << 16) | (bytes[at + 2] << 8) | bytes[at + 3];
            string type = System.Text.Encoding.ASCII.GetString(bytes, at + 4, 4);
            if (type == "IHDR")
            {
                image.W = (bytes[at + 10] << 8) | bytes[at + 11];
                image.H = (bytes[at + 14] << 8) | bytes[at + 15];
            }
            if (type == "IDAT") packed.Write(bytes, at + 8, length);
            at += 12 + length;
        }
        packed.Position = 0;
        var raw = new MemoryStream();
        new ZLibStream(packed, CompressionMode.Decompress).CopyTo(raw);
        var source = raw.ToArray();
        int stride = image.W * 4;
        var data = image.Data = new byte[stride * image.H];
        for (int y = 0; y < image.H; y++)
        {
            int filter = source[y * (stride + 1)];
            for (int x = 0; x < stride; x++)
            {
                int value = source[y * (stride + 1) + 1 + x];
                int a = x >= 4 ? data[y * stride + x - 4] : 0;
                int b = y > 0 ? data[(y - 1) * stride + x] : 0;
                int c = x >= 4 && y > 0 ? data[(y - 1) * stride + x - 4] : 0;
                int predict = 0;
                if (filter == 1) predict = a;
                else if (filter == 2) predict = b;
                else if (filter == 3) predict = (a + b) / 2;
                else if (filter == 4)
                {
                    int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
                    predict = pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
                }
                data[y * stride + x] = (byte)(value + predict);
            }
        }
        return image;
    }

    public (float r, float a) Sample(float u, float v)
    {
        u -= MathF.Floor(u); v -= MathF.Floor(v);
        int x = Math.Min(W - 1, (int)(u * W)), y = Math.Min(H - 1, (int)((1 - v) * H));
        int i = (y * W + x) * 4;
        return (Data[i] / 255f, Data[i + 3] / 255f);
    }

    public Vector3 Normal(float u, float v)
    {
        u -= MathF.Floor(u); v -= MathF.Floor(v);
        int x = Math.Min(W - 1, (int)(u * W)), y = Math.Min(H - 1, (int)((1 - v) * H));
        int i = (y * W + x) * 4;
        return new Vector3(Data[i] / 127.5f - 1, Data[i + 1] / 127.5f - 1, Data[i + 2] / 127.5f - 1);
    }
}

static class Retrato
{
    class Tri { public Vector3[] P = new Vector3[3], N = new Vector3[3]; public Material M; public Vector3 Scale, Origin; public Quaternion Inverse, Rotation; public Vector3 Low; }

    static Dictionary<string, Image> textures = new Dictionary<string, Image>();
    static Mesh cube, sphere, cylinder;

    static Mesh Make(List<Vector3> v, List<int> t) => new Mesh { vertices = v.ToArray(), triangles = t.ToArray() };

    static void Primitives()
    {
        cube = Models.Chamfered(new Vector3(100, 100, 100));
        foreach (bool round in new[] { true, false })
        {
            var v = new List<Vector3>(); var t = new List<int>();
            const int a = 14, b = 10;
            for (int j = 0; j <= b; j++)
            for (int i = 0; i <= a; i++)
            {
                float u = i * 2 * MathF.PI / a;
                if (round) { float e = -MathF.PI / 2 + j * MathF.PI / b; v.Add(new Vector3(MathF.Cos(u) * MathF.Cos(e), MathF.Sin(e), MathF.Sin(u) * MathF.Cos(e)) * 0.5f); }
                else { float r = j == 0 || j == b ? 0 : 0.5f; float h = j <= 1 ? -1 : j >= b - 1 ? 1 : (j - b / 2f) / (b / 2f); v.Add(new Vector3(MathF.Cos(u) * r, h, MathF.Sin(u) * r)); }
            }
            for (int j = 0; j < b; j++)
            for (int i = 0; i < a; i++)
            {
                int p = j * (a + 1) + i, q = p + a + 1;
                t.AddRange(new[] { p, q, q + 1, p, q + 1, p + 1 });
            }
            if (round) sphere = Make(v, t); else cylinder = Make(v, t);
        }
    }

    static List<Tri> Collect()
    {
        var list = new List<Tri>();
        foreach (var go in GameObject.all)
        {
            if (!go.Active) continue;
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null || renderer is LineRenderer || !renderer.enabled || renderer.sharedMaterial == null) continue;
            // Somado à cena no Unity; aqui viraria uma placa preta.
            if (renderer.sharedMaterial.shaderName == "Shaft") continue;
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null) mesh = go.name == "Cube" ? cube : go.name == "Cylinder" || go.name == "Capsule" ? cylinder : sphere;
            var t = go.transform;
            Vector3 scale = t.lossyScale, origin = t.position;
            var rotation = t.rotation;
            var world = new Vector3[mesh.vertices.Length];
            var normals = new Vector3[mesh.vertices.Length];
            for (int i = 0; i < world.Length; i++) world[i] = origin + rotation * Vector3.Scale(scale, mesh.vertices[i]);
            // Normais suaves por índice; vértices não compartilhados ficam chapados.
            for (int i = 0; i < mesh.triangles.Length; i += 3)
            {
                int a = mesh.triangles[i], b = mesh.triangles[i + 1], c = mesh.triangles[i + 2];
                var n = Vector3.Cross(world[b] - world[a], world[c] - world[a]);
                if (mesh == sphere || mesh == cylinder)
                    if (Vector3.Dot(n, (world[a] + world[b] + world[c]) / 3 - origin) < 0) n = n * -1;
                normals[a] += n; normals[b] += n; normals[c] += n;
            }
            for (int i = 0; i < mesh.triangles.Length; i += 3)
            {
                var tri = new Tri { M = renderer.sharedMaterial, Scale = scale, Origin = origin, Rotation = rotation, Inverse = Quaternion.Inverse(rotation) };
                for (int k = 0; k < 3; k++) { int id = mesh.triangles[i + k]; tri.P[k] = world[id]; tri.N[k] = normals[id].normalized; }
                list.Add(tri);
            }
        }
        return list;
    }

    // Rasteriza guardando, por pixel, o triângulo e os pesos. project devolve (x, y, profundidade).
    static void Raster(List<Tri> tris, int w, int h, Func<Vector3, Vector3> view, float fx, float fy, bool ortho, float near,
        float[] depth, int[] ids, Vector3[] weights)
    {
        for (int i = 0; i < depth.Length; i++) { depth[i] = float.MaxValue; ids[i] = -1; }
        for (int t = 0; t < tris.Count; t++)
        {
            var tri = tris[t];
            // Recorte no plano próximo, preservando os pesos do triângulo original.
            var poly = new List<(Vector3 p, Vector3 w)>();
            var src = new (Vector3 p, Vector3 w)[] { (view(tri.P[0]), new Vector3(1, 0, 0)), (view(tri.P[1]), new Vector3(0, 1, 0)), (view(tri.P[2]), new Vector3(0, 0, 1)) };
            for (int i = 0; i < 3; i++)
            {
                var a = src[i]; var b = src[(i + 1) % 3];
                bool ina = ortho || a.p.z >= near, inb = ortho || b.p.z >= near;
                if (ina) poly.Add(a);
                if (ina != inb) { float k = (near - a.p.z) / (b.p.z - a.p.z); poly.Add((a.p + (b.p - a.p) * k, a.w + (b.w - a.w) * k)); }
            }
            for (int f = 1; f + 1 < poly.Count; f++)
            {
                var v = new[] { poly[0], poly[f], poly[f + 1] };
                var s = v.Select(q => ortho ? new Vector3(q.p.x * fx + w / 2f, h / 2f - q.p.y * fy, q.p.z)
                    : new Vector3(q.p.x / q.p.z * fx + w / 2f, h / 2f - q.p.y / q.p.z * fy, q.p.z)).ToArray();
                float area = (s[1].x - s[0].x) * (s[2].y - s[0].y) - (s[1].y - s[0].y) * (s[2].x - s[0].x);
                if (MathF.Abs(area) < 1e-6f) continue;
                int x0 = Math.Max(0, (int)Math.Min(s[0].x, Math.Min(s[1].x, s[2].x))), x1 = Math.Min(w - 1, (int)Math.Max(s[0].x, Math.Max(s[1].x, s[2].x)) + 1);
                int y0 = Math.Max(0, (int)Math.Min(s[0].y, Math.Min(s[1].y, s[2].y))), y1 = Math.Min(h - 1, (int)Math.Max(s[0].y, Math.Max(s[1].y, s[2].y)) + 1);
                for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float b0 = ((s[1].x - px) * (s[2].y - py) - (s[1].y - py) * (s[2].x - px)) / area;
                    float b1 = ((s[2].x - px) * (s[0].y - py) - (s[2].y - py) * (s[0].x - px)) / area;
                    float b2 = 1 - b0 - b1;
                    if (b0 < -1e-4f || b1 < -1e-4f || b2 < -1e-4f) continue;
                    float z;
                    if (ortho) z = b0 * s[0].z + b1 * s[1].z + b2 * s[2].z;
                    else
                    {
                        float iz = b0 / s[0].z + b1 / s[1].z + b2 / s[2].z;
                        z = 1 / iz;
                        b0 = b0 / s[0].z * z; b1 = b1 / s[1].z * z; b2 = b2 / s[2].z * z;
                    }
                    int at = y * w + x;
                    if (z >= depth[at]) continue;
                    depth[at] = z; ids[at] = t;
                    weights[at] = v[0].w * b0 + v[1].w * b1 + v[2].w * b2;
                }
            }
        }
    }

    static float Linear(float c) => MathF.Pow(Math.Max(0, c), 2.2f);
    static Vector3 Linear(Color c) => new Vector3(Linear(c.r), Linear(c.g), Linear(c.b));
    static Vector3 Mul(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
    static float Hash(float x, float y, float z) { float h = MathF.Sin(x * 127.1f + y * 311.7f + z * 74.7f) * 43758.5453f; return h - MathF.Floor(h); }

    public static void Render(string path, int w = 1280, int h = 720)
    {
        if (cube == null) Primitives();
        foreach (var name in new[] { "Rocha", "Metal", "Piso" })
            foreach (var kind in new[] { "_A", "_N" })
                if (!textures.ContainsKey(name + kind))
                    textures[name + kind] = Image.Load(Path.Combine(AppContext.BaseDirectory, "../../../../../Assets/Resources/Tex", name + kind + ".png"));

        var cam = Camera.main;
        var eye = cam.transform.position;
        var rotation = cam.transform.rotation;
        var inverse = Quaternion.Inverse(rotation);
        float fy = h / 2f / MathF.Tan(cam.fieldOfView * MathF.PI / 360), fx = fy;
        var tris = Collect();

        var depth = new float[w * h]; var ids = new int[w * h]; var weights = new Vector3[w * h];
        Raster(tris, w, h, p => inverse * (p - eye), fx, fy, false, 0.05f, depth, ids, weights);

        var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Where(l => l.intensity > 0.01f).ToArray();
        var sun = lights.First(l => l.type == LightType.Directional);
        var toSun = sun.transform.rotation * Vector3.back;

        // Mapa de sombra do sol.
        const int sm = 2048;
        var sunInverse = Quaternion.Inverse(sun.transform.rotation);
        var center = new Vector3(eye.x, 0, eye.z);
        float texel = sm / 56f;
        var shadow = new float[sm * sm];
        Raster(tris.Where(t => t.M.floats.GetValueOrDefault("_Glow") < 0.5f).ToList(), sm, sm, p => sunInverse * (p - center), texel, texel, true, 0, shadow, new int[sm * sm], new Vector3[sm * sm]);

        var color = new Vector3[w * h];
        var normal = new Vector3[w * h];
        var fog = Linear(RenderSettings.fogColor);
        var sky = Linear(RenderSettings.fogColor);
        var ambient = Linear(RenderSettings.ambientLight);
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                int at = y * w + x;
                var ray = rotation * new Vector3((x + 0.5f - w / 2f) / fx, (h / 2f - y - 0.5f) / fy, 1);
                if (ids[at] < 0)
                {
                    var d = ray.normalized;
                    float up = Mathf.Clamp01(d.y);
                    var c = sky * Mathf.Lerp(2.2f, 0.25f, MathF.Pow(up, 0.45f));
                    float cx = MathF.Floor(d.x * 220), cy = MathF.Floor(d.y * 220), cz = MathF.Floor(d.z * 220);
                    if (Hash(cx, cy, cz) > 0.9965f) c += Vector3.one * (0.5f + 2 * Hash(cx + 7, cy, cz)) * Mathf.Clamp01(d.y * 4);
                    color[at] = c;
                    continue;
                }
                var tri = tris[ids[at]];
                var bw = weights[at];
                var P = tri.P[0] * bw.x + tri.P[1] * bw.y + tri.P[2] * bw.z;
                var N = (tri.N[0] * bw.x + tri.N[1] * bw.y + tri.N[2] * bw.z).normalized;
                var m = tri.M;
                float glow = m.floats.GetValueOrDefault("_Glow"), metal = m.floats.GetValueOrDefault("_Metal"), tiling = m.floats.GetValueOrDefault("_Tiling", 1);
                var tint = Linear(m.color);
                float rough = 0.6f, ao = 1;
                var albedo = tint;
                if (m.skin != null)
                {
                    var prefix = m.skin.Substring(4, m.skin.Length - 6);
                    var A = textures[prefix + "_A"]; var D = textures[prefix + "_N"];
                    bool local = m.floats.GetValueOrDefault("_Local", 1) > 0.5f;
                    var object_ = tri.Inverse * (P - tri.Origin);
                    var p = (local ? object_ : object_ + tri.Origin) * tiling;
                    var n = tri.Inverse * N;
                    var k = new Vector3(n.x * n.x * n.x * n.x, n.y * n.y * n.y * n.y, n.z * n.z * n.z * n.z);
                    k = k / (k.x + k.y + k.z + 1e-6f);
                    var (ax, hx) = A.Sample(p.z, p.y); var (ay, hy) = A.Sample(p.x, p.z); var (az, hz) = A.Sample(p.x, p.y);
                    float value = Linear(ax) * k.x + Linear(ay) * k.y + Linear(az) * k.z;
                    float height = hx * k.x + hy * k.y + hz * k.z;
                    var tx = D.Normal(p.z, p.y); var ty = D.Normal(p.x, p.z); var tz = D.Normal(p.x, p.y);
                    var bumped = (n + new Vector3(0, tx.y, tx.x) * k.x + new Vector3(ty.x, 0, ty.y) * k.y + new Vector3(tz.x, tz.y, 0) * k.z).normalized;
                    N = tri.Rotation * bumped;
                    rough = D.Sample(p.z, p.y).a * k.x + D.Sample(p.x, p.z).a * k.y + D.Sample(p.x, p.y).a * k.z;
                    albedo = tint * Math.Min(1.5f, value * 2.7f);
                    ao = Mathf.Lerp(0.55f, 1, Mathf.Clamp01(height * 1.7f));
                    if (m.floats.GetValueOrDefault("_Edge") > 0)
                    {
                        float ex = MathF.Abs(object_.x / tri.Scale.x), ey = MathF.Abs(object_.y / tri.Scale.y), ez = MathF.Abs(object_.z / tri.Scale.z);
                        float middle = ex + ey + ez - Math.Max(ex, Math.Max(ey, ez)) - Math.Min(ex, Math.Min(ey, ez));
                        ao *= 1 - Mathf.Clamp01((middle - 0.3f) / 0.2f) * 0.5f;
                    }
                }
                normal[at] = N;
                var V = (eye - P).normalized;
                var diffuse = albedo * (1 - metal * 0.6f);
                var f0 = Vector3.Lerp(Vector3.one * 0.04f, albedo, metal);
                var result = Mul(diffuse + f0 * 0.3f, ambient) * ao * 1.3f;
                float gloss = 1 - rough, power = 4 + gloss * gloss * 200;
                void Shine(Vector3 L, Vector3 light)
                {
                    float nl = Mathf.Clamp01(Vector3.Dot(N, L));
                    if (nl <= 0) return;
                    float spec = MathF.Pow(Mathf.Clamp01(Vector3.Dot(N, (L + V).normalized)), power) * (power + 2) / 8;
                    result += Mul(diffuse + f0 * Math.Min(spec, 6) * gloss, light) * nl;
                }
                // Sombra com filtro 3x3.
                var sp = sunInverse * (P + N * 0.05f - center);
                int sx = (int)(sp.x * texel + sm / 2f), sy = (int)(sm / 2f - sp.y * texel);
                float lit = 0;
                for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                {
                    int qx = sx + i * 2, qy = sy + j * 2;
                    lit += qx < 0 || qy < 0 || qx >= sm || qy >= sm || sp.z <= shadow[qy * sm + qx] + 0.12f ? 1 / 9f : 0;
                }
                Shine(toSun, Linear(sun.color) * sun.intensity * 1.3f * lit);
                foreach (var light in lights)
                {
                    if (light == sun) continue;
                    var to = light.transform.position - P;
                    float d = to.magnitude;
                    if (d >= light.range) continue;
                    var L = to / d;
                    float q = d / light.range;
                    float fall = 1 / (1 + 25 * q * q) * Mathf.Clamp01((1 - q) * 4);
                    if (light.type == LightType.Spot)
                    {
                        float cos = Vector3.Dot(light.transform.rotation * Vector3.forward, L * -1);
                        float edge = MathF.Cos(light.spotAngle * MathF.PI / 360);
                        fall *= Mathf.Clamp01((cos - edge) / (1 - edge) * 2.5f);
                    }
                    Shine(L, Linear(light.color) * light.intensity * fall * 2.2f);
                }
                float rim = MathF.Pow(1 - Mathf.Clamp01(Vector3.Dot(V, N)), 3);
                float sparkle = 1;
                if (m.skin != null)
                {
                    var sp3 = (tri.Inverse * (P - tri.Origin)) * 9;
                    sparkle = 0.35f + (1 - (ao < 1 ? Mathf.Clamp01((ao - 0.55f) / 0.45f / 1.7f) : 0.7f)) * 1.1f + Mathf.Clamp01((Models.Noise(sp3, 1) - 0.55f) / 0.3f) * 0.9f;
                }
                result += tint * (glow * sparkle + rim * 0.12f);
                float thickness = RenderSettings.fogDensity * depth[at];
                float keep = MathF.Exp(-thickness);
                color[at] = result * keep + fog * (1 - keep);
            }
        });

        // Oclusão de ambiente, como no Post.shader.
        var occlusion = new float[w * h];
        Vector3 ViewPoint(int x, int y) { float z = depth[y * w + x]; return new Vector3((x + 0.5f - w / 2f) / fx * z, (h / 2f - y - 0.5f) / fy * z, z); }
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                int at = y * w + x;
                occlusion[at] = 1;
                if (ids[at] < 0 || depth[at] > 60) continue;
                var p = ViewPoint(x, y);
                var n = inverse * normal[at];
                float spin = Hash(x, y, 0) * 6.2831f, size = Math.Min(0.6f * fy / Math.Max(depth[at], 0.3f), h * 0.12f), sum = 0;
                for (int k = 0; k < 12; k++)
                {
                    float a = spin + k * 2.39996f, r = (k + 0.5f) / 12;
                    int qx = x + (int)(MathF.Cos(a) * r * size), qy = y + (int)(MathF.Sin(a) * r * size);
                    if (qx < 0 || qy < 0 || qx >= w || qy >= h || ids[qy * w + qx] < 0) continue;
                    var v = ViewPoint(qx, qy) - p;
                    float len = v.magnitude + 0.0001f;
                    sum += Math.Max(0, Vector3.Dot(n, v / len) - 0.12f) * Mathf.Clamp01(1.5f - len / 0.6f);
                }
                occlusion[at] = Mathf.Clamp01(1 - sum / 12 * 2.4f);
            }
        });

        // Luz espalhada no ar, a mesma conta do Post.shader.
        var lamps = lights.Where(l => l.type == LightType.Point && l.range >= 10 && (l.transform.position - eye).sqrMagnitude > 2)
            .OrderBy(l => (l.transform.position - eye).sqrMagnitude).Take(8)
            .Select(l => (at: inverse * (l.transform.position - eye), l.range, color: Linear(l.color) * l.intensity)).ToArray();
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                int at = y * w + x;
                var ray = new Vector3((x + 0.5f - w / 2f) / fx, (h / 2f - y - 0.5f) / fy, 1);
                float far = ids[at] < 0 ? 70 : Math.Min(70, depth[at] * ray.magnitude);
                var dir = ray.normalized;
                foreach (var lamp in lamps)
                {
                    float along = Vector3.Dot(dir, lamp.at);
                    float near = MathF.Sqrt(Math.Max(Vector3.Dot(lamp.at, lamp.at) - along * along, 0.04f));
                    float amount = (MathF.Atan((far - along) / near) + MathF.Atan(along / near)) / near;
                    float fade = Mathf.Clamp01(1 - near / lamp.range);
                    color[at] += lamp.color * (amount * fade * fade * 0.035f);
                }
            }
        });

        // Bloom em meia resolução.
        int bw2 = w / 4, bh = h / 4;
        var bloom = new Vector3[bw2 * bh];
        for (int y = 0; y < bh; y++)
        for (int x = 0; x < bw2; x++)
        {
            var c = color[y * 4 * w + x * 4];
            float l = Math.Max(c.x, Math.Max(c.y, c.z));
            bloom[y * bw2 + x] = c * (Math.Max(l - 0.85f, 0) / Math.Max(l, 0.001f));
        }
        for (int pass = 0; pass < 6; pass++)
        {
            var next = new Vector3[bw2 * bh];
            for (int y = 0; y < bh; y++)
            for (int x = 0; x < bw2; x++)
            {
                var sum = Vector3.zero;
                for (int k = -2; k <= 2; k++)
                    sum += pass % 2 == 0 ? bloom[y * bw2 + Math.Clamp(x + k, 0, bw2 - 1)] : bloom[Math.Clamp(y + k, 0, bh - 1) * bw2 + x];
                next[y * bw2 + x] = sum / 5;
            }
            bloom = next;
        }

        using var file = File.Create(path);
        file.Write(System.Text.Encoding.ASCII.GetBytes($"P6\n{w} {h}\n255\n"));
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            int at = y * w + x;
            float ao = (occlusion[at] + occlusion[Math.Max(0, at - 1)] + occlusion[Math.Max(0, at - w)] + occlusion[Math.Max(0, at - w - 1)]) / 4;
            var c = (color[at] * ao + bloom[Math.Min(bh - 1, y / 4) * bw2 + Math.Min(bw2 - 1, x / 4)] * 0.9f) * 1.12f;
            float Map(float v) => Mathf.Clamp01(v * (2.51f * v + 0.03f) / (v * (2.43f * v + 0.59f) + 0.14f));
            c = new Vector3(Map(c.x), Map(c.y), Map(c.z));
            float u = (x + 0.5f) / w - 0.5f, vv = (y + 0.5f) / h - 0.5f;
            c = c * (1 - (u * u + vv * vv) * 0.55f);
            byte Out(float v) => (byte)(MathF.Pow(Mathf.Clamp01(v), 1 / 2.2f) * 255 + 0.5f);
            file.WriteByte(Out(c.x)); file.WriteByte(Out(c.y)); file.WriteByte(Out(c.z));
        }
        Console.WriteLine($"{path}: {tris.Count} triângulos, {lights.Length} luzes");
    }
}

public static partial class Testes
{
    static void Portraits(string folder)
    {
        // Superfície.
        Fresh();
        Sim.Teleport(new Vector3(-5.5f, 1, -13.5f));
        Sim.Run(0.3f);
        Sim.Aim(new Vector3(3, -0.8f, 4));
        Sim.Run(1);
        Retrato.Render(Path.Combine(folder, "superficie.ppm"));

        // Monumentos erguidos depois de quatro guardiões.
        Fresh();
        Game.I.Save.bossTier = 4;
        Game.I.World.Build();
        Sim.Teleport(new Vector3(-9, 6, -20));
        Sim.Run(2);
        Sim.Teleport(new Vector3(-9, 6, -20));
        Sim.Aim(new Vector3(4, 4, 4));
        Sim.Run(1 / 60f);
        Retrato.Render(Path.Combine(folder, "monumentos.ppm"));

        // Um distrito visto do portão.
        Fresh();
        Sim.Teleport(new Vector3(17, 2.5f, -7));
        Sim.Run(0.3f);
        Sim.Teleport(new Vector3(21, 2, -4));
        Sim.Aim(new Vector3(33, 2.5f, 1));
        Sim.Run(1 / 60f);
        Retrato.Render(Path.Combine(folder, "distrito.ppm"));

        // Dentro da mina, no terceiro setor.
        Fresh();
        Game.I.Save.bossTier = 2;
        var world = Game.I.World;
        world.Build();
        Sim.Run(0.2f);
        for (int x = 4; x < 12; x++)
        for (int y = 16; y < 21; y++)
        for (int z = 4; z < 12; z++)
            if (!(x == 4 || x == 11 || z == 11) || y == 20 - 4)
                world.DamageAt(new Vector3Int(x, y, z), 1e9f, 0, false);
        Sim.Run(0.2f);
        Sim.Teleport(new Vector3(-2.5f, -19.5f, -2.5f));
        Sim.Run(0.6f);
        Sim.Aim(new Vector3(2, -19.5f, 3));
        Sim.Run(0.6f);
        Retrato.Render(Path.Combine(folder, "caverna.ppm"));

        // Elenco: inimigos, máquinas e o último guardião, posados lado a lado.
        Fresh();
        Game.I.Save.bossTier = 4;
        Game.I.Save.coal = 50;
        Sim.Teleport(new Vector3(0, 1, -13.5f));
        Sim.Run(0.3f);
        var boss = new GameObject("Boss").AddComponent<Boss>();
        var machines = new List<Machine>();
        for (int kind = 0; kind < 4; kind++)
        {
            var machine = new GameObject("Machine").AddComponent<Machine>();
            machine.transform.position = new Vector3(-3.3f + kind * 2.2f, 0.4f, -12.6f);
            machine.Data = new MachineData { kind = kind, position = machine.transform.position };
            machines.Add(machine);
        }
        for (int frame = 0; frame < 100; frame++)
        {
            boss.transform.position = new Vector3(0, 5.5f, 0);
            Sim.Run(1 / 60f);
        }
        Sim.Teleport(new Vector3(0, 1, -18));
        Sim.Aim(new Vector3(0, 2, -12));
        Sim.Run(1 / 60f);
        boss.transform.position = new Vector3(0, 5.5f, 0);
        // Criados só agora: na superfície o jogo remove inimigos.
        var cast = new List<GameObject>();
        for (int i = 0; i < 6; i++)
        {
            bool armored = i == 1;
            var color = new[] { new Color(1f, 0.2f, 0.45f), new Color(0.55f, 0.6f, 0.7f), new Color(0.5f, 0.9f, 0.2f), new Color(1f, 0.55f, 0.05f), new Color(0.3f, 0.9f, 1f), new Color(0.7f, 0.4f, 1f) }[i];
            var body = Game.Shape(armored ? PrimitiveType.Cube : PrimitiveType.Sphere, Vector3.zero, Vector3.one * (armored ? 1f : 0.7f), color, armored ? 0.15f : 0.5f, null, armored ? Skin.Metal : Skin.Rock);
            var enemy = body.AddComponent<Enemy>();
            body.AddComponent<Tail>().Build(color);
            enemy.Spitter = i == 2; enemy.Bomber = i == 3; enemy.Splitter = i == 4; enemy.Phantom = i == 5;
            body.AddComponent<Creature>().Build(enemy, color, armored);
            enemy.Health = 1000;
            cast.Add(body);
        }
        for (int i = 0; i < cast.Count; i++)
        {
            cast[i].transform.position = new Vector3(-4 + i * 1.6f, 2.5f, -11.5f);
            cast[i].transform.rotation = Quaternion.Euler(0, 180, 0);
            // Sem rodar quadros, eles ainda estariam no tamanho de quem acabou de surgir.
            cast[i].transform.localScale = Vector3.one * (i == 1 ? 1f : 0.7f);
        }
        Retrato.Render(Path.Combine(folder, "elenco.ppm"));

        // Automação: escavadeira trabalhando, extratores na borda e uma linha de esteiras.
        Fresh();
        Game.I.Save.coal = 50;
        Game.I.Save.laser = 20;
        Sim.Run(0.3f);
        Automacao(Machine.Excavator, new Vector3(0.5f, 0.2f, -6.5f));
        Automacao(Machine.Extractor, new Vector3(-5.5f, 0.2f, -13.5f));
        Automacao(Machine.Extractor, new Vector3(-8.5f, 0.2f, -12.5f));
        Automacao(Machine.Generator, new Vector3(5.5f, 0.2f, -12.5f));
        Automacao(Machine.Refinery, new Vector3(7.5f, 0.2f, -9.5f));
        for (int k = 0; k < 8; k++) Automacao(Machine.Belt, new Vector3(0.5f + k, 0.2f, -10.5f));
        Sim.Teleport(new Vector3(-6, 4.5f, -18));
        Sim.Run(12);
        Sim.Teleport(new Vector3(-6, 4.5f, -18));
        Sim.Aim(new Vector3(1, -1, -7));
        Sim.Run(1 / 60f);
        Retrato.Render(Path.Combine(folder, "automacao.ppm"));

        // Uma gruta de cada tipo, vista de dentro.
        foreach (var (kind, name) in new[] { (World.Crystal, "cristais"), (World.Fungus, "fungos"), (World.Lair, "ninho") })
        {
            Fresh();
            var gruta = Game.I.World;
            for (int i = 0; i < gruta.Caverns; i++)
                if (gruta.CavernKind(i) == kind)
                {
                    gruta.DamageAt(gruta.CavernWall(i), 1e9f, 0, false);
                    Sim.Run(1 / 60f);
                    var lamp = System.Array.Find(UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None), l => l.gameObject.name == "Luz da gruta").transform.position;
                    // Fica no ponto de ar mais afastado do centro e olha para ele.
                    Vector3 spot = lamp;
                    foreach (var side in new[] { new Vector3(1, 0, 0), new Vector3(-1, 0, 0), new Vector3(0, 0, 1), new Vector3(0, 0, -1),
                                                 new Vector3(0.7f, 0, 0.7f), new Vector3(-0.7f, 0, 0.7f), new Vector3(0.7f, 0, -0.7f), new Vector3(-0.7f, 0, -0.7f) })
                    for (float d = 0.25f; d < 5; d += 0.25f)
                    {
                        var p = lamp + side * d;
                        if (gruta.Solid(new Vector3Int(Mathf.FloorToInt(p.x + World.Size / 2f), Mathf.FloorToInt(-p.y), Mathf.FloorToInt(p.z + World.Size / 2f)))) break;
                        if ((p - lamp).sqrMagnitude > (spot - lamp).sqrMagnitude) spot = p;
                    }
                    var back = spot + (lamp - spot).normalized * 0.3f;
                    Sim.Teleport(back + Vector3.down * 0.6f);
                    Sim.Aim(lamp + (lamp - spot) + Vector3.down * 0.8f);
                    Sim.Run(1 / 60f);
                    Sim.Teleport(back + Vector3.down * 0.6f);
                    Sim.Aim(lamp + (lamp - spot) + Vector3.down * 0.8f);
                    Retrato.Render(Path.Combine(folder, name + ".ppm"));
                    break;
                }
        }
    }

    static void Automacao(int kind, Vector3 position)
    {
        var machine = new GameObject("Machine").AddComponent<Machine>();
        machine.transform.position = position;
        machine.Data = new MachineData { kind = kind, position = position, direction = 1 };
    }
}
