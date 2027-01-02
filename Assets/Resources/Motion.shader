// Desfoque de movimento a partir dos vetores de movimento e da profundidade.
Shader "CoreBreaker/Motion" {
  Properties { _MainTex("Source", 2D) = "white" {} }
  SubShader {
    Cull Off ZWrite Off ZTest Always
    Pass {
      CGPROGRAM
      #pragma vertex vert_img
      #pragma fragment frag
      #pragma target 3.0
      #include "UnityCG.cginc"
      sampler2D _MainTex, _CameraMotionVectorsTexture;
      sampler2D_float _CameraDepthTexture;
      float4x4 _Previous, _Current, _Inverse;
      float _CameraAmount, _ObjectAmount;

      float4 frag(v2f_img i) : SV_Target {
        float depth = SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv);
        float4 clip = float4(i.uv * 2 - 1, depth, 1);
        #if UNITY_UV_STARTS_AT_TOP
          clip.y = -clip.y;
        #endif
        float4 world = mul(_Inverse, clip);
        world /= world.w;
        float4 now = mul(_Current, world), before = mul(_Previous, world);
        float2 camera = (now.xy / now.w - before.xy / before.w) * 0.5;
        #if UNITY_UV_STARTS_AT_TOP
          camera.y = -camera.y;
        #endif
        // O que sobra do vetor total é movimento dos próprios objetos.
        float2 total = tex2D(_CameraMotionVectorsTexture, i.uv).xy;
        float2 velocity = camera * _CameraAmount + (total - camera) * _ObjectAmount;
        float size = length(velocity);
        velocity *= min(1, 0.05 / max(size, 0.0001));
        float3 sum = 0;
        for (int k = 0; k < 10; k++)
          sum += tex2D(_MainTex, i.uv - velocity * (k / 9.0 - 0.5)).rgb;
        return float4(sum / 10, 1);
      }
      ENDCG
    }
  }
}
