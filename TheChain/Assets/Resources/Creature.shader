// Monster skin: colours come from the mesh, fine relief from a small height texture projected from three sides in the
// rest pose (so it sticks to the skin while the limbs move). Can flash when hurt and burn away when slain.
Shader "Chain/Creature"
{
    Properties
    {
        _Detail ("Relief", 2D) = "gray" {}
        _Tiling ("Relief tiling", Float) = 3
        _Bump ("Relief depth", Float) = 0.012
        _Gloss ("Wetness", Range(0,1)) = 0.5
        _GlowColor ("Glow", Color) = (0,0,0,1)
        _Flash ("Flash", Range(0,1)) = 0
        _Dissolve ("Burned away", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows addshadow vertex:vert
        #pragma target 3.0
        sampler2D _Detail;
        half _Tiling, _Bump, _Gloss, _Flash, _Dissolve;
        fixed4 _GlowColor;

        struct Input
        {
            float3 rest;
            float3 restN;
            float3 worldPos;
            float3 viewDir;
            float3 worldNormal;
            fixed4 color : COLOR;
            INTERNAL_DATA
        };

        void vert (inout appdata_full v, out Input o)
        {
            UNITY_INITIALIZE_OUTPUT(Input, o);
            o.rest = v.texcoord.xyz;
            o.restN = v.texcoord1.xyz;
        }

        void surf (Input IN, inout SurfaceOutputStandard o)
        {
            float3 p = IN.rest * _Tiling;
            float3 w = pow(abs(IN.restN) + 0.001, 4); w /= w.x + w.y + w.z;
            half h = tex2D(_Detail, p.zy).r * w.x + tex2D(_Detail, p.xz).r * w.y + tex2D(_Detail, p.xy).r * w.z;
            half big = tex2D(_Detail, p.xy * 0.23 + p.z * 0.17).r;
            clip(big * 0.6 + h * 0.4 - _Dissolve * 1.05 + 0.02);

            // relief: tilt the normal along the slope of the height, measured on screen
            float3 N = WorldNormalVector(IN, float3(0,0,1));
            float3 dx = ddx(IN.worldPos), dy = ddy(IN.worldPos);
            float3 r1 = cross(dy, N), r2 = cross(N, dx);
            float det = dot(dx, r1);
            float3 g = (det < 0 ? -1 : 1) * (ddx(h) * r1 + ddy(h) * r2);
            float3 n = normalize(abs(det) * N - _Bump * g + N * 1e-9);
            float3 T = WorldNormalVector(IN, float3(1,0,0)), B = WorldNormalVector(IN, float3(0,1,0));
            o.Normal = normalize(float3(dot(T, n), dot(B, n), max(0.05, dot(N, n))));

            o.Albedo = IN.color.rgb * lerp(0.45, 1.3, h);
            o.Metallic = 0;
            o.Smoothness = _Gloss * lerp(0.55, 1.1, h);
            half edge = _Dissolve > 0 ? saturate(1 - (big * 0.6 + h * 0.4 - _Dissolve * 1.05 + 0.02) * 9) : 0;
            o.Emission = _GlowColor.rgb * IN.color.a * (1.2 - h) + _Flash * half3(0.9, 0.55, 0.4) + edge * half3(3, 1.0, 0.2);
        }
        ENDCG
    }
    FallBack "Standard"
}
