// Dermaga Lestari — stylised tropical water for URP (Forward / Forward+).
// Gerstner waves (4) in world XZ, depth-based shallow/deep colour + refraction from the opaque texture,
// shoreline + crest foam, sun specular, environment reflection, URP fog.
// The wave maths is mirrored in Assets/Scripts/World/WaterSurface.cs (SampleHeight) — keep them in sync.
// Requires Depth Texture + Opaque Texture on the URP asset (PC_RPAsset has both).
Shader "DermagaLestari/DL_Water"
{
    Properties
    {
        [Header(Colour)]
        _ShallowColor ("Shallow Tint", Color) = (0.35, 0.95, 0.88, 1)
        _DeepColor ("Deep Colour", Color) = (0.02, 0.22, 0.42, 1)
        _Clarity ("Clarity (m)", Range(0.2, 30)) = 4
        _ShallowFade ("Shallow Tint Depth (m)", Range(0.1, 10)) = 1.5
        _TintStrength ("Shallow Tint Strength", Range(0, 1)) = 0.6
        _Refraction ("Refraction", Range(0, 0.1)) = 0.025
        _ReflectionStrength ("Reflection Strength", Range(0, 1)) = 0.6
        _Gloss ("Sun Gloss", Range(16, 2048)) = 600
        _SpecularStrength ("Sun Specular", Range(0, 8)) = 2.5

        [Header(Foam)]
        _FoamColor ("Foam Colour", Color) = (1, 1, 1, 1)
        _FoamDepth ("Shore Foam Depth (m)", Range(0, 3)) = 0.6
        _FoamCrest ("Crest Foam Threshold", Range(0, 2)) = 0.55
        _FoamScale ("Foam Noise Scale", Range(0.1, 10)) = 1.6

        [Header(Waves  xy dir  z steepness  w wavelength)]
        _WaveA ("Wave A", Vector) = (1, 0.3, 0.18, 22)
        _WaveB ("Wave B", Vector) = (0.4, 1, 0.14, 13)
        _WaveC ("Wave C", Vector) = (-0.7, 0.5, 0.10, 7)
        _WaveD ("Wave D", Vector) = (0.2, -0.9, 0.06, 4)
        _WaveAmp ("Wave Amplitude Mult", Range(0, 2.5)) = 1
        _WaveFadeStart ("Wave Fade Start (m)", Float) = 120
        _WaveFadeEnd ("Wave Fade End (m)", Float) = 450
        _RippleStrength ("Ripple Normal Strength", Range(0, 1.5)) = 0.18
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForwardWater"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite On
            Blend Off

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor, _FoamColor;
                float _Clarity, _ShallowFade, _TintStrength, _Refraction, _ReflectionStrength, _Gloss, _SpecularStrength;
                float _FoamDepth, _FoamCrest, _FoamScale;
                float4 _WaveA, _WaveB, _WaveC, _WaveD;
                float _WaveAmp, _WaveFadeStart, _WaveFadeEnd, _RippleStrength;
            CBUFFER_END

            // Set every frame by WaterSurface.cs so C# and GPU share one clock (also animates in edit mode).
            float _DLWaterTime;

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 screenPos  : TEXCOORD2;
                float  waveHeight : TEXCOORD3;
                float  fogFactor  : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            static const float G = 9.81;

            void Gerstner(float4 wave, float2 p, float t, float ampMul, inout float3 disp, inout float3 tangent, inout float3 binormal)
            {
                float steep = wave.z * ampMul;
                float k = 6.28318530718 / max(wave.w, 0.01);
                float c = sqrt(G / k);
                float2 d = normalize(wave.xy);
                float f = k * (dot(d, p) - c * t);
                float a = steep / k;
                float sf, cf; sincos(f, sf, cf);
                disp += float3(d.x * a * cf, a * sf, d.y * a * cf);
                tangent  += float3(-d.x * d.x * steep * sf, d.x * steep * cf, -d.x * d.y * steep * sf);
                binormal += float3(-d.x * d.y * steep * sf, d.y * steep * cf, -d.y * d.y * steep * sf);
            }

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                float3 wp = TransformObjectToWorld(v.positionOS.xyz);
                float2 center = float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23);
                float dist = length(wp.xz - center);
                float fade = 1.0 - saturate((dist - _WaveFadeStart) / max(_WaveFadeEnd - _WaveFadeStart, 1.0));
                float ampMul = _WaveAmp * lerp(0.15, 1.0, fade);

                float3 disp = 0, tangent = float3(1, 0, 0), binormal = float3(0, 0, 1);
                float t = _DLWaterTime;
                Gerstner(_WaveA, wp.xz, t, ampMul, disp, tangent, binormal);
                Gerstner(_WaveB, wp.xz, t, ampMul, disp, tangent, binormal);
                Gerstner(_WaveC, wp.xz, t, ampMul, disp, tangent, binormal);
                Gerstner(_WaveD, wp.xz, t, ampMul, disp, tangent, binormal);

                wp += disp;
                o.positionWS = wp;
                o.normalWS = normalize(cross(binormal, tangent));
                o.waveHeight = disp.y;
                o.positionCS = TransformWorldToHClip(wp);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            // cheap analytic ripples for fine normal detail (no textures)
            float3 Ripples(float2 p, float t)
            {
                float3 n = 0;
                const float2 dirs[4] = { float2(0.89, 0.45), float2(-0.55, 0.83), float2(0.26, -0.97), float2(-0.98, -0.2) };
                const float freqs[4] = { 0.83, 1.47, 2.71, 4.37 };
                [unroll] for (int i = 0; i < 4; i++)
                {
                    float ph = dot(dirs[i], p) * freqs[i] + t * (1.3 + i * 0.7);
                    float s = cos(ph) * 0.5 / freqs[i];
                    n.xz += dirs[i] * s * freqs[i];
                }
                return n;
            }

            float FoamNoise(float2 p, float t)
            {
                float n = sin(p.x * 1.7 + t * 0.6) * sin(p.y * 1.3 - t * 0.5);
                n += 0.5 * sin(p.x * 3.9 - p.y * 2.7 + t * 1.1);
                n += 0.25 * sin(p.x * 7.3 + p.y * 6.1 - t * 1.7);
                return n * 0.35 + 0.5;
            }

            half4 frag(Varyings i, bool isFront : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t = _DLWaterTime;
                float3 N = normalize(i.normalWS);
                float camDist = distance(_WorldSpaceCameraPos.xyz, i.positionWS);
                float rippleFade = saturate(1.0 - camDist / 90.0);
                N = normalize(N - Ripples(i.positionWS.xz, t) * _RippleStrength * rippleFade);
                if (!isFront) N = -N;
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));

                // --- depth & refraction
                float2 uv = i.screenPos.xy / i.screenPos.w;
                float surfEye = i.screenPos.w;
                float sceneEye = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float depth = max(sceneEye - surfEye, 0);

                float2 uvR = uv + N.xz * _Refraction * saturate(depth * 0.5);
                float sceneEyeR = LinearEyeDepth(SampleSceneDepth(uvR), _ZBufferParams);
                if (sceneEyeR < surfEye) uvR = uv; else depth = sceneEyeR - surfEye;
                float3 sceneCol = SampleSceneColor(uvR);

                // --- lighting
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light sun = GetMainLight(shadowCoord);
                float shadow = sun.shadowAttenuation;
                float3 ambient = SampleSH(float3(0, 1, 0));
                float NdotL = saturate(dot(N, sun.direction));
                float3 lightCol = sun.color * (0.35 + 0.65 * NdotL * lerp(0.6, 1.0, shadow)) + ambient;

                // absorption: shallow water shows the seabed tinted, deep water goes to _DeepColor
                float absorb = 1.0 - exp(-depth / _Clarity);
                float3 transmitted = sceneCol * lerp(float3(1, 1, 1), _ShallowColor.rgb, saturate(depth / _ShallowFade) * _TintStrength);
                float3 body = lerp(transmitted, _DeepColor.rgb * lightCol, absorb);

                // reflection (sky/probe) with Schlick fresnel
                float fres = 0.02 + 0.98 * pow(1.0 - saturate(dot(N, V)), 5.0);
                float3 R = reflect(-V, N);
                R.y = abs(R.y);
                // probe may be empty (edit mode / not yet rendered): never reflect darker than the ambient sky
                float3 refl = max(GlossyEnvironmentReflection(R, 0.06, 1.0), SampleSH(R) * 1.15);
                float3 col = lerp(body, refl, saturate(fres * _ReflectionStrength * 1.6));

                // sun glint
                float3 H = normalize(sun.direction + V);
                float spec = pow(saturate(dot(N, H)), _Gloss) * _SpecularStrength * shadow * lerp(0.35, 1.0, rippleFade);
                col += sun.color * spec;

                // --- foam: shoreline band + wave crests, broken up by noise
                float noise = FoamNoise(i.positionWS.xz * _FoamScale, t);
                float shore = 1.0 - saturate(depth / max(_FoamDepth, 0.001));
                // crest foam only once the sea gets rough (windy/storm), never in a calm harbour
                float crest = saturate((i.waveHeight - _FoamCrest * _WaveAmp) * 2.0) * saturate((_WaveAmp - 0.7) * 1.5);
                float shoreFoam = smoothstep(noise - 0.15, noise + 0.15, shore * 1.15) * saturate(shore * 4.0);
                float foam = saturate(shoreFoam + crest * smoothstep(0.25, 0.95, noise) * 0.55);
                col = lerp(col, _FoamColor.rgb * (lightCol * 0.9 + 0.1), foam * _FoamColor.a);

                col = MixFog(col, i.fogFactor);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
    FallBack Off
}
