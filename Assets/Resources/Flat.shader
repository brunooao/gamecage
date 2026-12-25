Shader "CoreBreaker/Flat" {
  Properties { _Color("Color", Color) = (1,1,1,1) _Glow("Glow", Range(0,2)) = 0 }
  SubShader {
    Tags { "RenderType"="Opaque" }
    CGPROGRAM
    #pragma surface surf Lambert fullforwardshadows
    fixed4 _Color; half _Glow;
    struct Input { float3 worldPos; };
    void surf(Input IN, inout SurfaceOutput o) {
      o.Albedo = _Color.rgb;
      o.Emission = _Color.rgb * _Glow;
    }
    ENDCG
  }
  Fallback "Diffuse"
}
