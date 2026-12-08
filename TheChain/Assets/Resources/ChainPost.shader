// The Chain's screen look: bloom, warm colour grading and a vignette (built-in render pipeline).
Shader "Hidden/ChainPost"
{
    Properties { _MainTex ("", 2D) = "black" {} _Bloom ("", 2D) = "black" {} }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex; float4 _MainTex_TexelSize;
    sampler2D _Bloom;
    float4 _Dir;
    float _BloomAmount;

    // 0: keep only the bright parts (flames, glowing gems, gold)
    fixed4 fragBright(v2f_img i) : SV_Target
    {
        float2 o = _MainTex_TexelSize.xy;
        half3 c = (tex2D(_MainTex, i.uv + o * float2(-1, -1)).rgb + tex2D(_MainTex, i.uv + o * float2(1, -1)).rgb
                 + tex2D(_MainTex, i.uv + o * float2(-1, 1)).rgb + tex2D(_MainTex, i.uv + o * float2(1, 1)).rgb) * 0.25;
        half br = max(c.r, max(c.g, c.b));
        half k = saturate((br - 0.62) / 0.5);
        return fixed4(c * k, 1);
    }

    // 1: blur along _Dir
    fixed4 fragBlur(v2f_img i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb * 0.227;
        c += (tex2D(_MainTex, i.uv + _Dir.xy * 1.38).rgb + tex2D(_MainTex, i.uv - _Dir.xy * 1.38).rgb) * 0.316;
        c += (tex2D(_MainTex, i.uv + _Dir.xy * 3.23).rgb + tex2D(_MainTex, i.uv - _Dir.xy * 3.23).rgb) * 0.070;
        return fixed4(c, 1);
    }

    // 2: combine, grade, vignette
    fixed4 fragFinal(v2f_img i) : SV_Target
    {
        half3 c = tex2D(_MainTex, i.uv).rgb;
        c += tex2D(_Bloom, i.uv).rgb * _BloomAmount;
        half l = dot(c, half3(0.299, 0.587, 0.114));
        // cool shadows, warm highlights
        c = lerp(c * half3(0.92, 0.97, 1.1), c * half3(1.08, 1.0, 0.88), saturate(l * 1.4));
        c = lerp(half3(l, l, l), c, 1.12);                  // a little more colour
        c = saturate((c - 0.5) * 1.08 + 0.5 + 0.01);        // a little more contrast
        float2 d = (i.uv - 0.5) * float2(1.0, 0.8);
        c *= 1 - smoothstep(0.32, 0.78, length(d)) * 0.55;  // vignette
        return fixed4(c, 1);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment fragBright
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment fragBlur
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert_img
               #pragma fragment fragFinal
               ENDCG }
    }
    Fallback Off
}
