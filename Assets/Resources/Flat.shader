// Material principal: textura triplanar (sem precisar de UV), relevo, rugosidade,
// cavidades escurecidas e brilho para minérios.
Shader "CoreBreaker/Flat" {
  Properties {
    _Color("Color", Color) = (1,1,1,1)
    _Glow("Glow", Range(0,2)) = 0
    _Edge("Edge occlusion", Range(0,1)) = 0
    _MainTex("Cor e altura", 2D) = "gray" {}
    _DetailTex("Normal e rugosidade", 2D) = "gray" {}
    _Tiling("Repeticoes por metro", Float) = 1
    _Metal("Metal", Range(0,1)) = 0
    _Local("Textura presa ao objeto", Range(0,1)) = 1
    _Bump("Relevo", Range(0,2)) = 1
    _Flow("Magma em movimento", Range(0,1)) = 0
  }
  SubShader {
    Tags { "RenderType"="Opaque" }
    CGPROGRAM
    #pragma surface surf Standard fullforwardshadows vertex:vert
    // 3.5 dá interpoladores de sobra junto com sombras e névoa.
    #pragma target 3.5
    fixed4 _Color; half _Glow, _Edge, _Tiling, _Metal, _Local, _Bump, _Flow;
    sampler2D _MainTex, _DetailTex;
    // Globais, definidos pelo jogo conforme o setor: chão molhado e veios acesos na rocha.
    half _Wet; fixed4 _VeinColor; float4 _Crack;

    // Empacotado para gastar poucos interpoladores: objPos.w é a oclusão das arestas,
    // objN.w é o sinal da binormal.
    struct Input { float3 viewDir; float4 objPos; float4 objN; float3 objT; float4 wet; };

    void vert(inout appdata_full v, out Input o) {
      UNITY_INITIALIZE_OUTPUT(Input, o);
      float3 scale = float3(length(unity_ObjectToWorld._m00_m10_m20),
                            length(unity_ObjectToWorld._m01_m11_m21),
                            length(unity_ObjectToWorld._m02_m12_m22));
      float3 origin = unity_ObjectToWorld._m03_m13_m23;
      float3 a = abs(v.vertex.xyz);
      float middle = a.x + a.y + a.z - max(a.x, max(a.y, a.z)) - min(a.x, min(a.y, a.z));
      o.objPos.xyz = v.vertex.xyz * scale + origin * (1 - _Local);
      o.objPos.w = 1 - _Edge * smoothstep(0.3, 0.5, middle) * 0.5;
      o.objN = float4(normalize(v.normal / scale), v.tangent.w);
      o.objT = normalize(v.tangent.xyz * scale);
      // xyz = posição no mundo; w = quanto a face olha para cima.
      o.wet.xyz = mul(unity_ObjectToWorld, v.vertex).xyz;
      o.wet.w = normalize(mul((float3x3)unity_ObjectToWorld, v.normal / (scale * scale))).y;
    }

    float hash(float3 p) { return frac(sin(dot(p, float3(127.1, 311.7, 74.7))) * 43758.5453); }

    float noise(float3 p) {
      float3 i = floor(p), f = frac(p);
      f = f * f * (3 - 2 * f);
      return lerp(lerp(lerp(hash(i), hash(i + float3(1,0,0)), f.x), lerp(hash(i + float3(0,1,0)), hash(i + float3(1,1,0)), f.x), f.y),
                  lerp(lerp(hash(i + float3(0,0,1)), hash(i + float3(1,0,1)), f.x), lerp(hash(i + float3(0,1,1)), hash(i + float3(1,1,1)), f.x), f.y), f.z);
    }

    // Rede de trincas: distância até a borda entre duas células aleatórias.
    float cracks(float3 p) {
      float3 i = floor(p), f = frac(p);
      float first = 8, second = 8;
      for (int x = -1; x <= 1; x++)
      for (int y = -1; y <= 1; y++)
      for (int z = -1; z <= 1; z++) {
        float3 g = float3(x, y, z);
        float3 q = g + float3(hash(i + g), hash(i + g + 17), hash(i + g + 43)) - f;
        float d = dot(q, q);
        if (d < first) { second = first; first = d; } else if (d < second) second = d;
      }
      return sqrt(second) - sqrt(first);
    }

    void surf(Input IN, inout SurfaceOutputStandard o) {
      float3 n = normalize(IN.objN.xyz);
      float3 p = IN.objPos.xyz * _Tiling;
      float3 w = pow(abs(n), 4);
      w /= (w.x + w.y + w.z);

      fixed4 ax = tex2D(_MainTex, p.zy), ay = tex2D(_MainTex, p.xz), az = tex2D(_MainTex, p.xy);
      float4 dx = tex2D(_DetailTex, p.zy), dy = tex2D(_DetailTex, p.xz), dz = tex2D(_DetailTex, p.xy);
      fixed4 base = ax * w.x + ay * w.y + az * w.z;
      float rough = dx.a * w.x + dy.a * w.y + dz.a * w.z;

      // Soma o relevo de cada projeção à normal da superfície.
      float2 tx = (dx.xy * 2 - 1) * _Bump, ty = (dy.xy * 2 - 1) * _Bump, tz = (dz.xy * 2 - 1) * _Bump;
      float3 bumped = normalize(n + float3(0, tx.y, tx.x) * w.x + float3(ty.x, 0, ty.y) * w.y + float3(tz.x, tz.y, 0) * w.z);
      float3 tangent = normalize(IN.objT);
      float3 binormal = cross(n, tangent) * sign(IN.objN.w);
      o.Normal = normalize(float3(dot(bumped, tangent), dot(bumped, binormal), dot(bumped, n)));

      // Oclusão nas cavidades e nas arestas dos blocos.
      float ao = IN.objPos.w * lerp(0.55, 1, saturate(base.a * 1.7));

      #ifdef UNITY_COLORSPACE_GAMMA
        float gain = 1.6;
      #else
        float gain = 2.7;
      #endif
      o.Albedo = saturate(_Color.rgb * base.r * gain);
      o.Smoothness = saturate(1 - rough + _Glow * 0.2);
      o.Metallic = saturate(_Metal + (_Glow > 0 ? 0.2 : 0));
      o.Occlusion = ao;

      // Poças: só em faces viradas para cima. Escurecem, alisam e achatam o relevo, então refletem.
      // Braços e ferramenta ficam colados na câmera: não molham nem ganham veios.
      float world = step(0.75, distance(IN.wet.xyz, _WorldSpaceCameraPos));
      float puddle = smoothstep(0.42, 0.66, noise(float3(IN.wet.x * 0.45, 0, IN.wet.z * 0.45))) * saturate((IN.wet.w - 0.85) * 8) * _Wet * step(_Glow, 0) * world;
      o.Albedo *= 1 - 0.45 * puddle;
      o.Smoothness = lerp(o.Smoothness, 0.94, puddle);
      o.Normal = normalize(lerp(o.Normal, float3(0, 0, 1), puddle));

      // Contorno de Fresnel e brilho irregular nos minérios.
      float rim = pow(1 - saturate(dot(normalize(IN.viewDir), o.Normal)), 3);
      // Brilha mais nas frestas (lava) e em pintas irregulares.
      float sparkle = 0.35 + (1 - base.a) * 1.1 + smoothstep(0.55, 0.85, noise(IN.objPos.xyz * 9)) * 0.9;
      o.Emission = _Color.rgb * (_Glow * sparkle + rim * 0.12);
      // Mapa emissivo dos veios: as frestas da rocha (altura baixa na textura), em manchas que pulsam.
      if (_Metal <= 0 && _Glow <= 0 && world > 0) {
        float crack = 1 - smoothstep(0.12, 0.34, base.a);
        float patch = smoothstep(0.55, 0.75, noise(IN.wet.xyz * 0.7));
        o.Emission += _VeinColor.rgb * crack * patch * (0.8 + 0.2 * sin(_Time.y * 1.6 + IN.wet.y * 2));
      }
      // Rachaduras do bloco que o laser está quebrando: crescem com o dano e acendem por dentro.
      float3 off = abs(IN.wet.xyz - _Crack.xyz);
      if (_Crack.w > 0 && max(off.x, max(off.y, off.z)) < 0.52) {
        float open = 1 - smoothstep(0.02 + _Crack.w * 0.12, 0.05 + _Crack.w * 0.2, cracks(IN.wet.xyz * 3.2));
        o.Albedo *= 1 - open * 0.85;
        o.Emission += float3(1.6, 0.55, 0.1) * open * _Crack.w * _Crack.w;
      }
      // Lava: manchas claras e crosta escura escorrendo devagar.
      if (_Flow > 0) {
        float3 q = IN.objPos.xyz * 1.7 + float3(0, _Time.y * 0.35, _Time.y * 0.12);
        float heat = noise(q) * 0.65 + noise(q * 2.3 - _Time.y * 0.5) * 0.35;
        float3 magma = lerp(float3(0.12, 0.01, 0), float3(1.8, 0.75, 0.08), smoothstep(0.35, 0.72, heat));
        o.Emission = lerp(o.Emission, magma, _Flow);
      }
    }
    ENDCG
  }
  Fallback "Diffuse"
}
