// Cor pura para laser, gancho e feixes: o LineRenderer não tem normais para iluminar.
Shader "CoreBreaker/Beam" {
  Properties {
    _Color("Color", Color) = (1,1,1,1)
    _Glow("Glow", Range(0,2)) = 0.8
  }
  SubShader {
    Tags { "RenderType"="Opaque" }
    Pass {
      Cull Off
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      fixed4 _Color; half _Glow;
      float4 vert(float4 v : POSITION) : SV_POSITION { return UnityObjectToClipPos(v); }
      half4 frag() : SV_Target { return half4(_Color.rgb * (1 + _Glow), 1); }
      ENDCG
    }
  }
}
