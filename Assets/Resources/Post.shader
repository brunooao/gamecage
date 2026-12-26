// Oclusão de ambiente, bloom, tone mapping ACES, correção de cor, vinheta e granulação.
Shader "CoreBreaker/Post" {
  Properties { _MainTex("Source", 2D) = "white" {} }
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex, _Bloom, _AO, _CameraDepthNormalsTexture;
  float4 _MainTex_TexelSize;
  float _Grain;

  struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 screen : TEXCOORD1; };
  V vert(appdata_img v) {
    V o;
    o.pos = UnityObjectToClipPos(v.vertex);
    o.uv = v.texcoord;
    o.screen = v.texcoord;
    // Com anti-serrilhado no D3D a imagem de origem pode vir de cabeça para baixo.
    #if UNITY_UV_STARTS_AT_TOP
      if (_MainTex_TexelSize.y < 0) o.screen.y = 1 - o.screen.y;
    #endif
    return o;
  }

  float3 blur(float2 uv) {
    float2 d = abs(_MainTex_TexelSize.xy);
    return (tex2D(_MainTex, uv + d).rgb + tex2D(_MainTex, uv - d).rgb
          + tex2D(_MainTex, uv + float2(d.x, -d.y)).rgb + tex2D(_MainTex, uv + float2(-d.x, d.y)).rgb) * 0.25;
  }
  float4 bright(V i) : SV_Target {
    float3 c = blur(i.uv);
    float l = max(c.r, max(c.g, c.b));
    return float4(c * max(l - 0.85, 0) / max(l, 0.001), 1);
  }
  float4 soften(V i) : SV_Target { return float4(blur(i.uv), 1); }

  // Posição no espaço da câmera a partir da profundidade.
  float3 position(float2 uv, out float3 normal) {
    float depth;
    DecodeDepthNormal(tex2D(_CameraDepthNormalsTexture, uv), depth, normal);
    float z = depth * _ProjectionParams.z;
    return float3((uv * 2 - 1) / float2(unity_CameraProjection._11, unity_CameraProjection._22) * z, -z);
  }

  // Sombra de contato: conta o que está "na frente" da superfície ao redor.
  float4 occlusion(V i) : SV_Target {
    float3 n;
    float3 p = position(i.screen, n);
    float dist = -p.z;
    if (dist > 60) return 1;
    float radius = 0.6;
    float2 size = radius * float2(unity_CameraProjection._11, unity_CameraProjection._22) * 0.5 / max(dist, 0.3);
    size = min(size, 0.12);
    float spin = frac(sin(dot(i.screen, float2(12.9898, 78.233))) * 43758.5453) * 6.2831;
    float sum = 0;
    for (int k = 0; k < 12; k++) {
      float a = spin + k * 2.39996;
      float r = (k + 0.5) / 12;
      float3 other;
      float3 v = position(i.screen + float2(cos(a), sin(a)) * r * size, other) - p;
      float len = length(v) + 0.0001;
      sum += max(0, dot(n, v / len) - 0.12) * saturate(1.5 - len / radius);
    }
    return saturate(1 - sum / 12 * 2.4);
  }

  float4 combine(V i) : SV_Target {
    float3 c = tex2D(_MainTex, i.uv).rgb * tex2D(_AO, i.uv).r + tex2D(_Bloom, i.uv).rgb * 0.7;
    c *= 1.12;
    c = saturate((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14));
    // Sombras um pouco azuladas, luzes quentes, mais saturação.
    float l = dot(c, float3(0.2126, 0.7152, 0.0722));
    c *= lerp(float3(0.93, 0.98, 1.1), float3(1.05, 1.0, 0.94), smoothstep(0.05, 0.6, l));
    c = max(lerp(l, c, 1.1), 0);
    float2 q = i.uv - 0.5;
    c *= 1 - dot(q, q) * 0.55;
    c += (frac(sin(dot(i.uv + _Grain, float2(12.9898, 78.233))) * 43758.5453) - 0.5) * 0.008;
    return float4(c, 1);
  }
  ENDCG
  SubShader {
    Cull Off ZWrite Off ZTest Always
    Pass { CGPROGRAM
      #pragma vertex vert
      #pragma fragment bright
      ENDCG }
    Pass { CGPROGRAM
      #pragma vertex vert
      #pragma fragment soften
      ENDCG }
    Pass { Blend One One
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment soften
      ENDCG }
    Pass { CGPROGRAM
      #pragma vertex vert
      #pragma fragment combine
      ENDCG }
    Pass { CGPROGRAM
      #pragma vertex vert
      #pragma fragment occlusion
      #pragma target 3.0
      ENDCG }
  }
}
