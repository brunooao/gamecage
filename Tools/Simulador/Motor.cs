// Imitação mínima do Unity, só o suficiente para executar o jogo fora do editor.
// Não desenha nada: serve para achar exceções e erros de lógica.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace UnityEngine
{
    public class Object
    {
        public string name;
        internal bool dead;
        static readonly List<Object> doomed = new List<Object>();
        public static void Destroy(Object o, float t = 0) { if (!ReferenceEquals(o, null) && !o.dead) doomed.Add(o); }
        public static T[] FindObjectsByType<T>(FindObjectsSortMode m) where T : Object
        {
            var list = new List<T>();
            foreach (var go in GameObject.all)
                foreach (var c in go.components)
                    if (c is T t && !c.dead) list.Add(t);
            return list.ToArray();
        }
        public static implicit operator bool(Object o) => !ReferenceEquals(o, null) && !o.dead;
        public static bool operator ==(Object a, Object b)
        {
            bool x = ReferenceEquals(a, null) || a.dead, y = ReferenceEquals(b, null) || b.dead;
            return x || y ? x && y : ReferenceEquals(a, b);
        }
        public static bool operator !=(Object a, Object b) => !(a == b);

        // Fim do quadro: aplica as destruições, como o Unity.
        internal static void Flush()
        {
            while (doomed.Count > 0)
            {
                var batch = doomed.ToArray();
                doomed.Clear();
                foreach (var o in batch)
                {
                    if (o is GameObject go) go.Kill();
                    else if (o is Component c) { c.Kill(); c.gameObject.components.Remove(c); }
                    o.dead = true;
                }
            }
        }
    }
    public enum FindObjectsSortMode { None }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform;
        public string tag { get => gameObject.tag; set => gameObject.tag = value; }
        public T GetComponent<T>() => gameObject.GetComponent<T>();
        public T GetComponentInParent<T>()
        {
            for (var t = transform; !ReferenceEquals(t, null); t = t.parent)
            {
                var c = t.gameObject.GetComponent<T>();
                if (c != null) return c;
            }
            return default;
        }
        public T[] GetComponentsInChildren<T>()
        {
            var list = new List<T>();
            void Walk(Transform t)
            {
                foreach (var c in t.gameObject.components) if (c is T match) list.Add(match);
                foreach (var child in t.children) Walk(child);
            }
            Walk(transform);
            return list.ToArray();
        }
        public T GetComponentInChildren<T>()
        {
            var c = GetComponent<T>();
            if (c != null) return c;
            foreach (var child in transform.children)
            {
                c = child.GetComponentInChildren<T>();
                if (c != null) return c;
            }
            return default;
        }
        internal virtual void Kill() { dead = true; }
    }

    public class Behaviour : Component { public bool enabled = true; }

    public class MonoBehaviour : Behaviour
    { public bool useGUILayout; 
        internal bool started;
        internal static readonly List<MonoBehaviour> live = new List<MonoBehaviour>();
        static readonly Dictionary<(Type, string), MethodInfo> methods = new Dictionary<(Type, string), MethodInfo>();
        public static readonly Dictionary<string, int> Errors = new Dictionary<string, int>();

        internal void Call(string method)
        {
            var key = (GetType(), method);
            if (!methods.TryGetValue(key, out var info))
                methods[key] = info = GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
            if (info == null) return;
            try { info.Invoke(this, null); }
            catch (TargetInvocationException e)
            {
                var inner = e.InnerException;
                string where = inner.StackTrace?.Split('\n')[0].Trim();
                string text = $"{GetType().Name}.{method}: {inner.GetType().Name} {inner.Message} {where}";
                Errors.TryGetValue(text, out int n);
                Errors[text] = n + 1;
            }
        }

        internal override void Kill()
        {
            if (dead) return;
            Call("OnDisable");
            Call("OnDestroy");
            dead = true;
            live.Remove(this);
        }
    }

    public class GameObject : Object
    {
        internal static readonly List<GameObject> all = new List<GameObject>();
        internal readonly List<Component> components = new List<Component>();
        public Transform transform;
        public string tag = "";
        public bool activeSelf = true;
        public GameObject(string n = "")
        {
            name = n;
            transform = new Transform { gameObject = this };
            transform.transform = transform;
            all.Add(this);
        }
        public bool Active => activeSelf && (ReferenceEquals(transform.parent, null) || transform.parent.gameObject.Active);
        public void SetActive(bool v) => activeSelf = v;
        public T AddComponent<T>() where T : Component
        {
            foreach (RequireComponent r in typeof(T).GetCustomAttributes(typeof(RequireComponent), true))
                if (components.Find(c => r.Type.IsInstanceOfType(c)) is null) Add((Component)Activator.CreateInstance(r.Type));
            return (T)Add((Component)Activator.CreateInstance(typeof(T)));
        }
        internal Component Add(Component c)
        {
            c.gameObject = this;
            c.transform = transform;
            components.Add(c);
            if (c is Collider col) Physics.colliders.Add(col);
            if (c is Camera cam) Camera.all.Add(cam);
            if (c is MonoBehaviour m) { MonoBehaviour.live.Add(m); m.Call("Awake"); m.Call("OnEnable"); }
            return c;
        }
        public T GetComponent<T>()
        {
            foreach (var c in components) if (!c.dead && c is T t) return t;
            return default;
        }
        public static GameObject CreatePrimitive(PrimitiveType t)
        {
            var go = new GameObject(t.ToString());
            go.Add(new MeshFilter());
            go.Add(new Renderer());
            go.Add(t == PrimitiveType.Cube ? new BoxCollider() : (Collider)new SphereCollider());
            return go;
        }
        internal void Kill()
        {
            if (dead) return;
            foreach (var child in transform.children.ToArray()) child.gameObject.Kill();
            foreach (var c in components) c.Kill();
            components.Clear();
            transform.parent?.children.Remove(transform);
            dead = true;
            transform.dead = true;
            all.Remove(this);
        }
    }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }

    public class Transform : Component
    {
        public Transform parent;
        internal readonly List<Transform> children = new List<Transform>();
        public Vector3 localPosition, localScale = Vector3.one;
        public Quaternion localRotation = Quaternion.identity;
        public Vector3 lossyScale => ReferenceEquals(parent, null) ? localScale : Vector3.Scale(parent.lossyScale, localScale);
        public Quaternion rotation
        {
            get => ReferenceEquals(parent, null) ? localRotation : parent.rotation * localRotation;
            set => localRotation = ReferenceEquals(parent, null) ? value : Quaternion.Inverse(parent.rotation) * value;
        }
        public Vector3 position
        {
            get => ReferenceEquals(parent, null) ? localPosition : parent.position + parent.rotation * Vector3.Scale(parent.lossyScale, localPosition);
            set
            {
                if (ReferenceEquals(parent, null)) { localPosition = value; return; }
                var v = Quaternion.Inverse(parent.rotation) * (value - parent.position);
                var s = parent.lossyScale;
                localPosition = new Vector3(v.x / s.x, v.y / s.y, v.z / s.z);
            }
        }
        public Vector3 right => rotation * Vector3.right;
        public Vector3 up => rotation * Vector3.up;
        public Vector3 InverseTransformPoint(Vector3 p) => p - position;
        public Vector3 forward => rotation * Vector3.forward;
        public void SetParent(Transform p, bool worldStays)
        {
            var pos = position;
            parent?.children.Remove(this);
            parent = p;
            p?.children.Add(this);
            if (worldStays) position = pos;
        }
        public void LookAt(Vector3 target) => rotation = Quaternion.LookRotation(target - position);
        public void Rotate(float x, float y, float z) => localRotation = localRotation * Quaternion.Euler(x, y, z);
        public void Rotate(Vector3 axis, float angle) => localRotation = localRotation * Quaternion.AngleAxis(angle, axis);
        public Vector3 TransformPoint(float x, float y, float z) => position + rotation * Vector3.Scale(lossyScale, new Vector3(x, y, z));
    }

    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero => new Vector2(0, 0);
        [JsonIgnore] public float magnitude => MathF.Sqrt(x * x + y * y);
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y);
        public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 operator *(Vector2 a, float b) => new Vector2(a.x * b, a.y * b);
        public static Vector2 operator /(Vector2 a, float b) => new Vector2(a.x / b, a.y / b);
        public static Vector2 ClampMagnitude(Vector2 v, float m) => v.magnitude > m ? v * (m / v.magnitude) : v;
        public static float Distance(Vector2 a, Vector2 b) => (a - b).magnitude;
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 right => new Vector3(1, 0, 0);
        public static Vector3 left => new Vector3(-1, 0, 0);
        public static Vector3 forward => new Vector3(0, 0, 1);
        public static Vector3 back => new Vector3(0, 0, -1);
        [JsonIgnore] public float sqrMagnitude => x * x + y * y + z * z;
        [JsonIgnore] public float magnitude => MathF.Sqrt(sqrMagnitude);
        [JsonIgnore] public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 ClampMagnitude(Vector3 v, float m) => v.magnitude > m ? v.normalized * m : v;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float d) { var v = b - a; float m = v.magnitude; return m <= d || m == 0 ? b : a + v / m * d; }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float b) => new Vector3(a.x * b, a.y * b, a.z * b);
        public static Vector3 operator *(float b, Vector3 a) => a * b;
        public static Vector3 operator /(Vector3 a, float b) => new Vector3(a.x / b, a.y / b, a.z / b);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-9f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override string ToString() => $"({x:0.0},{y:0.0},{z:0.0})";
    }

    public struct Vector3Int
    {
        public int x, y, z;
        public Vector3Int(int x, int y, int z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3Int zero => new Vector3Int(0, 0, 0);
        public static Vector3Int left => new Vector3Int(-1, 0, 0);
        public static Vector3Int right => new Vector3Int(1, 0, 0);
        public static Vector3Int up => new Vector3Int(0, 1, 0);
        public static Vector3Int down => new Vector3Int(0, -1, 0);
        [JsonIgnore] public float magnitude => MathF.Sqrt(x * x + y * y + z * z);
        public static Vector3Int operator +(Vector3Int a, Vector3Int b) => new Vector3Int(a.x + b.x, a.y + b.y, a.z + b.z);
        public static bool operator ==(Vector3Int a, Vector3Int b) => a.x == b.x && a.y == b.y && a.z == b.z;
        public static bool operator !=(Vector3Int a, Vector3Int b) => !(a == b);
    }

    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }

    public struct Color
    {
        public float r, g, b, a;
        public Color linear => this;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color red => new Color(1, 0, 0);
        public static Color white => new Color(1, 1, 1);
        public static Color black => new Color(0, 0, 0);
        public static Color gray => new Color(0.5f, 0.5f, 0.5f);
        public static Color magenta => new Color(1, 0, 1);
        public static Color yellow => new Color(1, 0.92f, 0.016f);
        public static Color Lerp(Color x, Color y, float t) => new Color(Mathf.Lerp(x.r, y.r, t), Mathf.Lerp(x.g, y.g, t), Mathf.Lerp(x.b, y.b, t));
        [JsonIgnore] public float maxColorComponent => Math.Max(r, Math.Max(g, b));
        public static Color operator *(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a * f);
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion AngleAxis(float degrees, Vector3 axis)
        {
            var n = axis.normalized;
            float h = degrees * MathF.PI / 360, s = MathF.Sin(h);
            return new Quaternion(n.x * s, n.y * s, n.z * s, MathF.Cos(h));
        }
        public static Quaternion Euler(float x, float y, float z) =>
            AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
            a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x,
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            var t = Vector3.Cross(u, v) * 2;
            return v + t * q.w + Vector3.Cross(u, t);
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t);
            float sign = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0 ? -1 : 1;
            var q = new Quaternion(Mathf.Lerp(a.x, b.x * sign, t), Mathf.Lerp(a.y, b.y * sign, t), Mathf.Lerp(a.z, b.z * sign, t), Mathf.Lerp(a.w, b.w * sign, t));
            float m = MathF.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m);
        }
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static Quaternion FromToRotation(Vector3 from, Vector3 to)
        {
            var a = from.normalized; var b = to.normalized;
            var axis = Vector3.Cross(a, b);
            float angle = MathF.Acos(Mathf.Clamp(Vector3.Dot(a, b), -1, 1)) * 180 / MathF.PI;
            if (axis.sqrMagnitude < 1e-8f) axis = Vector3.right;
            return AngleAxis(angle, axis);
        }
        public static Quaternion LookRotation(Vector3 f)
        {
            if (f.sqrMagnitude < 1e-10f) return identity;
            var n = f.normalized;
            float yaw = MathF.Atan2(n.x, n.z) * 180 / MathF.PI;
            float pitch = -MathF.Asin(Mathf.Clamp(n.y, -1, 1)) * 180 / MathF.PI;
            return Euler(pitch, yaw, 0);
        }
    }

    public static class Mathf
    {
        public const float PI = MathF.PI, Deg2Rad = MathF.PI / 180, Rad2Deg = 180 / MathF.PI;
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float DeltaAngle(float a, float b) { float d = (b - a) % 360; return d > 180 ? d - 360 : d < -180 ? d + 360 : d; }
        public static float Min(float a, float b) => Math.Min(a, b);
        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static float Abs(float a) => Math.Abs(a);
        public static int Abs(int a) => Math.Abs(a);
        public static float Sin(float a) => MathF.Sin(a);
        public static float Cos(float a) => MathF.Cos(a);
        public static float Pow(float a, float b) => MathF.Pow(a, b);
        public static float Floor(float a) => MathF.Floor(a);
        public static float Repeat(float a, float b) => a - MathF.Floor(a / b) * b;
        public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
        public static int FloorToInt(float a) => (int)MathF.Floor(a);
        public static int RoundToInt(float a) => (int)MathF.Round(a);
        public static float MoveTowards(float a, float b, float d) => Math.Abs(b - a) <= d ? b : a + Math.Sign(b - a) * d;
    }

    public static class Random
    {
        public static System.Random Source = new System.Random(1);
        public static float value => (float)Source.NextDouble();
        public static Vector2 insideUnitCircle { get { float a = value * MathF.PI * 2, r = MathF.Sqrt(value); return new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r); } }
        public static float Range(float a, float b) => a + (b - a) * value;
        public static int Range(int a, int b) => Source.Next(a, b);
        public static Vector3 onUnitSphere
        {
            get
            {
                while (true)
                {
                    var v = new Vector3(Range(-1f, 1f), Range(-1f, 1f), Range(-1f, 1f));
                    float m = v.magnitude;
                    if (m > 0.01f && m <= 1) return v / m;
                }
            }
        }
        public static Vector3 insideUnitSphere => onUnitSphere * MathF.Cbrt(value);
    }

    public class Mesh : Object { public Vector3[] vertices; public Vector2[] uv; public int[] triangles; public void RecalculateNormals() { } public void RecalculateTangents() { } public void MarkDynamic() { } public Bounds bounds; public void RecalculateBounds() { } }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component { public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode; public Material material, sharedMaterial; public bool enabled = true; }
    public class MeshRenderer : Renderer { }
    public class LineRenderer : Renderer { public float widthMultiplier; public int positionCount; public void SetPosition(int i, Vector3 p) { } }
    public struct Bounds { public Bounds(Vector3 center, Vector3 size) { } }
    public class Shader : Object { public static void SetGlobalFloat(string n, float v) { } public static void SetGlobalColor(string n, Color v) { } public static Vector4 crack; public static void SetGlobalVector(string n, Vector4 v) { if (n == "_Crack") crack = v; }  }
    public class Material : Object { public bool enableInstancing; public Color color; public readonly Dictionary<string, float> floats = new Dictionary<string, float>(); public string skin, shaderName; public Material(Shader s) { shaderName = s?.name; } public void SetColor(string n, Color v) { } public void SetVectorArray(string n, Vector4[] v) { }
        public void SetFloat(string n, float v) => floats[n] = v; public void SetTexture(string n, Texture t) { if (n == "_MainTex" && t != null) skin = t.name; } }
    public enum RenderTextureFormat { Default, DefaultHDR }
    public class Texture : Object { }
    public class RenderTexture : Texture { public int width, height, antiAliasing; public RenderTextureFormat format; public RenderTexture() { } public RenderTexture(int w, int h, int d, RenderTextureFormat f) { width = w; height = h; } public void Release() { } public static RenderTexture GetTemporary(int w, int h, int d, RenderTextureFormat f) => new RenderTexture(); public static RenderTexture GetTemporary(int w, int h, int d) => new RenderTexture(); public static void ReleaseTemporary(RenderTexture r) { } }
    public class Texture2D : Texture { public Texture2D() { } public Texture2D(int w, int h) { } public void SetPixel(int x, int y, Color c) { } public void Apply() { } public static Texture2D blackTexture; public static Texture2D whiteTexture = new Texture2D(); }
    public static class Graphics { public static void Blit(Texture s, RenderTexture d) { } public static void Blit(Texture s, RenderTexture d, Material m, int pass) { } }
    public enum ShadowQuality { All, Disable }
    public static class QualitySettings { public static int globalTextureMipmapLimit, vSyncCount; public static ShadowQuality shadows; public static int pixelLightCount, antiAliasing; public static AnisotropicFiltering anisotropicFiltering; public static float shadowDistance; public static ShadowResolution shadowResolution; public static int shadowCascades; }
    public enum ShadowResolution { Low, VeryHigh, High }
    public static class Resources { public static T Load<T>(string p) where T : Object { var o = (T)Activator.CreateInstance(typeof(T)); o.name = p; return o; } }
    public class Camera : Behaviour
    { public Matrix4x4 worldToCameraMatrix;
        internal static readonly List<Camera> all = new List<Camera>();
        public static Camera main => all.Find(c => !c.dead && c.tag == "MainCamera");
        public CameraClearFlags clearFlags; public Color backgroundColor; public float farClipPlane; public bool allowMSAA; public DepthTextureMode depthTextureMode; public float nearClipPlane, fieldOfView = 75; public bool allowHDR;
        public RenderTexture targetTexture; public int cullingMask; public float depth; public Vector3 WorldToViewportPoint(Vector3 p) { var s = WorldToScreenPoint(p); return new Vector3(0.5f, 0.5f, s.z); } public Vector3 WorldToScreenPoint(Vector3 p) { var v = Quaternion.Inverse(transform.rotation) * (p - transform.position); return new Vector3(640, 360, v.z); }
    }
    public enum CameraClearFlags { SolidColor, Skybox, Nothing }
    public enum DepthTextureMode { None = 0, Depth = 1, DepthNormals = 2, MotionVectors = 4 }
    public enum AnisotropicFiltering { ForceEnable }
    public class Light : Behaviour { public LightType type; public LightShadows shadows; public float intensity, range, spotAngle; public Color color; }
    public enum LightType { Directional, Spot, Point }
    public enum LightShadows { None, Soft }
    public enum CubemapFace { PositiveX, NegativeX, PositiveY, NegativeY, PositiveZ, NegativeZ }
    public enum TextureFormat { RGBA32 }
    public class Cubemap : Texture { public Cubemap(int size, TextureFormat format, bool mips) { } public void SetPixel(CubemapFace face, int x, int y, Color c) { } public void Apply() { } }
    public enum EventType { Repaint, Layout }
    public class Event { public static Event current = new Event(); public EventType type = EventType.Repaint; public Vector2 mousePosition; }
    public static class RenderSettings { public static Rendering.DefaultReflectionMode defaultReflectionMode; public static Texture customReflectionTexture; public static Rendering.AmbientMode ambientMode; public static Color ambientLight, fogColor; public static bool fog; public static Material skybox; public static FogMode fogMode; public static float fogDensity; }
    public enum FogMode { Exponential }
    public class AudioListener : Behaviour { public static float volume = 1; }
    public static class PlayerPrefs
    {
        static readonly Dictionary<string, float> values = new Dictionary<string, float>();
        public static int GetInt(string k, int d) => (int)GetFloat(k, d); public static void SetInt(string k, int v) => SetFloat(k, v);
        public static float GetFloat(string k, float d) => values.TryGetValue(k, out var v) ? v : d;
        public static void SetFloat(string k, float v) => values[k] = v;
        static readonly Dictionary<string, string> texts = new Dictionary<string, string>();
        public static string GetString(string k, string d) => texts.TryGetValue(k, out var v) ? v : d; public static void SetString(string k, string v) => texts[k] = v;
        public static void DeleteAll() { values.Clear(); texts.Clear(); }
    }
    public class AudioSource : Behaviour { public void PlayOneShot(AudioClip c, float v) { } public AudioClip clip; public bool loop; public float volume, pitch, spatialBlend, dopplerLevel, minDistance, maxDistance; public AudioRolloffMode rolloffMode; public void Play() { } }
    public enum AudioRolloffMode { Logarithmic, Linear, Custom }
    public class AudioClip : Object { public static AudioClip Create(string n, int l, int c, int f, bool s) => new AudioClip(); public bool SetData(float[] d, int o) => true; }
    public static class Time { public static float deltaTime, time, unscaledTime, unscaledDeltaTime, timeScale = 1; }
    public static class Cursor { public static CursorLockMode lockState; public static bool visible; }
    public enum CursorLockMode { None, Locked }
    public static class SystemInfo { public static string graphicsDeviceName = "Teste"; public static int graphicsMemorySize = 8000; }
    public class Display { public static Display main = new Display(); public int systemWidth = 1920, systemHeight = 1080; }
    public enum FullScreenMode { FullScreenWindow, ExclusiveFullScreen, Windowed }
    public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } }
    public struct RefreshRate { public double value => 60; }
    public struct Resolution { public int width, height; public RefreshRate refreshRateRatio; }
    public struct DisplayInfo { }

    public static class Screen { public static void SetResolution(int w, int h, FullScreenMode mode, RefreshRate rate) { } public static Resolution currentResolution; public static Resolution[] resolutions = new Resolution[0]; public static void GetDisplayLayout(System.Collections.Generic.List<DisplayInfo> l) { } public static void MoveMainWindowTo(in DisplayInfo d, Vector2Int p) { } public static int width = 1280, height = 720; }
    public struct Rect { public float x, y, width, height; public Rect(float x, float y, float w, float h) { this.x = x; this.y = y; width = w; height = h; } }
    public class GUIStyleState { public Color textColor; public Texture2D background; }
    public class GUIStyle
    {
        public GUIStyle() { }
        public GUIStyle(GUIStyle o) { }
        public int fontSize; public TextAnchor alignment; public FontStyle fontStyle;
        public GUIStyleState normal = new GUIStyleState(), hover = new GUIStyleState(), active = new GUIStyleState();
    }
    public enum TextAnchor { UpperLeft, MiddleCenter }
    public enum FontStyle { Normal, Bold }
    public struct Matrix4x4 { public Vector3 MultiplyPoint(Vector3 v) => v; public static Matrix4x4 Scale(Vector3 v) => default; }
    public class GUISkin { public GUIStyle label = new GUIStyle(); }
    public static class GUI
    {
        public static Matrix4x4 matrix;
        public static bool enabled = true;
        public static Color color;
        public static GUISkin skin = new GUISkin();
        public static string Click; // começo do texto do botão que o teste quer apertar
        public static readonly List<string> Drawn = new List<string>();
        public static void Label(Rect r, string t, GUIStyle s) => Drawn.Add(t);
        public static bool Button(Rect r, string t, GUIStyle s)
        {
            Drawn.Add(t);
            if (!enabled || Click == null || !t.StartsWith(Click)) return false;
            Click = null;
            return true;
        }
        public static float HorizontalSlider(Rect r, float v, float a, float b) => v;
        public static void DrawTexture(Rect r, Texture t) { }
    }
    public static class Application { public static int targetFrameRate; public static string persistentDataPath; public static bool isEditor; public static void Quit() {} }
    public static class JsonUtility
    {
        static readonly JsonSerializerOptions options = new JsonSerializerOptions { IncludeFields = true };
        public static T FromJson<T>(string s) => JsonSerializer.Deserialize<T>(s, options);
        public static string ToJson(object o) => JsonSerializer.Serialize(o, o.GetType(), options);
    }
    public static class Debug { public static void Log(object o) { } public static void LogWarning(object o) => Console.WriteLine("aviso: " + o); }
    public class RequireComponent : Attribute { public Type Type; public RequireComponent(Type t) { Type = t; } }
    public enum RuntimeInitializeLoadType { AfterSceneLoad }
    public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public enum KeyCode { A, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z, Alpha0, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9, Space, LeftShift, RightShift, LeftControl, RightControl, LeftAlt, Tab, Return, Backspace, UpArrow, DownArrow, LeftArrow, RightArrow, Escape, F3, F4 }
    public static class Input
    {
        public static readonly HashSet<KeyCode> Held = new HashSet<KeyCode>(), Pressed = new HashSet<KeyCode>();
        public static bool Mouse0, Mouse1, Mouse1Down;
        public static float GetAxisRaw(string a) =>
            a == "Horizontal" ? (Held.Contains(KeyCode.D) ? 1 : 0) - (Held.Contains(KeyCode.A) ? 1 : 0)
            : a == "Vertical" ? (Held.Contains(KeyCode.W) ? 1 : 0) - (Held.Contains(KeyCode.S) ? 1 : 0) : 0;
        public static bool GetKeyDown(KeyCode k) => Pressed.Contains(k);
        public static bool GetKey(KeyCode k) => Held.Contains(k) || Pressed.Contains(k);
        public static bool GetMouseButton(int b) => b == 0 ? Mouse0 : b == 1 && Mouse1;
        public static bool GetMouseButtonDown(int b) => b == 1 && Mouse1Down;

    }
}

namespace UnityEngine.Rendering { public enum DefaultReflectionMode { Skybox, Custom } public enum AmbientMode { Flat } public enum ShadowCastingMode { Off, On } }
