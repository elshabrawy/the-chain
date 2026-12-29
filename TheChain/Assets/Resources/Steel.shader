// The sword: brushed, slightly worn metal (or leather, with _Metal 0) that mirrors a torch-lit room, so that light
// runs along the blade as it turns. There are no reflection probes in the game; the room is made up here.
Shader "Chain/Steel"
{
    Properties
    {
        _Color ("Color", Color) = (0.6,0.62,0.66,1)
        _Metal ("Metal", Range(0,1)) = 1
        _Gloss ("Polish", Range(0,1)) = 0.8
        _Detail ("Wear", 2D) = "gray" {}
        _Grain ("Grain tiling (across, along)", Vector) = (45,1.5,0,0)
        _Bump ("Grain depth", Float) = 0.25
        _Rune ("Runes", 2D) = "black" {}
        _RuneArea ("Runes: width, start, length", Vector) = (0.016,0.07,0.36,0)
        _RuneGlow ("Rune glow", Color) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0
        sampler2D _Detail, _Rune;
        fixed4 _Color, _RuneGlow;
        half _Metal, _Gloss, _Bump;
        float4 _Grain, _RuneArea;

        struct Input
        {
            float2 m;            // metres across and along
            float3 worldRefl;
            float3 viewDir;
            fixed4 color : COLOR; // r = tone, g = extra polish
            INTERNAL_DATA
        };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.m = v.texcoord.xy;
        }

        half3 Room(float3 r)
        {
            half3 c = lerp(half3(0.07, 0.06, 0.05), half3(0.13, 0.15, 0.2), saturate(r.y * 0.5 + 0.5));
            c += half3(0.2, 0.17, 0.14) * pow(1 - abs(r.y), 3);
            float4 t = float4(dot(r, float3(0.67, 0.3, 0.67)), dot(r, float3(-0.67, 0.3, 0.67)), dot(r, float3(0.67, 0.3, -0.67)), dot(r, float3(-0.67, 0.3, -0.67)));
            t = max(t, 0);
            float4 wide = t * t * t; wide *= wide;
            float4 spot = wide * wide * wide; spot *= spot;
            return c + half3(1, 0.62, 0.3) * (dot(wide, 0.22) + dot(spot, 1.1));
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float2 g = IN.m * _Grain.xy;
            half h = tex2D(_Detail, g).r;
            half hx = tex2D(_Detail, g + float2(0.012, 0)).r, hy = tex2D(_Detail, g + float2(0, 0.012)).r;
            half wear = tex2D(_Detail, IN.m * 3.1 + 0.37).r * 0.6 + tex2D(_Detail, IN.m * 9.7).r * 0.4;
            half stain = smoothstep(0.42, 0.2, wear) * (1 - IN.color.g);

            float2 ru = float2(IN.m.x / _RuneArea.x + 0.5, (IN.m.y - _RuneArea.y) / _RuneArea.z);
            half rune = tex2D(_Rune, ru).r * _RuneGlow.a;

            half3 n = normalize(half3((h - hx) * _Bump, (h - hy) * _Bump, 1));
            o.Normal = n;
            half3 tone = _Color.rgb * IN.color.r * lerp(1, 0.55, stain) * lerp(0.86, 1.08, h);
            tone *= 1 - 0.75 * rune;
            o.Albedo = tone * lerp(1, 0.75, _Metal);
            o.Metallic = _Metal * 0.8;
            o.Smoothness = saturate(_Gloss + IN.color.g * 0.12 - stain * 0.3);
            half rim = pow(1 - saturate(dot(normalize(IN.viewDir), n)), 4);
            half3 room = Room(normalize(WorldReflectionVector(IN, n)));
            o.Emission = room * lerp(0.05 + 0.25 * rim, lerp(tone, 1, rim * 0.6) * 0.9, _Metal) * o.Smoothness * (1 - rune) + _RuneGlow.rgb * rune;
        }
        ENDCG
    }
    FallBack "Standard"
}
