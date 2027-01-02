// Oclusão de ambiente, bloom, tone mapping ACES, correção de cor, vinheta e granulação.
Shader "CoreBreaker/Post" {
  Properties { _MainTex("Source", 2D) = "white" {} }
  CGINCLUDE
  #include "UnityCG.cginc"
  sampler2D _MainTex, _Bloom, _AO, _Volume, _CameraDepthNormalsTexture;
  float4 _MainTex_TexelSize;
  float _Grain, _Fury, _GrainAmount, _Vignette, _Sharp, _Bright, _Gamma, _Contrast, _Saturation, _Blind;
  float4 _Grade; // tom das sombras, conforme o setor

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

  // Luz espalhada no ar: integral exata de 1/distância² ao longo do olhar, por lâmpada.
  float4 _LightPos[8], _LightColor[8]; // posição no espaço da câmera e alcance; cor
  float _LightCount;
  float4 volume(V i) : SV_Target {
    float3 n;
    float3 p = position(i.screen, n);
    float far = min(length(p), 70);
    float3 dir = normalize(p);
    float3 sum = 0;
    for (int k = 0; k < 8; k++) {
      if (k >= _LightCount) break;
      float3 light = _LightPos[k].xyz;
      float along = dot(dir, light);
      float near = sqrt(max(dot(light, light) - along * along, 0.04));
      float amount = (atan((far - along) / near) + atan(along / near)) / near;
      float fade = saturate(1 - near / _LightPos[k].w);
      sum += _LightColor[k].rgb * amount * fade * fade;
    }
    return float4(sum * 0.035, 1);
  }

  // Suaviza serrilhados que o MSAA não pega (brilhos e detalhes de textura).
  float luma(float3 c) { return dot(c, float3(0.299, 0.587, 0.114)); }
  float4 fxaa(V i) : SV_Target {
    float2 d = abs(_MainTex_TexelSize.xy);
    float3 m = tex2D(_MainTex, i.uv).rgb;
    float nw = luma(tex2D(_MainTex, i.uv - d).rgb), se = luma(tex2D(_MainTex, i.uv + d).rgb);
    float ne = luma(tex2D(_MainTex, i.uv + float2(d.x, -d.y)).rgb), sw = luma(tex2D(_MainTex, i.uv + float2(-d.x, d.y)).rgb);
    float lm = luma(m);
    float lo = min(lm, min(min(nw, ne), min(sw, se))), hi = max(lm, max(max(nw, ne), max(sw, se)));
    float2 dir = float2((sw + se) - (nw + ne), (nw + sw) - (ne + se));
    float reduce = max((nw + ne + sw + se) * 0.03125, 0.0078125);
    dir = clamp(dir / (min(abs(dir.x), abs(dir.y)) + reduce), -8, 8) * d;
    float3 a = 0.5 * (tex2D(_MainTex, i.uv - dir / 6).rgb + tex2D(_MainTex, i.uv + dir / 6).rgb);
    float3 b = a * 0.5 + 0.25 * (tex2D(_MainTex, i.uv - dir * 0.5).rgb + tex2D(_MainTex, i.uv + dir * 0.5).rgb);
    float lb = luma(b);
    return float4(lb < lo || lb > hi ? a : b, 1);
  }

  // Simula o que a pessoa não distingue e leva a diferença para canais que ela enxerga.
  float3 daltonize(float3 c) {
    float3x3 m = float3x3(0.567, 0.433, 0, 0.558, 0.442, 0, 0, 0.242, 0.758); // protanopia
    if (_Blind > 1.5) m = float3x3(0.625, 0.375, 0, 0.7, 0.3, 0, 0, 0.3, 0.7); // deuteranopia
    if (_Blind > 2.5) m = float3x3(0.95, 0.05, 0, 0, 0.433, 0.567, 0, 0.475, 0.525); // tritanopia
    float3 lost = c - mul(m, c);
    float3 shift = float3(0, lost.r * 0.7 + lost.g, lost.r * 0.7 + lost.b);
    if (_Blind > 2.5) shift = float3(lost.r + lost.b * 0.7, lost.g + lost.b * 0.7, 0);
    return c + shift;
  }

  float4 combine(V i) : SV_Target {
    // Nitidez: realça a diferença para os vizinhos, sem estourar bordas fortes.
    float3 sharp = tex2D(_MainTex, i.uv).rgb;
    sharp = max(sharp + clamp(sharp - blur(i.uv), -0.08, 0.08) * _Sharp, 0);
    float3 c = sharp * tex2D(_AO, i.uv).r + tex2D(_Bloom, i.uv).rgb * 0.7 + tex2D(_Volume, i.uv).rgb;
    c *= 1.12;
    c = saturate((c * (2.51 * c + 0.03)) / (c * (2.43 * c + 0.59) + 0.14));
    // Sombras um pouco azuladas, luzes quentes, mais saturação.
    float l = dot(c, float3(0.2126, 0.7152, 0.0722));
    c *= lerp(float3(0.93, 0.98, 1.1), float3(1.05, 1.0, 0.94), smoothstep(0.05, 0.6, l));
    c = max(lerp(l, c, 1.1), 0);
    c *= lerp(_Grade.rgb, 1, smoothstep(0.02, 0.45, l));
    float2 q = i.uv - 0.5;
    c *= 1 - dot(q, q) * 0.55 * _Vignette;
    // Fúria: as bordas da tela ardem.
    c += float3(0.55, 0.12, 0.02) * _Fury * smoothstep(0.12, 0.5, dot(q, q));
    c += (frac(sin(dot(i.uv + _Grain, float2(12.9898, 78.233))) * 43758.5453) - 0.5) * 0.008 * _GrainAmount;
    // Ajustes do jogador: saturação, contraste, gama e brilho.
    c = saturate(c);
    float gray = dot(c, float3(0.2126, 0.7152, 0.0722));
    c = lerp(gray, c, _Saturation);
    c = saturate((c - 0.4) * _Contrast + 0.4);
    c = saturate(pow(max(c, 0), 1 / max(_Gamma, 0.1)) * _Bright);
    if (_Blind > 0.5) c = saturate(daltonize(c));
    return float4(c, 1);
  }
  // Cópias de profundidade e movimento para o DLSS.
  sampler2D_float _CameraDepthTexture;
  sampler2D _CameraMotionVectorsTexture;
  float4 copyDepth(V i) : SV_Target { return SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture, i.uv).xxxx; }
  float4 copyMotion(V i) : SV_Target { return tex2D(_CameraMotionVectorsTexture, i.uv); }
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
    Pass { CGPROGRAM
      #pragma vertex vert
      #pragma fragment volume
      #pragma target 3.0
      ENDCG }
    Pass { CGPROGRAM
      #pragma vertex vert
      #pragma fragment fxaa
      ENDCG }
    Pass { CGPROGRAM
      #pragma vertex vert
      #pragma fragment copyDepth
      ENDCG }
    Pass { CGPROGRAM
      #pragma vertex vert
      #pragma fragment copyMotion
      ENDCG }
  }
}
