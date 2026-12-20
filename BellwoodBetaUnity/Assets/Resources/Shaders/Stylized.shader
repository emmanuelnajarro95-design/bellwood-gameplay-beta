// Ben10 Beta (Unity, Built-in RP)
// Un solo shader para todo: personaje, nivel y Omnitrix.
// Los estilos (cine / anime / normal) solo cambian las variables globales _B10_* (ver StyleManager.cs).
Shader "Ben10/Stylized"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
        _Emission ("Emision", Color) = (0,0,0,1)
        _Gloss ("Brillo", Range(0,1)) = 0.25
        _Cutoff ("Recorte alfa", Range(0,1)) = 0.0
        _OutlineScale ("Escala del contorno", Range(0,3)) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Cull Off

        CGPROGRAM
        #pragma surface surf Ben fullforwardshadows addshadow
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        fixed4 _Emission;
        half _Gloss;
        half _Cutoff;

        // globales (las pone StyleManager)
        float _B10_Toon;          // 0 = suave, 1 = cel shading
        float _B10_Bands;         // bandas de luz (toon)
        float4 _B10_ShadowTint;   // color de las sombras (anime: morado)
        float _B10_Ambient;       // multiplicador de luz ambiente
        float _B10_Rim;           // fuerza del borde de luz
        float4 _B10_RimColor;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
        };

        void surf (Input IN, inout SurfaceOutput o)
        {
            fixed4 c = tex2D(_MainTex, IN.uv_MainTex) * _Color;
            clip(c.a - _Cutoff);
            o.Albedo = c.rgb;
            o.Alpha = 1;
            o.Gloss = _Gloss;
            o.Specular = _Gloss;

            float3 v = normalize(_WorldSpaceCameraPos - IN.worldPos);
            float3 n = normalize(IN.worldNormal);
            half rim = pow(1.0 - saturate(dot(v, n)), 2.5);
            o.Emission = _Emission.rgb + _B10_RimColor.rgb * rim * _B10_Rim;
        }

        half4 LightingBen (SurfaceOutput s, half3 lightDir, half3 viewDir, half atten)
        {
            half ndl = dot(s.Normal, lightDir);
            half t = saturate(ndl * 0.5 + 0.5);

            // luz suave (wrap lambert)
            half smoothL = t * t;

            // luz toon: bandas con borde suavizado
            half bands = max(2.0, _B10_Bands);
            half x = t * bands;
            half f = floor(x);
            half e = smoothstep(0.38, 0.62, x - f);
            half toon = saturate((f + e) / bands);

            half L = lerp(smoothL, toon, _B10_Toon);
            half a = lerp(atten, smoothstep(0.30, 0.60, atten), _B10_Toon);
            half lit = L * a;

            half3 h = normalize(lightDir + viewDir);
            half nh = max(0.0, dot(s.Normal, h));
            half spec = pow(nh, 48.0) * s.Specular;
            spec = lerp(spec, step(0.5, spec) * s.Specular * 0.8, _B10_Toon);

            half4 c;
            c.rgb = s.Albedo * _LightColor0.rgb * lit + _LightColor0.rgb * spec * atten * 0.6;
            c.a = 1;

            #ifdef UNITY_PASS_FORWARDBASE
                half3 amb = ShadeSH9(half4(s.Normal, 1)) * _B10_Ambient;
                c.rgb += s.Albedo * amb;
                // relleno de sombra con color (anime)
                c.rgb += s.Albedo * _B10_ShadowTint.rgb * (1.0 - lit) * _B10_ShadowTint.a;
            #endif
            return c;
        }
        ENDCG

        // contorno (solo se dibuja si _B10_Outline > 0)
        Pass
        {
            Name "OUTLINE"
            Cull Front
            ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _B10_Outline;
            fixed4 _B10_OutlineColor;
            float _OutlineScale;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; };

            v2f vert (appdata v)
            {
                v2f o;
                float w = _B10_Outline * _OutlineScale;
                if (w <= 0.00001)
                {
                    o.pos = float4(0, 0, -2, 1);   // fuera de pantalla: no se dibuja
                    return o;
                }
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 wn = normalize(UnityObjectToWorldNormal(v.normal));
                float dist = distance(wp, _WorldSpaceCameraPos);
                wp += wn * w * (1.0 + dist * 0.12);
                o.pos = UnityWorldToClipPos(float4(wp, 1.0));
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                return _B10_OutlineColor;
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
