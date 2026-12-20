// Efecto de pantalla (Built-in RP, OnRenderImage): bloom, color, viñeta, grano, barras de cine,
// lineas de velocidad (anime) y destello de golpe.
Shader "Hidden/Ben10/PostStyle"
{
    Properties
    {
        _MainTex ("", 2D) = "white" {}
        _BloomTex ("", 2D) = "black" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;

    float _Threshold;
    float2 _BlurDir;
    float _BloomIntensity;
    float4 _Tint;
    float _Saturation;
    float _Contrast;
    float _Vignette;
    float _Grain;
    float _Letterbox;
    float _Speed;
    float4 _FlashColor;
    float _Flash;
    float _Chroma;

    half4 fragPre (v2f_img i) : SV_Target
    {
        half4 c = tex2D(_MainTex, i.uv);
        half br = max(c.r, max(c.g, c.b));
        half contrib = saturate((br - _Threshold) / max(0.0001, 1.0 - _Threshold));
        return half4(c.rgb * contrib, 1);
    }

    half4 fragBlur (v2f_img i) : SV_Target
    {
        float2 d = _BlurDir * _MainTex_TexelSize.xy;
        half3 c = tex2D(_MainTex, i.uv).rgb * 0.227027;
        c += tex2D(_MainTex, i.uv + d * 1.0).rgb * 0.1945946;
        c += tex2D(_MainTex, i.uv - d * 1.0).rgb * 0.1945946;
        c += tex2D(_MainTex, i.uv + d * 2.0).rgb * 0.1216216;
        c += tex2D(_MainTex, i.uv - d * 2.0).rgb * 0.1216216;
        c += tex2D(_MainTex, i.uv + d * 3.0).rgb * 0.054054;
        c += tex2D(_MainTex, i.uv - d * 3.0).rgb * 0.054054;
        c += tex2D(_MainTex, i.uv + d * 4.0).rgb * 0.016216;
        c += tex2D(_MainTex, i.uv - d * 4.0).rgb * 0.016216;
        return half4(c, 1);
    }

    float hash21 (float2 p)
    {
        return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
    }

    half4 fragComp (v2f_img i) : SV_Target
    {
        float2 uv = i.uv;
        float2 d = uv - 0.5;
        float r2 = dot(d, d);

        half3 col = tex2D(_MainTex, uv).rgb;
        if (_Chroma > 0.0001)
        {
            col.r = tex2D(_MainTex, uv + d * _Chroma * r2 * 2.0).r;
            col.b = tex2D(_MainTex, uv - d * _Chroma * r2 * 2.0).b;
        }

        col += tex2D(_BloomTex, uv).rgb * _BloomIntensity;

        half lum = Luminance(col);
        col = lerp(half3(lum, lum, lum), col, _Saturation);
        col = (col - 0.5) * _Contrast + 0.5;
        col *= _Tint.rgb;

        // viñeta
        float vig = smoothstep(0.18, 0.62, sqrt(r2) * 1.25);
        col *= 1.0 - vig * _Vignette;

        // grano
        float n = hash21(uv * _ScreenParams.xy + frac(_Time.y) * 91.7);
        col += (n - 0.5) * _Grain;

        // lineas de velocidad (radiales)
        if (_Speed > 0.001)
        {
            float ang = atan2(d.y, d.x);
            float len = sqrt(r2);
            float seg = floor(ang * 38.0 + _Time.y * 6.0);
            float h = hash21(float2(seg, floor(_Time.y * 12.0)));
            float edge = smoothstep(0.28, 0.58, len);
            float streak = step(0.80, h) * edge * _Speed;
            col = lerp(col, half3(1, 1, 1), streak * 0.55);
        }

        col = lerp(col, _FlashColor.rgb, _Flash);

        // barras de cine
        float bar = _Letterbox * 0.5;
        if (uv.y < bar || uv.y > 1.0 - bar) col = half3(0, 0, 0);

        return half4(saturate(col), 1);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragPre
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragBlur
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment fragComp
            ENDCG
        }
    }
    Fallback Off
}
