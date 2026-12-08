// Invisible lid over an open boat hull. Drawn after all opaque objects but just before the water (Transparent-10),
// it writes only depth at the gunwale, so the sea surface never shows inside a boat even when waves rise above the
// deck (tester 2026-11-30: "kapal masih kemasukan air", "perahu bolong di depan"). Anything seen through the lid from
// above is the deck or the inside of the hull, which were already drawn, so nothing else disappears.
Shader "DermagaLestari/WaterMask"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-11" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "WaterMask"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ColorMask 0
            ZWrite On
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vert(Attributes v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half4 frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
