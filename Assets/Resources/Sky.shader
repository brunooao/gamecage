// Céu do planeta: gradiente na cor do setor, estrelas e nebulosa.
Shader "CoreBreaker/Sky" {
  Properties { _Color("Horizonte", Color) = (0.05,0.08,0.12,1) }
  SubShader {
    Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
    Cull Off ZWrite Off
    Pass {
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      fixed4 _Color;
      struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
      V vert(float4 v : POSITION) { V o; o.pos = UnityObjectToClipPos(v); o.dir = v.xyz; return o; }
      float hash(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }
      float noise(float3 p) {
        float3 i = floor(p), f = frac(p);
        f = f * f * (3 - 2 * f);
        return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                    lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
      }
      half4 frag(V i) : SV_Target {
        float3 d = normalize(i.dir);
        float up = saturate(d.y);
        float3 c = lerp(_Color.rgb * 2.2, _Color.rgb * 0.25, pow(up, 0.45));
        float cloud = noise(d * 2.5) * 0.55 + noise(d * 6) * 0.3 + noise(d * 14) * 0.15;
        c += _Color.rgb * smoothstep(0.5, 0.85, cloud) * 2.5 * up;
        float3 cell = floor(d * 220);
        float star = step(0.9965, hash(cell)) * saturate(1 - length(frac(d * 220) - 0.5) * 1.8);
        c += star * (0.6 + 2.5 * hash(cell + 7)) * saturate(d.y * 4);
        return half4(c, 1);
      }
      ENDCG
    }
  }
}
