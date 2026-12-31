// Feixe de luz: somado à cena, some nas bordas, no fundo e perto da câmera.
Shader "CoreBreaker/Shaft" {
  Properties {
    _Color("Color", Color) = (0.16,0.13,0.08,1)
  }
  SubShader {
    Tags { "Queue"="Transparent" "RenderType"="Transparent" }
    Pass {
      Blend One One
      ZWrite Off
      Cull Off
      CGPROGRAM
      #pragma vertex vert
      #pragma fragment frag
      #include "UnityCG.cginc"
      fixed4 _Color;
      struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 world : TEXCOORD1; };
      v2f vert(float4 v : POSITION, float2 uv : TEXCOORD0) {
        v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; o.world = v.xyz; return o;
      }
      half4 frag(v2f i) : SV_Target {
        half edge = saturate(1 - abs(i.uv.x - 0.5) * 2);
        half shimmer = 0.8 + 0.2 * sin(_Time.y * 0.7 + i.world.x * 2 + i.world.y * 0.5);
        half near = saturate((distance(i.world, _WorldSpaceCameraPos) - 1) / 4);
        return half4(_Color.rgb * edge * edge * i.uv.y * shimmer * near, 1);
      }
      ENDCG
    }
  }
}
