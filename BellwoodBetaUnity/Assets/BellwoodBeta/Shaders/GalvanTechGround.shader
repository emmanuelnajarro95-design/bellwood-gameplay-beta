Shader "GALVAN/TechGround"
{
    Properties
    {
        _BaseColor ("Base", Color) = (0.012, 0.045, 0.038, 1)
        _LineColor ("Grid Glow", Color) = (0.02, 0.42, 0.15, 1)
        _GridScale ("Grid Scale", Float) = 0.16
        _LineWidth ("Grid Width", Range(0.001, 0.08)) = 0.018
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 100
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _BaseColor;
            fixed4 _LineColor;
            float _GridScale;
            float _LineWidth;

            struct appdata { float4 vertex : POSITION; };
            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 worldPos : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 cell = abs(frac(i.worldPos.xz * _GridScale) - 0.5);
                float edge = min(cell.x, cell.y);
                float line = 1.0 - smoothstep(0.48 - _LineWidth, 0.5, edge);
                float2 majorCell = abs(frac(i.worldPos.xz * (_GridScale / 4.0)) - 0.5);
                float majorEdge = min(majorCell.x, majorCell.y);
                float majorLine = 1.0 - smoothstep(0.485, 0.5, majorEdge);
                fixed3 base = _BaseColor.rgb;
                fixed3 glow = _LineColor.rgb * (line * 0.32 + majorLine * 0.28);
                return fixed4(base + glow, 1);
            }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
