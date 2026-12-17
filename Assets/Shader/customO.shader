Shader "Unlit/customO"
{
    Properties
    {
        //基础色
        [Header(Base)][Space(6)]
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1.0, 1.0, 1.0, 1.0)
        [Toggle] _ApplyLut ("Apply Lut", Float) = 0
        [NoScaleOffset] _LutMap ("Lut Map", 2D) = "white" {}
        _LutStrength ("Lut Strength", Range(0, 1)) = 1
        
        //SSS
        [Header(SSS)][Space(6)]
        _InteriorColor ("Interior Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _FrontSubsurfaceDistortion ("Front Subsurface Distortion", Range(0, 1)) = 0.5
        _BackSubsurfaceDistortion ("Back Subsurface Distortion", Range(0, 1)) = 0.5
        _FrontSssIntensity ("Front SSS Intensity", Range(0, 1)) = 0.2
        _BackSssIntensity ("Back Sss Intensity", Range(0, 1)) = 0.2
        _InteriorColorPower ("Interior Color Power", Range(0,5)) = 2

        //高光
        [Header(Specular)][Space(6)]
        _SpecularColor ("Specular Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _Specular ("Specular", Range(0,1)) = 0.5
        _Gloss ("Gloss", Range(0.01,1) ) = 0.5
        
        //环境贴图
        [Header(Matcap)] [Space(4)]
        [Toggle(_USEMATCAPMAP)] _UseMatcapMap ("Use Matcap Map", Float) = 0.0
        _MatcapMapOpacity ("Matcap Map Opacity", Range(0.0, 1.0) ) = 1.0
        [Enum(None,0,Overwrite,1,Multiply,2,Additive,3,Mix,4,Screen,5,Overlay,6)] _MatcapBlendMode ("Matcap Blend Mode", Range(0, 6)) = 1
        [NoScaleOffset] _MatcapMap ("Matcap Map", 2D) = "white" {}
        _MatcapMapHue ("Matcap Map Hue", Range(0.0, 1.0) ) = 1.0
        _MatcapMapSaturation ("Matcap Map Saturation", Range(0.0, 4.0) ) = 1.0
        _MatcapMapLightness ("Matcap Map Lightness", Range(0.0, 4.0) ) = 1.0
        
        //边缘光
        [Header(Rim)][Space(6)]
        _RimColor ("Rim Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _RimPower("Rim Power", Range(0.0, 36)) = 0.1
        _RimIntensity("Rim Intensity", Range(0, 1)) = 0.2
        
        //调试
        [Header(Other)][Space(6)]
        [Enum(None,0,VertexColor,1,SSSMask,2,Lambert,3)] _DebugColor ("Debug Color", Range(0, 2)) = 0
        [Toggle] _ALPHACUT("AlphaCut", Int) = 1
        _Cutoff ("Cutoff",  Range(0.0, 1.0)) = 0.5
        _LambertEdgeSoft ("LambertEdge Soft", Float) = 1.0
        _LambertEdgeOffset ("LambertEdge Offset", Range(-1.0, 1.0)) = 0.0
        _LambertLightColor ("LambertLight Color", Color) = (1.0, 1.0, 1.0, 1.0)
        _LambertShadowColor ("LambertShadow Color", Color) = (0.0, 0.0, 0.0, 1.0)

        [ToggleOff]_Receive_Shadows("Receive Shadows", Float) = 1.0
        [Enum(UnityEngine.Rendering.CullMode)] _CullMode ("Cull Mode", Float) = 2

        //背面透影
        [Header(XRay)][Space(6)]
        [Toggle(_USE_XRAY)] _UseXRay ("开启背面透影", Float) = 0
        _XRayCol("透影颜色", Color) = (0.5, 0.5, 0.5, 1)
        _XRayFresPow("菲尼尔强度", Range(0,10)) = 2

        //全局光照
        [Header(GI)][Space(6)]
        _GIintensity("间接光强度",Range(0,20)) = 1
        _GIColor("间接光颜色",Color) = (1,1,1,1)

        //SSAO
        [Header(SSAO)][Space(6)]
        _SSAOcolor("环境光遮蔽颜色",Color) = (1,1,1,1)
        
        //阴影颜色
        [Header(Shadow)][Space(6)]
        [Toggle] _ShadowColCustom ("打开阴影颜色自定义", Float) = 0
        _ShadowColor ("阴影颜色", Color) = (0,0,0,1)

        //自发光
        [Header(Emission)][Space(6)]
        [Toggle(_USE_EMISSION)] _UseEmission ("Use Emission", Float) = 0
        [HDR]_EmissionColor ("Emission Color", Color) = (1,1,1,1)
        _EmissionIntensity ("Emission Intensity", Range(0, 20)) = 1
    }
    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "AlphaTest"
            "RenderType" = "Opaque"
        }
        
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST, _MatcapMap_ST;
        float4 _BaseColor, _InteriorColor, _SpecularColor, _RimColor, _LambertLightColor, _LambertShadowColor;
        half _FrontSubsurfaceDistortion, _BackSubsurfaceDistortion, _FrontSssIntensity, _BackSssIntensity, _InteriorColorPower;
        half _Specular, _Gloss, _RimPower, _RimIntensity;
        half _MatcapBlendMode, _MatcapMapOpacity, _MatcapMapHue, _MatcapMapSaturation, _MatcapMapLightness;
        half _DebugColor, _Cutoff, _LambertEdgeSoft, _LambertEdgeOffset;
        float4 _XRayCol;
        float _XRayFresPow;
        float _GIintensity;
        float4 _GIColor;
        float _LutStrength;
        float4 _ShadowColor;
        float4 _EmissionColor;
        float _EmissionIntensity;
        float4 _SSAOcolor;
        CBUFFER_END

        TEXTURE2D(_BaseMap);	        SAMPLER(sampler_BaseMap);
        TEXTURE2D(_MatcapMap);	        SAMPLER(sampler_MatcapMap);
        TEXTURE2D(_LutMap);             SAMPLER(sampler_LutMap);

        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            
            Tags{"LightMode" = "UniversalForward"}
            //模板标记为1(为X光服务)
         
            
            HLSLPROGRAM
            #pragma only_renderers gles gles3 glcore d3d11
            #pragma target 2.0

            // Universal Render Pipeline keywords
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _LIGHT_COOKIES

            // Unity keywords
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            #pragma multi_compile _ LIGHTMAP_ON
            #pragma multi_compile _ DYNAMICLIGHTMAP_ON
            
            // My keywords
            #pragma shader_feature _USEMATCAPMAP
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature _ALPHACUT_ON
            #pragma shader_feature _RECEIVE_SHADOWS_OFF 
            #pragma shader_feature _APPLYLUT_ON
            #pragma shader_feature_local _SHADOWCOLCUSTOM_ON
            #pragma shader_feature _USE_EMISSION
            #pragma vertex vert
            #pragma fragment frag


            
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/Shader/function.hlsl"

            struct Attributes
            {
                float4 positionOS         : POSITION;
                float3 normal             : NORMAL;
                float4 tangent            : TANGENT;
                float3 color              : COLOR;
                float2 texcoord           : TEXCOORD0;
                float2 staticLightmapUV   : TEXCOORD1;
                float2 dynamicLightmapUV  : TEXCOORD2;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 uv          : TEXCOORD0;
                float3 positionWS  : TEXCOORD1;
                float3 normalWS    : TEXCOORD2;
                float3 color       : TEXCOORD10;
                float3 viewDirWS   : TEXCOORD5;
                float2 normalizedScreenSpaceUV : TEXCOORD7;
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                float4 shadowCoord : TEXCOORD8;
                #endif
                
                DECLARE_LIGHTMAP_OR_SH(staticLightmapUV, vertexSH, 9);
                #ifdef DYNAMICLIGHTMAP_ON
                float2  dynamicLightmapUV : TEXCOORD10; 
                #endif
            };
            
            Varyings vert(Attributes input)
            {
                Varyings output = (Varyings)0;

                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, output);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionHCS = vertexInput.positionCS;
                output.positionWS = vertexInput.positionWS;
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normal, input.tangent);
                output.normalWS = normalInput.normalWS;
                output.viewDirWS = GetWorldSpaceNormalizeViewDir(vertexInput.positionWS);
                output.color = input.color;
                
                //Light
                    OUTPUT_LIGHTMAP_UV(input.staticLightmapUV, unity_LightmapST, output.staticLightmapUV);
                #ifdef DYNAMICLIGHTMAP_ON
                    output.dynamicLightmapUV = input.dynamicLightmapUV.xy * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
                #endif
                    OUTPUT_SH(output.normalWS.xyz, output.vertexSH);

                //Shadow
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    output.shadowCoord = GetShadowCoord(vertexInput);
                #endif
               
                //SSAO
                output.normalizedScreenSpaceUV = float2(0,0);
                
                return output;
            }

            half3 CustomLightingLambert(half3 lightColor, half3 lightDir, half3 normal)
            {
                half customLambert = saturate(dot(normal, lightDir));
                return lightColor * customLambert;
            }

            //暗部校色
            half3 ApplyLut2D(TEXTURE2D_PARAM(_LutMap, sampler_LutMap), half3 originalColor, int lutSize)
            {
                half3 color = saturate(originalColor);
    
                // LUT贴图的实际尺寸: 宽度 = lutSize * lutSize, 高度 = lutSize  (例如32x32x32的LUT -> 贴图尺寸为 1024 x 32)
                float maxIndex = (float)lutSize - 1.0;
    
                // Blue通道决定在哪两个切片之间插值
                float blueIndex = color.b * maxIndex;
                float blueFloor = floor(blueIndex);
                float blueCeil = min(blueFloor + 1.0, maxIndex);
                float blueFrac = blueIndex - blueFloor; // 两个切片之间的插值因子
    
                // 计算像素中心偏移，避免边缘采样问题  每个小格子在UV空间中的大小
                float2 texelSize = 1.0 / float2((float)lutSize * (float)lutSize, (float)lutSize);
                half2 halfTexel = 0.5 * texelSize;
    
                // 在每个切片内部，R对应X轴，G对应Y轴  UV范围需要从半个像素开始，到(1 - 半个像素)结束
                float innerU = halfTexel.x + color.r * (1.0 / (float)lutSize - texelSize.x);
                float v = halfTexel.y + color.g * (1.0 - texelSize.y);
    
                // 两个切片的U坐标（加上切片偏移）
                float u1 = innerU + blueFloor / (float)lutSize;
                float u2 = innerU + blueCeil / (float)lutSize;
    
                // 采样两个相邻的Blue切片
                half3 color1 = SAMPLE_TEXTURE2D_LOD(_LutMap, sampler_LutMap, float2(u1, v), 0).rgb;
                half3 color2 = SAMPLE_TEXTURE2D_LOD(_LutMap, sampler_LutMap, float2(u2, v), 0).rgb;
    
                // 在两个切片之间线性插值
                half3 lutColor = lerp(color1, color2, blueFrac);
                return lutColor;
             }
            
            //片元着色器
            half4 frag(Varyings input) : SV_Target
            {
                // Light
                float3 bakeGI = SampleSH(input.normalWS);

                #if defined(DYNAMICLIGHTMAP_ON)
                    bakeGI = SAMPLE_GI(input.staticLightmapUV, input.dynamicLightmapUV, input.vertexSH, input.normalWS);
                #else
                    bakeGI = SAMPLE_GI(input.staticLightmapUV, input.vertexSH, input.normalWS);
                #endif
                    bakeGI = bakeGI * _GIintensity * _GIColor.r;
               
                #if defined(REQUIRES_VERTEX_SHADOW_COORD_INTERPOLATOR)
                    float4 shadowCoord = input.shadowCoord;
                #elif defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                    float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                #else
                    float4 shadowCoord = float4(0, 0, 0, 0);
                #endif
                
                input.normalWS = NormalizeNormalPerPixel(input.normalWS);
                Light mainLight = GetMainLight(shadowCoord);
                half3 mainLightDir = normalize(mainLight.direction);
                half lambert = max(dot(input.normalWS, mainLightDir), 0);
                half3 customLambert = lerp(_LambertShadowColor.rgb, _LambertLightColor.rgb, abs(pow(saturate(dot(input.normalWS, mainLightDir)*0.5+0.5 - _LambertEdgeOffset),_LambertEdgeSoft)));
                half3 mainLightColor = mainLight.color;
                #if defined(_LIGHT_COOKIES)
                mainLightColor *= SampleMainLightCookie(input.positionWS);
                #endif
                
                float mainLightShadow = mainLight.shadowAttenuation * mainLight.distanceAttenuation;
                float rawShadowAtten = mainLightShadow;
                mainLightShadow = lerp(1.0,rawShadowAtten,lambert);

                //SSAO
                #if defined(_SCREEN_SPACE_OCCLUSION)
                if (IsLightingFeatureEnabled(DEBUGLIGHTINGFEATUREFLAGS_AMBIENT_OCCLUSION))
                {
                    input.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionHCS);
                    AmbientOcclusionFactor aoFactor = CreateAmbientOcclusionFactor(input.normalizedScreenSpaceUV, 1);
                    half ao = aoFactor.indirectAmbientOcclusion * aoFactor.directAmbientOcclusion;
                    half3 aoTinted = lerp(_SSAOcolor.rgb,half3(1,1,1),ao);
                    bakeGI *= aoTinted;
                    mainLightColor *= aoTinted;
                }
                #endif
               
                #ifdef _SHADOWCOLCUSTOM_ON
                // t=1 受光 → 白色（不改色）；t=0 落影 → _ShadowColor
                half3 shadowTint = lerp(_ShadowColor.rgb, half3(1,1,1), saturate(rawShadowAtten * _ShadowColor.a));
                half3 diffuseLight = mainLightColor * mainLight.distanceAttenuation * customLambert * mainLightShadow * shadowTint;
                #else
                half3 diffuseLight = mainLightColor * mainLight.distanceAttenuation * customLambert * mainLightShadow;
                #endif
           
                half3 specularLight = LightingSpecular(mainLightColor * mainLight.distanceAttenuation, mainLight.direction, normalize(input.normalWS), normalize(input.viewDirWS), _SpecularColor, _Gloss) * mainLightShadow;
                
                //计算附加光照
                float3 adddiffuseLight = float3(0,0,0);
                float3 addspecularLight = float3(0,0,0);
                float addlightShadow = 0;
                #ifdef _ADDITIONAL_LIGHTS
                uint pixelLightCount = GetAdditionalLightsCount();
                for (uint lightIndex = 0; lightIndex < pixelLightCount; ++lightIndex)
                {
                    Light light = GetAdditionalLight(lightIndex, input.positionWS.xyz,shadowCoord);
                    addlightShadow = light.shadowAttenuation * light.distanceAttenuation;
                    adddiffuseLight += LightingLambert(light.color, light.direction, input.normalWS) * addlightShadow;
                }
                #endif
                #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                adddiffuseLight += input.fogFactorAndVertexLight.yzw;
                #endif
                
                //Toon
                half4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);
                
                float3 nDirVS = mul((float3x3)UNITY_MATRIX_V, input.normalWS);    

                //Directional light SSS
                float sssValue = SubsurfaceScattering ( input.viewDirWS, mainLightDir, input.normalWS, _FrontSubsurfaceDistortion, _BackSubsurfaceDistortion,_FrontSssIntensity, _BackSssIntensity);
                half3 sssColor = lerp(_InteriorColor.rgb, mainLightColor, saturate(pow(sssValue, _InteriorColorPower))).rgb * sssValue;
                
                //Diffuse
                half4 albedo = baseMap * _BaseColor;
                
                // ================= 新增 LUT 逻辑 =================
                half3 finalAlbedo = albedo.rgb; // 默认用原色

                #ifdef _APPLYLUT_ON
                    half3 lutColor = ApplyLut2D(TEXTURE2D_ARGS(_LutMap, sampler_LutMap), albedo.rgb, 32);
                    half shadowMask = saturate(lambert * mainLightShadow); 
                    finalAlbedo = lerp(lutColor, albedo.rgb, shadowMask * _LutStrength);
                #endif
                // ===============================================
                
                half4 unlitCol = baseMap * _InteriorColor * 0.5;
                half3 diffCol = lerp(unlitCol.rgb, finalAlbedo, customLambert).rgb;   
                
                //Specular
                float specularPow = exp2((1 - _Gloss) * 10.0 + 1.0);
                float3 specularColor = ColorAlphaStrength(_SpecularColor, 1.0);
                float3 halfVector = normalize (mainLightDir + input.viewDirWS);
                float3 directSpecular = pow (max (0,dot (halfVector, input.normalWS)), specularPow) * specularColor * _Specular;
                float3 specular = directSpecular * mainLightColor;

                //Matcap
                #ifdef _USEMATCAPMAP
                half3 matcapMap = SAMPLE_TEXTURE2D(_MatcapMap, sampler_MatcapMap, nDirVS.rg * 0.5 + 0.5).rgb;
                matcapMap = RgbToHsv(matcapMap);
                matcapMap.x += _MatcapMapHue;
                matcapMap.y *= _MatcapMapSaturation;
                matcapMap.z *= _MatcapMapLightness;
                matcapMap = HsvToRgb(saturate(matcapMap));
                diffCol.rgb = MatcapBlend(diffCol.rgb, matcapMap, _MatcapMapOpacity, _MatcapBlendMode);
                #endif
                
                //Rim
                float rimValue = 1.0 - max(0, dot(input.normalWS, input.viewDirWS));
                float3 rimCol = lerp(_InteriorColor.rgb, mainLightColor, rimValue) * pow(abs(rimValue), _RimPower) * _RimIntensity ;  

                //自发光
                half3 emission = half3(0, 0, 0);
                #ifdef _USE_EMISSION
                emission = _EmissionColor.rgb * _EmissionIntensity;
                #endif
 
                //final color
                float3 diffColor = diffCol * (diffuseLight + adddiffuseLight);                    
                float3 specColor = diffCol * specular * (specularLight + addspecularLight);       
                float3 DirectLightResult = diffColor + specColor;                           
                
                float3 IndirectResult = bakeGI * diffCol;
                
                half3 color = sssColor + DirectLightResult + IndirectResult + rimCol + emission;
                half alpha = input.color.r;

                float4 result = float4(color, alpha);
                return result;
            }
            ENDHLSL
        }
        
        Pass
        {
            Name "ShadowCaster"
            Tags{"LightMode" = "ShadowCaster"}

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull[_CullMode]

            HLSLPROGRAM
            #pragma only_renderers gles gles3 glcore d3d11
            #pragma target 2.0

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing

            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            
            #pragma shader_feature _ALPHACUT_ON

            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float3 color : COLOR;
                float2 texcoord : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float2 uv : TEXCOORD0;
                float3 color : COLOR;
                float4 positionCS : SV_POSITION;
            };

            float4 GetShadowPositionHClip(Attributes input)
            {
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = TransformObjectToWorldNormal(input.normalOS);

            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));

            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif

                return positionCS;
            }

            Varyings ShadowPassVertex(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);

                output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
                output.color = input.color;
                output.positionCS = GetShadowPositionHClip(input);
                return output;
            }

            half4 ShadowPassFragment(Varyings input) : SV_TARGET
            {
                // Texture
                half4 baseMap = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv);

                // half alpha = baseMap.a * _BaseColor.a;
                half alpha = input.color.r;
            #ifdef _ALPHACUT_ON
                clip(alpha - _Cutoff);
            #endif
                return float4(0,0,0, alpha);
            }
            
            ENDHLSL
        }
        
        Pass
        {
            Name "DepthOnly"
            Tags{"LightMode" = "DepthOnly"}

            ZWrite On
            ColorMask 0
            Cull[_CullMode]

            HLSLPROGRAM
            #pragma only_renderers gles gles3 glcore d3d11
            #pragma target 2.0

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing

            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"


			struct Attributes
			{
			    float4 position     : POSITION;
			    float2 texcoord     : TEXCOORD0;
                float4 color        : COLOR;
			    UNITY_VERTEX_INPUT_INSTANCE_ID
			};

			struct Varyings
			{
			    float2 uv           : TEXCOORD0;
			    float4 positionCS   : SV_POSITION;
			    float4 color        : COLOR;
			    UNITY_VERTEX_INPUT_INSTANCE_ID
			    UNITY_VERTEX_OUTPUT_STEREO
			};
            
            half Alpha(half albedoAlpha, half4 color, half cutoff, half vertexColor)
			{
			
			    half alpha = color.a * vertexColor;

			#if defined(_ALPHATEST_ON)
			    clip(alpha - cutoff);
			#endif

			    return alpha;
			}

			Varyings DepthOnlyVertex(Attributes input)
			{
			    Varyings output = (Varyings)0;
			    UNITY_SETUP_INSTANCE_ID(input);
			    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

			    output.uv = TRANSFORM_TEX(input.texcoord, _BaseMap);
			    output.positionCS = TransformObjectToHClip(input.position.xyz);
                output.color = input.color;
			    return output;
			}
			half4 SampleAlbedoAlpha(float2 uv, TEXTURE2D_PARAM(albedoAlphaMap, sampler_albedoAlphaMap))
			{
			    return half4(SAMPLE_TEXTURE2D(albedoAlphaMap, sampler_albedoAlphaMap, uv));
			}
			half4 DepthOnlyFragment(Varyings input) : SV_TARGET
			{
			    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
			
			    Alpha(SampleAlbedoAlpha(input.uv, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap)).a, _BaseColor, _Cutoff, input.color.r);
			    return 0;
			}
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags
            {
                "LightMode" = "DepthNormals"
            }

            // -------------------------------------
            // Render State Commands
            ZWrite On
            Cull[_CullMode]

            HLSLPROGRAM
            #pragma target 2.0

            // -------------------------------------
            // Shader Stages
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment

            // -------------------------------------
            // Material Keywords
            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local _PARALLAXMAP
            #pragma shader_feature_local _ _DETAIL_MULX2 _DETAIL_SCALED
            #pragma shader_feature_local_fragment _ALPHATEST_ON

            // -------------------------------------
            // Unity defined keywords
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE

            // -------------------------------------
            // Universal Pipeline keywords

            //--------------------------------------
            // GPU Instancing
            #pragma multi_compile_instancing

            // -------------------------------------
            // Includes
            // #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            // #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            struct Attributes
            {
                float4 positionOS     : POSITION;
                float4 tangentOS      : TANGENT;
                float2 texcoord     : TEXCOORD0;
                float3 normal       : NORMAL;
                float4 color        : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS   : SV_POSITION;
                float4 color        : COLOR;
                float2 uv           : TEXCOORD1;
                half3 normalWS     : TEXCOORD2;

                #if defined(REQUIRES_WORLD_SPACE_TANGENT_INTERPOLATOR)
                half4 tangentWS    : TEXCOORD4;    // xyz: tangent, w: sign
                #endif

                half3 viewDirWS    : TEXCOORD5;

                #if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
                half3 viewDirTS     : TEXCOORD8;
                #endif

                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            half Alpha(half albedoAlpha, half4 color, half cutoff, half vertexColor)
			{
			
			    half alpha = color.a * vertexColor;

			#if defined(_ALPHATEST_ON)
			    clip(alpha - cutoff);
			#endif

			    return alpha;
			}

			half4 SampleAlbedoAlpha(float2 uv, TEXTURE2D_PARAM(albedoAlphaMap, sampler_albedoAlphaMap))
			{
			    return half4(SAMPLE_TEXTURE2D(albedoAlphaMap, sampler_albedoAlphaMap, uv));
			}

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                output.uv         = TRANSFORM_TEX(input.texcoord, _BaseMap);
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.color      = input.color;

                VertexPositionInputs vertexInput = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normalInput = GetVertexNormalInputs(input.normal, input.tangentOS);

                half3 viewDirWS = GetWorldSpaceNormalizeViewDir(vertexInput.positionWS);
                output.normalWS = half3(normalInput.normalWS);
                #if defined(REQUIRES_WORLD_SPACE_TANGENT_INTERPOLATOR) || defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
                    float sign = input.tangentOS.w * float(GetOddNegativeScale());
                    half4 tangentWS = half4(normalInput.tangentWS.xyz, sign);
                #endif

                #if defined(REQUIRES_WORLD_SPACE_TANGENT_INTERPOLATOR)
                    output.tangentWS = tangentWS;
                #endif

                #if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
                    half3 viewDirTS = GetViewDirectionTangentSpace(tangentWS, output.normalWS, viewDirWS);
                    output.viewDirTS = viewDirTS;
                #endif

                return output;
            }

            void DepthNormalsFragment( Varyings input, out half4 outNormalWS : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out float4 outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                Alpha(SampleAlbedoAlpha(input.uv, TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap)).a, _BaseColor, _Cutoff, input.color.r);

              

                #if defined(_GBUFFER_NORMALS_OCT)
                    float3 normalWS = normalize(input.normalWS);
                    float2 octNormalWS = PackNormalOctQuadEncode(normalWS);           // values between [-1, +1], must use fp32 on some platforms
                    float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);   // values between [ 0,  1]
                    half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);      // values between [ 0,  1]
                    outNormalWS = half4(packedNormalWS, 0.0);
                #else
                    float2 uv = input.uv;
       
                        float3 normalWS = input.normalWS;
                    #endif

                    outNormalWS = half4(NormalizeNormalPerPixel(normalWS), 0.0);

                #ifdef _WRITE_RENDERING_LAYERS
                    uint renderingLayers = GetMeshRenderingLayer();
                    outRenderingLayers = float4(EncodeMeshRenderingLayer(renderingLayers), 0, 0, 0);
                #endif
            }
            ENDHLSL
        }

      
    }
}