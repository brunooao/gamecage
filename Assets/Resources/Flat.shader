Shader "CoreBreaker/Flat" {
  Properties {
    _Color("Color", Color) = (1,1,1,1)
    _Glow("Glow", Range(0,2)) = 0
    _Edge("Edge occlusion", Range(0,1)) = 0
  }
  SubShader {
    Tags { "RenderType"="Opaque" }
    CGPROGRAM
    #pragma surface surf Standard fullforwardshadows vertex:vert
    #pragma target 3.0
    fixed4 _Color; half _Glow, _Edge;

    struct Input { float3 worldPos; float3 worldNormal; float3 viewDir; float3 objPos; INTERNAL_DATA };

    void vert(inout appdata_full v, out Input o) {
      UNITY_INITIALIZE_OUTPUT(Input, o);
      o.objPos = v.vertex.xyz;
    }

    float hash(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }

    // Ruído procedural: dispensa texturas.
    float noise(float3 p) {
      float3 i = floor(p), f = frac(p);
      f = f * f * (3 - 2 * f);
      return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x),
                       lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                  lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x),
                       lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
    }
    float rock(float3 p) { return noise(p * 3) * 0.65 + noise(p * 11) * 0.35; }

    void surf(Input IN, inout SurfaceOutputStandard o) {
      o.Normal = float3(0, 0, 1);
      float3 n = WorldNormalVector(IN, o.Normal);
      float3 t = WorldNormalVector(IN, float3(1, 0, 0));
      float3 b = WorldNormalVector(IN, float3(0, 1, 0));
      float3 p = IN.worldPos;
      float h = rock(p);

      // Relevo (normal mapping calculado a partir do ruído).
      float e = 0.04;
      float3 grad = float3(rock(p + float3(e,0,0)) - h, rock(p + float3(0,e,0)) - h, rock(p + float3(0,0,e)) - h) / e;
      float3 bumped = normalize(n - (grad - n * dot(grad, n)) * 0.18);
      o.Normal = normalize(float3(dot(bumped, t), dot(bumped, b), dot(bumped, n)));

      // Oclusão nas arestas dos blocos.
      float3 a = abs(IN.objPos);
      float middle = a.x + a.y + a.z - max(a.x, max(a.y, a.z)) - min(a.x, min(a.y, a.z));
      float ao = 1 - _Edge * smoothstep(0.34, 0.5, middle) * 0.6;

      o.Albedo = _Color.rgb * (0.65 + h * 0.7) * ao;
      o.Smoothness = saturate(noise(p * 5) * 0.4 + _Glow * 0.4);
      o.Metallic = _Glow > 0 ? 0.35 : 0;
      o.Occlusion = ao;

      // Contorno de Fresnel e brilho irregular nos minérios.
      float rim = pow(1 - saturate(dot(normalize(IN.viewDir), o.Normal)), 3);
      float sparkle = 0.35 + smoothstep(0.45, 0.8, noise(p * 7)) * 1.8;
      o.Emission = _Color.rgb * (_Glow * sparkle + rim * 0.25);
    }
    ENDCG
  }
  Fallback "Diffuse"
}
