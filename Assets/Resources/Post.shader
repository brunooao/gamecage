// Bloom, tone mapping ACES e vinheta.
Shader "CoreBreaker/Post" {
  Properties { _MainTex("Source", 2D) = "white" {} }
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex, _Bloom;
  float4 _MainTex_TexelSize;

  float3 blur(float2 uv) {
    float2 d = _MainTex_TexelSize.xy;
    return (tex2D(_MainTex, uv + d).rgb + tex2D(_MainTex, uv - d).rgb
          + tex2D(_MainTex, uv + float2(d.x, -d.y)).rgb + tex2D(_MainTex, uv + float2(-d.x, d.y)).rgb) * 0.25;
  }
  float4 bright(v2f_img i) : SV_Target {
    float3 c = blur(i.uv);
    float l = max(c.r, max(c.g, c.b));
    return float4(c * max(l - 0.8, 0) / max(l, 0.001), 1);
  }
  float4 soften(v2f_img i) : SV_Target { return float4(blur(i.uv), 1); }
  float4 combine(v2f_img i) : SV_Target {
    float3 c = tex2D(_MainTex, i.uv).rgb + tex2D(_Bloom, i.uv).rgb * 0.6;
    c = saturate((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14));
    float2 q = i.uv - 0.5;
    return float4(c * (1 - dot(q, q) * 0.6), 1);
  }
  ENDCG
  SubShader {
    Cull Off ZWrite Off ZTest Always
    Pass { CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment bright
      ENDCG }
    Pass { CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment soften
      ENDCG }
    Pass { Blend One One
      CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment soften
      ENDCG }
    Pass { CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment combine
      ENDCG }
  }
}
