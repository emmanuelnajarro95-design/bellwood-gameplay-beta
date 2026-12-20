// Cristal del Omnitrix: transparente con borde brillante.
Shader "Ben10/Glass"
{
    Properties
    {
        _Color ("Color", Color) = (0.65,0.95,0.75,0.25)
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 wn : TEXCOORD0; float3 wp : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wn = UnityObjectToWorldNormal(v.normal);
                o.wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float f = pow(1.0 - saturate(dot(v, normalize(i.wn))), 3.0);
                fixed4 c = _Color;
                c.rgb += f * 0.6;
                c.a = saturate(_Color.a + f * 0.5);
                return c;
            }
            ENDCG
        }
    }
}
