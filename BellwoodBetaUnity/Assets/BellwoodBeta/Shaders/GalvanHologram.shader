Shader "GALVAN/Hologram"
{
    Properties
    {
        _Tint ("Hologram Tint", Color) = (0.08, 1, 0.22, 0.72)
        _FresnelPower ("Edge Glow", Range(0.5, 6)) = 2.4
        _PulseSpeed ("Pulse Speed", Range(0, 8)) = 2.2
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Tint;
            float _FresnelPower;
            float _PulseSpeed;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float fresnel = pow(1.0 - saturate(dot(normalize(i.worldNormal), viewDir)), _FresnelPower);
                float pulse = 0.72 + 0.28 * sin(_Time.y * _PulseSpeed);
                fixed alpha = saturate((0.20 + fresnel) * _Tint.a * pulse);
                fixed3 glow = _Tint.rgb * (0.35 + fresnel * 2.4) * pulse;
                return fixed4(glow, alpha);
            }
            ENDCG
        }
    }
    FallBack "Transparent/Diffuse"
}
