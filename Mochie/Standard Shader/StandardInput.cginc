#ifndef STANDARD_INPUT_INCLUDED
#define STANDARD_INPUT_INCLUDED
#include "StandardDefines.cginc"

void InitializeStochasticSampling(v2f i){
    #if defined(_STOCHASTIC_ON)
        #if defined(_PARALLAX_ON)
            primaryStochastic = GetStochasticSharpData(i.uv0.xy, parallaxDX.xy, parallaxDY.xy, _StochasticSharpness);
        #else
            primaryStochastic = GetStochasticSharpData(i.uv0.xy, _StochasticSharpness);
        #endif
        #if defined(_EMISSION_ON)
            #if defined(_PARALLAX_ON)
                emissionStochastic = GetStochasticSharpData(i.emissionUV, parallaxEmissionDX, parallaxEmissionDY, _StochasticSharpness);
            #else
                emissionStochastic = GetStochasticSharpData(i.emissionUV, _StochasticSharpness);
            #endif
        #endif
    #endif
    #if defined(_STOCHASTIC_DETAIL_ON)
        #if defined(_PARALLAX_ON)
            detailStochastic = GetStochasticSharpData(i.uv0.zw, parallaxDX.zw, parallaxDY.zw, _DetailStochasticSharpness);
        #else
            detailStochastic = GetStochasticSharpData(i.uv0.zw, _DetailStochasticSharpness);
        #endif
    #endif
}

void InitializeDefaultSampler(out float4 defaultSampler, out float4 defaultDetailSampler){
    defaultSampler = 0;
    defaultDetailSampler = 0;
    [branch]
    if (_ThisValueIsZero != 0){
        defaultSampler = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_DefaultSampler, sampler_DefaultSampler, 0, 0) * EPSILON;
        #if DETAIL_MASK_NEEDED
            defaultDetailSampler = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_DefaultDetailSampler, sampler_DefaultDetailSampler, 0, 0) * EPSILON;
        #endif
    }
}

void apply_debug(int index, inout float4 current, float4 value){
    bool active = (_DebugFlags & (1 << index)) > 0;

    if (active)
        current = value;
}

void apply_debug(int index, inout float4 current, float3 value){
    apply_debug(index, current, float4(value, 0));
}

void DebugView(v2f i, InputData id, LightingData ld, inout float4 diffuse){
    #if defined(_MATERIAL_DEBUG_ON)
    if (_DebugFlags != 0){
        diffuse = float4(0,0,0,1);
        apply_debug(0, diffuse, float4(id.baseColor.rgb, 1));
        apply_debug(1, diffuse, float4(id.alpha.rrr, 1));
        apply_debug(2, diffuse, float4(id.normal.rgb, 1));
        apply_debug(3, diffuse, float4(id.tsNormal.rgb, 1));
        apply_debug(4, diffuse, float4(id.vNormal.rgb, 1));
        apply_debug(5, diffuse, float4(id.roughness.rgb, 1));
        #if defined(_WORKFLOW_SPECULAR_ON)
            apply_debug(6, diffuse, float4(id.specular.rgb, 1));
        #else
            apply_debug(6, diffuse, float4(id.metallic.rgb, 1));
        #endif
        apply_debug(7, diffuse, float4(id.occlusion.rgb, 1));
        apply_debug(8, diffuse, float4(id.height.rgb, 1));
        apply_debug(9, diffuse, float4(ld.lightCol.rgb, 1));
        apply_debug(10, diffuse, float4((ld.atten * ld.NdotL).rrr, 1));
        apply_debug(11, diffuse, float4(ld.reflectionCol.rgb, 1));
        apply_debug(12, diffuse, float4(ld.specHighlightCol.rgb, 1));
        apply_debug(13, diffuse, float4(i.color.rgb, 1));
        apply_debug(14, diffuse, saturate(float4(abs(i.wind.xyz), 1)));
    }
    #endif
}

// Unused for now
// Based on https://halisavakis.com/my-take-on-shaders-color-grading-with-look-up-textures-lut/
#define COLORS 32.0
void ApplyCustomLUT(inout float3 col){
    if (_ColorGradingLUTStrength > 0 && _SampleCustomLUT == 1){
        float maxColor = COLORS - 1.0;
        float halfColX = 0.5 / _ColorGradingLUT_TexelSize.z;
        float halfColY = 0.5 / _ColorGradingLUT_TexelSize.w;
        float threshold = maxColor / COLORS;

        float xOffset = halfColX + col.r * threshold / COLORS;
        float yOffset = halfColY + col.g * threshold;
        float cell = floor(col.b * maxColor);

        float2 lutPos = float2(cell / COLORS + xOffset, yOffset);
        float4 gradedCol = MOCHIE_SAMPLE_TEX2D_SAMPLER(_ColorGradingLUT, sampler_DefaultSampler, lutPos);
        
        col = lerp(col, gradedCol, _ColorGradingLUTStrength);
    }
}
#undef COLORS

half3 Filtering(half3 col, half hue, half saturation, half brightness, half contrast, uint tonemapping, bool isPost){
    #if !defined(STANDARD_MOBILE) || defined(_FILTERING_ON)
        [branch]
        if (_Filtering == 1){
            if ((hue > 0 && hue < 1) || _MonoTint == 1){
                if (_HueMode == 0)
                    col = HueShift(col, hue, _MonoTint);
                else
                    col = HueShiftOklab(col, hue, _MonoTint);
            }
            col = lerp(dot(col, float3(0.3,0.59,0.11)), col, saturation);
            #if defined(ADD_PASS)
                if (isPost)
                    col *= contrast;
                else
                    col = GetContrast(col, contrast);
            #else
                col = GetContrast(col, contrast);
            #endif
            if (isPost){
                #if !defined(META_PASS)
                    col = Tonemap(col, tonemapping);
                #endif
                // ApplyCustomLUT(col);
            }
            col *= brightness;
        }
    #endif
    return col;
}

float2 SelectUVSet(float2 uvs[5], int selection, int swizzle, float3 worldPos, float3 localPos){
    float2 uv = uvs[0];
    uv = selection == 1 ? uvs[1] : uv;
    uv = selection == 2 ? uvs[2] : uv;
    uv = selection == 3 ? uvs[3] : uv;
    uv = selection == 4 ? uvs[4] : uv;
    float3 pos = selection == 5 ? worldPos * 0.2 + 0.5 : localPos * 0.1 + 0.5;
    float2 planar = swizzle == 0 ? pos.xy : (swizzle == 1 ? pos.xz : pos.yz);
    return selection < 5 ? uv : -planar;
}

float2 SelectAreaLitOcclusionUVSet(float2 uvs[5], float2 lightmapUV, int selection){
    float2 uv = selection == 5 ? lightmapUV : uvs[0];
    uv = selection == 1 ? uvs[1] : uv;
    uv = selection == 2 ? uvs[2] : uv;
    uv = selection == 3 ? uvs[3] : uv;
    uv = selection == 4 ? uvs[4] : uv;
    return uv;
}

void InitializeUVs(appdata v, inout v2f o){

    float2 uvs[5] = {v.uv0, v.uv1, v.uv2, v.uv3, v.uv4};
    
    o.uv0.xy = ScaleOffsetRotateScrollUV(SelectUVSet(uvs, _UVMainSet, _UVMainSwizzle, o.worldPos, o.localPos), _MainTex_ST.xy, _MainTex_ST.zw, _UVMainRotation, _UVMainScroll);
   
    #if DETAIL_MASK_NEEDED
        o.uv0.zw = ScaleOffsetRotateScrollUV(SelectUVSet(uvs, _UVDetailSet, _UVDetailSwizzle, o.worldPos, o.localPos), _DetailMainTex_ST.xy, _DetailMainTex_ST.zw, _UVDetailRotation, _UVDetailScroll);
        o.uv1.xy = ScaleOffsetRotateScrollUV(SelectUVSet(uvs, _UVDetailMaskSet, _UVDetailMaskSwizzle, o.worldPos, o.localPos), _DetailMask_ST.xy, _DetailMask_ST.zw, _UVDetailMaskRotation, _UVDetailMaskScroll);
    #endif

    #if defined(_PARALLAX_ON)
        o.uv1.zw = ScaleOffsetRotateScrollUV(SelectUVSet(uvs, _UVHeightMaskSet, _UVHeightMaskSwizzle, o.worldPos, o.localPos), _HeightMask_ST.xy, _HeightMask_ST.zw, _UVHeightMaskRotation, _UVHeightMaskScroll);
    #endif

    #if RAIN_ENABLED
        o.uv2.xy = Rotate2DCentered(SelectUVSet(uvs, _UVRainSet, _UVRainSwizzle, o.worldPos, o.localPos), _UVRainRotation) * _RainScale;
        o.uv2.zw = ScaleOffsetRotateScrollUV(SelectUVSet(uvs, _UVRainMaskSet, _UVRainMaskSwizzle, o.worldPos, o.localPos), _RainMask_ST.xy, _RainMask_ST.zw, _UVRainMaskRotation, _UVRainMaskScroll);
        o.uv3.zw = Rotate2DCentered(SelectUVSet(uvs, _UVRippleSet, _UVRippleSwizzle, o.worldPos, o.localPos), _UVRippleRotation) * _RippleScale;
    #endif

    #if defined(_EMISSION_ON)
        o.emissionUV = ScaleOffsetRotateScrollUV(SelectUVSet(uvs, _UVEmissionSet, _UVEmissionSwizzle, o.worldPos, o.localPos), _EmissionMap_ST.xy, _EmissionMap_ST.zw, _UVEmissionRotation, _UVEmissionScroll);
        o.uv3.xy = ScaleOffsetRotateScrollUV(SelectUVSet(uvs, _UVEmissionMaskSet, _UVEmissionMaskSwizzle, o.worldPos, o.localPos), _EmissionMask_ST.xy, _EmissionMask_ST.zw, _UVEmissionMaskRotation, _UVEmissionMaskScroll);
    #endif

    #if AUDIOLINK_VERTEX
        o.audioLinkEmission = _AudioLinkEmission > 0 ? GetAudioLinkEmission() : 1;
    #endif

    #if defined(LIGHTMAP_ON) || defined(LTCGI)
        o.lightmapUV.xy = v.uv1 * unity_LightmapST.xy + unity_LightmapST.zw;
    #endif
    #if defined(DYNAMICLIGHTMAP_ON)
        o.lightmapUV.zw = v.uv2.xy * unity_DynamicLightmapST.xy + unity_DynamicLightmapST.zw;
    #endif
    
    #if defined(_AREALIT_ON)
        o.uv4.xy = SelectAreaLitOcclusionUVSet(uvs, v.uv1 * unity_LightmapST.xy + unity_LightmapST.zw, _AreaLitOcclusionUVSet);
        o.uv4.xy = TRANSFORM_TEX(o.uv4.xy, _AreaLitOcclusion);
    #endif

    #if !defined(STANDARD_MOBILE)
        if (_AlphaSource == 1){
            o.uv4.zw = ScaleOffsetRotateScrollUV(SelectUVSet(uvs, _UVAlphaMaskSet, _UVAlphaMaskSwizzle, o.worldPos, o.localPos), _AlphaMask_ST.xy, _AlphaMask_ST.zw, _UVAlphaMaskRotation, _UVAlphaMaskScroll);
        }

        if (_PuddleToggle == 1){
            o.uv5.xy = ScaleOffsetRotateScrollUV(SelectUVSet(uvs, _UVPuddleSet, _UVPuddleSwizzle, o.worldPos, o.localPos), _PuddleTexture_ST.xy, _PuddleTexture_ST.zw, _UVPuddleRotation, _UVPuddleScroll);
        }
    #endif
}

bool TriplanarRead(float weight){
    #if defined(SHADER_API_MOBILE)
        return true;
    #else
        float quad = weight > 0 ? 1 : 0;
        quad += abs(ddx_fine(quad));
        quad += abs(ddy_fine(quad));
        return quad > 0;
    #endif
}

float4 triplanar_color(Texture2D tex, SamplerState samp, float4 tilingOffset, float blendFactor = 2)
{
    float3 surfaceNormal = _TriplanarCoordSpace == 1 ? worldVertexNormal : localVertexNormal;
    float3 worldPos = _TriplanarCoordSpace == 1 ? worldVertexPos : localVertexPos;

    float3 blend = pow(abs(surfaceNormal.xyz), blendFactor);
    blend /= dot(blend, float3(1,1,1));

    float4 result = 0;

    float2 uvX = tilingOffset.xy * worldPos.zy + tilingOffset.zw;
    float2 uvY = tilingOffset.xy * worldPos.xz + tilingOffset.zw;
    float2 uvZ = tilingOffset.xy * worldPos.xy + tilingOffset.zw;

    // these keep a UV checker texture oriented sensibly
    if (surfaceNormal.x < 0)
        uvX.x *= -1;

    if (surfaceNormal.z > 0)
        uvZ.x *= -1;

    [branch]
    if (TriplanarRead(blend.x))
        result += blend.x * tex.Sample(samp, uvX);
    [branch]
    if (TriplanarRead(blend.y))
        result += blend.y * tex.Sample(samp, uvY);
    [branch]
    if (TriplanarRead(blend.z))
        result += blend.z * tex.Sample(samp, uvZ);

    return result;
}

// bless bgolus
// https://bgolus.medium.com/normal-mapping-for-a-triplanar-shader-10bf39dca05a
float3 triplanar_normal(Texture2D tex, SamplerState samp, float4 tilingOffset, float strength, float blendFactor = 2)
{
    float3 surfaceNormal = _TriplanarCoordSpace == 1 ? worldVertexNormal : localVertexNormal;
    float3 worldPos = _TriplanarCoordSpace == 1 ? worldVertexPos : localVertexPos;

    float3 blend = pow(abs(surfaceNormal.xyz), blendFactor);
    blend /= dot(blend, float3(1,1,1));
    
    float2 uvX = tilingOffset.xy * worldPos.zy + tilingOffset.zw;
    float2 uvY = tilingOffset.xy * worldPos.xz + tilingOffset.zw;
    float2 uvZ = tilingOffset.xy * worldPos.xy + tilingOffset.zw;

    // th
    if (surfaceNormal.x < 0)
        uvX.x *= -1;

    if (surfaceNormal.z > 0)
        uvZ.x *= -1;

    half3 tnormalX = 0;
    half3 tnormalY = 0;
    half3 tnormalZ = 0;
    [branch]
    if (TriplanarRead(blend.x))
        tnormalX = UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, samp, uvX), strength);
    [branch]
    if (TriplanarRead(blend.y))
        tnormalY = UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, samp, uvY), strength);
    [branch]
    if (TriplanarRead(blend.z))
        tnormalZ = UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, samp, uvZ), strength);

    if (surfaceNormal.x < 0)
        tnormalX.x *= -1;

    if (surfaceNormal.z > 0)
        tnormalZ.x *= -1;

    // this reinterprets the tangent-space normals as
    // world-space normals
    half3 normalX = half3(0.0, tnormalX.yx);
    half3 normalY = half3(tnormalY.x, 0.0, tnormalY.y);
    half3 normalZ = half3(tnormalZ.xy, 0.0);
    
    // World normals are flipped on back faces already
    if (_TriplanarCoordSpace == 0)
        surfaceNormal *= localNormalSign;

    // Triblend normals and add to world normal
    float3 result = 
        normalX.xyz * blend.x +
        normalY.xyz * blend.y +
        normalZ.xyz * blend.z +
        surfaceNormal;

    if (_TriplanarCoordSpace == 0)
        result = UnityObjectToWorldNormal(result);

    return normalize(result);
}

// Unused for now - works but has some quirks
float4 tex2Dbi(Texture2D tex, float k){

    float3 n = _TriplanarCoordSpace == 1 ? abs(worldVertexNormal) : abs(localVertexNormal);
    float3 p = _TriplanarCoordSpace == 1 ? worldVertexPos : localVertexPos;
    float3 dpdx = ddx(p);
    float3 dpdy = ddy(p);

    // determine major axis (in x; yz are following axis)
    int3 ma =  (n.x>n.y && n.x>n.z) ? int3(0,1,2) :
               (n.y>n.z)            ? int3(1,2,0) :
                                      int3(2,0,1) ;
    // determine minor axis (in x; yz are following axis)
    int3 mi =  (n.x<n.y && n.x<n.z) ? int3(0,1,2) :
               (n.y<n.z)            ? int3(1,2,0) :
                                      int3(2,0,1) ;
    // determine median axis (in x;  yz are following axis)
    int3 me = clamp(3 - mi - ma, 0, 2); 
    
    // project+fetch
    float4 x = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_DefaultSampler, float2(p[ma.y], p[ma.z]), float2(dpdx[ma.y],dpdx[ma.z]), float2(dpdy[ma.y],dpdy[ma.z]) );
    float4 y = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_DefaultSampler, float2(p[me.y], p[me.z]), float2(dpdx[me.y],dpdx[me.z]), float2(dpdy[me.y],dpdy[me.z]) );
    
    // blending
    float2 w = float2(n[ma.x],n[me.x]);
    w = clamp( (w-0.5773)/(1.0-0.5773), 0.0, 1.0 );
    w = pow( w, 5/8.0 );
    return (x*w.x + y*w.y) / (w.x + w.y);
}

half4 SampleTexture(Texture2D tex, float2 uv){
    half4 texSample = 0;
    #if defined(_STOCHASTIC_ON)
        texSample = tex2DstochSharp(tex, sampler_DefaultSampler, primaryStochastic);
    #elif defined(_TRIPLANAR_ON)
        texSample = triplanar_color(tex, sampler_DefaultSampler, _MainTex_ST);
    #elif defined(_SUPERSAMPLING_ON) && defined(_PARALLAX_ON)
        texSample = tex2Dsuper(tex, sampler_DefaultSampler, uv, parallaxDX.xy, parallaxDY.xy);
    #elif defined(_SUPERSAMPLING_ON)
        texSample = tex2Dsuper(tex, sampler_DefaultSampler, uv);
    #elif defined(_PARALLAX_ON)
        texSample = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_DefaultSampler, uv, parallaxDX.xy, parallaxDY.xy);
    #else
        texSample = MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, sampler_DefaultSampler, uv);
    #endif
    return texSample;
}

float ApplyParallaxHeight(inout v2f i, float3 viewDir, bool isFrontFace){
    float rayDistance = 0;
    #if defined(_PARALLAX_ON)
        float4 uvDX = ddx(i.uv0);
        float4 uvDY = ddy(i.uv0);
        #if defined(_EMISSION_ON)
            float2 emissionDX = ddx(i.emissionUV);
            float2 emissionDY = ddy(i.emissionUV);
        #endif
        float2 rayPixels;
        float rayLength;
        float2 ray = GetParallaxRay(ddx(i.worldPos), ddy(i.worldPos), i.normal, viewDir, uvDX.xy, uvDY.xy, rayPixels, rayLength);
        float strength = 0;
        [branch]
        if (isFrontFace){
            float mask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_HeightMask, sampler_DefaultSampler, i.uv1.zw)[_HeightMaskChannel];
            strength = _HeightStrength * mask * GetParallaxFalloff(_HeightFalloff, i.worldPos, _HeightMinRange, _HeightMaxRange);
        }
        #if WETNESS_ENABLED
            parallaxFlatten = _WetnessNormalsToggle == 1 ? wetness.y * _WetnessNormals : 0;
            #if defined(_WORKFLOW_PACKED_ON)
                parallaxFlatHeight = dot(_PackedMap.SampleLevel(sampler_DefaultSampler, 0, 16), GetParallaxChannelMask(_HeightChannel)) + _HeightOffset;
            #else
                parallaxFlatHeight = _HeightMap.SampleLevel(sampler_DefaultSampler, 0, 16).g + _HeightOffset;
            #endif
        #endif
        #if defined(_WORKFLOW_PACKED_ON)
            parallaxOffset = GetParallaxOcclusionOffset(_PackedMap, sampler_DefaultSampler, _HeightChannel, i.uv0.xy, uvDX.xy, uvDY.xy, ray, rayPixels, _PackedMap_TexelSize.zw, strength, _HeightOffset, _HeightSteps, _HeightRefineSteps, finalSurfaceHeight);
        #else
            parallaxOffset = GetParallaxOcclusionOffset(_HeightMap, sampler_DefaultSampler, 1, i.uv0.xy, uvDX.xy, uvDY.xy, ray, rayPixels, _HeightMap_TexelSize.zw, strength, _HeightOffset, _HeightSteps, _HeightRefineSteps, finalSurfaceHeight);
        #endif

        float2 mainTiling = abs(_MainTex_ST.xy) > 0.0001 ? _MainTex_ST.xy : 0.0001;
        i.uv0.xy += parallaxOffset;
        i.uv0.zw += parallaxOffset * (_DetailMainTex_ST.xy / mainTiling);
        i.uv1.xy += parallaxOffset * (_DetailMask_ST.xy / mainTiling);
        i.uv3.xy += parallaxOffset * (_EmissionMask_ST.xy / mainTiling);
        i.uv4.xy += parallaxOffset * (_AreaLitOcclusion_ST.xy / mainTiling);
        i.uv4.zw += parallaxOffset * (_AlphaMask_ST.xy / mainTiling);
        i.uv5.xy += parallaxOffset * (_PuddleTexture_ST.xy / mainTiling) * lerp(_PuddleHeightStrength, 1, _PuddleUseHeightMap);
        if (_ApplyHeightOffset == 1){
            i.lightmapUV.xy += parallaxOffset * (unity_LightmapST.xy / mainTiling) * 0.5;
            i.lightmapUV.zw += parallaxOffset * (unity_DynamicLightmapST.xy / mainTiling) * 0.5;
        }
        parallaxDX = GetParallaxDerivative(ddx(i.uv0), uvDX);
        parallaxDY = GetParallaxDerivative(ddy(i.uv0), uvDY);
        #if defined(_EMISSION_ON)
            i.emissionUV += parallaxOffset * (_EmissionMap_ST.xy / mainTiling);
            parallaxEmissionDX = GetParallaxDerivative(ddx(i.emissionUV), emissionDX);
            parallaxEmissionDY = GetParallaxDerivative(ddy(i.emissionUV), emissionDY);
        #endif
        rayDistance = (1 - finalSurfaceHeight) * strength * rayLength;
    #endif
    return rayDistance;
}

half4 SampleDetailTexture(Texture2D tex, float2 uv){
    half4 texSample = 0;
    #if defined(_STOCHASTIC_DETAIL_ON)
        texSample = tex2DstochSharp(tex, sampler_DefaultDetailSampler, detailStochastic);
    #elif defined(_TRIPLANAR_DETAIL_ON)
        texSample = triplanar_color(tex, sampler_DefaultDetailSampler, _DetailMainTex_ST);
    #elif defined(_SUPERSAMPLING_DETAIL_ON) && defined(_PARALLAX_ON)
        texSample = tex2Dsuper(tex, sampler_DefaultDetailSampler, uv, parallaxDX.zw, parallaxDY.zw);
    #elif defined(_SUPERSAMPLING_DETAIL_ON)
        texSample = tex2Dsuper(tex, sampler_DefaultDetailSampler, uv);
    #elif defined(_PARALLAX_ON)
        texSample = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_DefaultDetailSampler, uv, parallaxDX.zw, parallaxDY.zw);
    #else
        texSample = MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, sampler_DefaultDetailSampler, uv);
    #endif
    return texSample;
}

float CalcMipLevel(float2 texture_coord){
    float2 dx = ddx(texture_coord);
    float2 dy = ddy(texture_coord);
    float delta_max_sqr = max(dot(dx, dx), dot(dy, dy));
    return max(0.0, 0.5 * log2(delta_max_sqr));
}

float CutoutAlpha(float alpha, float2 uv, float2 screenPos){
    float alphaWidth = max(fwidth(alpha), 0.0001);
    if (_SoftenEdgeToggle == 1)
        alpha = SoftenEdge(alpha, screenPos, _SoftenEdge, _SoftenEdgeBias);
    float cleanAlpha = (alpha - _Cutoff) / alphaWidth + 0.5;
    if (_MipMapRescaling == 1)
        cleanAlpha *= 1 + CalcMipLevel(uv * lerp(_MainTex_TexelSize.zw, _AlphaMask_TexelSize.zw, _AlphaSource)) * _MipMapScale;

    // this crashed fen lol
    // #if defined(SHADER_API_METAL) || defined(SHADER_API_GLES) || defined(SHADER_API_GLES3)
    //     if (GetRenderTargetSampleCount() == 1){
    //         clip(cleanAlpha - _Cutoff);
    //     }
    // #endif
    return cleanAlpha;
}

half4 SampleBaseColor(float2 uv, float2 alphaUV, half vertAlpha, float2 screenPos){
    half4 baseColor = SampleTexture(_MainTex, uv) * _Color;
    #if !defined(STANDARD_MOBILE)
        if (_AlphaSource == 1)
            baseColor.a = MOCHIE_SAMPLE_TEX2D_SAMPLER(_AlphaMask, sampler_DefaultSampler, alphaUV)[_AlphaMaskChannel] * _AlphaMaskOpacity;
        else if (_AlphaSource == 2)
            baseColor.a = vertAlpha;
    #endif
    #if defined(_ALPHATEST_ON)
        baseColor.a = CutoutAlpha(baseColor.a, lerp(uv, alphaUV, _AlphaSource), screenPos);
    #endif
    baseColor.rgb = Filtering(baseColor.rgb, _Hue, _Saturation, _Brightness, _Contrast, 0, false);
    return baseColor;
}

half4 SampleDetailBaseColor(float2 uv){
    half4 detailBaseColor = SampleDetailTexture(_DetailMainTex, uv) * _DetailColor;
    detailBaseColor.rgb = Filtering(detailBaseColor.rgb, _HueDet, _SaturationDet, _BrightnessDet, _ContrastDet, 0, false);
    return detailBaseColor;
}

half2 GetMirrorWrapSign(float2 uv, half2 mirror){
    return 1 - 2 * mirror * step(0.5, frac(uv * 0.5));
}

half3 SampleNormalMap(float2 uv){
    half3 normal = UnpackScaleNormal(SampleTexture(_NormalMap, uv), _NormalStrength);
    #if !defined(_STOCHASTIC_ON)
        normal.xy *= GetMirrorWrapSign(uv, _MirrorWrap.xy);
    #endif
    return normal;
}

half3 SampleDetailNormalMap(float2 uv, half mask){
    half3 normal = UnpackScaleNormal(SampleDetailTexture(_DetailNormalMap, uv), _DetailNormalStrength * mask);
    #if !defined(_STOCHASTIC_DETAIL_ON)
        normal.xy *= GetMirrorWrapSign(uv, _MirrorWrap.zw);
    #endif
    return normal;
}

half4 SamplePackedMap(float2 uv){
    return SampleTexture(_PackedMap, uv);
}

half4 SampleDetailPackedMap(float2 uv){
    return SampleDetailTexture(_DetailPackedMap, uv);
}

float4 SampleSpecularMap(float2 uv){
    float4 spec = float4(_SpecCol.rgb, 1);
    [branch]
    if (_SampleSpecular == 1){
        spec = SampleTexture(_SpecGlossMap, uv);
        spec.rgb *= _SpecTint.rgb;
    }
    return spec;
}

half4 SampleMetallicMap(float2 uv){
    half4 metallic = _MetallicStrength;
    [branch]
    if (_SampleMetallic == 1){
        metallic = SampleTexture(_MetallicMap, uv) * _MetallicStrength;
    }
    return metallic;
}

half4 SampleDetailMetallicMap(float2 uv){
    return SampleDetailTexture(_DetailMetallicMap, uv);
}

half4 SampleRoughnessMap(float2 uv){
    half4 roughness = _RoughnessStrength;
    [branch]
    if (_SampleRoughness == 1){
        roughness = SampleTexture(_RoughnessMap, uv) * _RoughnessStrength;
    }
    return roughness;
}

half4 SampleDetailRoughnessMap(float2 uv){
    return SampleDetailTexture(_DetailRoughnessMap, uv);
}

half4 SampleOcclusionMap(float2 uv){
    half4 occlusion = 1;
    [branch]
    if (_SampleOcclusion == 1){
        occlusion = lerp(1, SampleTexture(_OcclusionMap, uv), _OcclusionStrength);
    }
    return occlusion;
}

half4 SampleDetailOcclusionMap(float2 uv){
    return SampleDetailTexture(_DetailOcclusionMap, uv);
}

#if defined(_EMISSION_ON)
half4 SampleEmissionTexture(float2 uv){
    half4 texSample = 0;
    #if defined(_STOCHASTIC_ON)
        texSample = tex2DstochSharp(_EmissionMap, sampler_DefaultSampler, emissionStochastic);
    #elif defined(_TRIPLANAR_ON)
        texSample = triplanar_color(_EmissionMap, sampler_DefaultSampler, _EmissionMap_ST);
    #elif defined(_SUPERSAMPLING_ON) && defined(_PARALLAX_ON)
        texSample = tex2Dsuper(_EmissionMap, sampler_DefaultSampler, uv, parallaxEmissionDX, parallaxEmissionDY);
    #elif defined(_SUPERSAMPLING_ON)
        texSample = tex2Dsuper(_EmissionMap, sampler_DefaultSampler, uv);
    #elif defined(_PARALLAX_ON)
        texSample = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(_EmissionMap, sampler_DefaultSampler, uv, parallaxEmissionDX, parallaxEmissionDY);
    #else
        texSample = MOCHIE_SAMPLE_TEX2D_SAMPLER(_EmissionMap, sampler_DefaultSampler, uv);
    #endif
    return texSample;
}

half4 SampleEmissionMap(float2 uv){
    half4 emissionMap = SampleEmissionTexture(uv) * pow(_EmissionColor, 2.2) * _EmissionStrength;
    emissionMap.rgb = Filtering(emissionMap.rgb, _HueEmiss, _SaturationEmiss, _BrightnessEmiss, _ContrastEmiss, 0, false);
    return emissionMap;
}

half4 GetEmission(v2f i){
    half4 emissTex = SampleEmissionMap(i.emissionUV);
    #if !defined(STANDARD_MOBILE)
        emissTex *= GetWave(_EmissionPulseWave, _EmissionPulseSpeed, _EmissionPulseStrength);
        emissTex *= MOCHIE_SAMPLE_TEX2D_SAMPLER(_EmissionMask, sampler_DefaultSampler, i.uv3.xy)[_EmissionMaskChannel];
    #endif

    #if defined(META_PASS)
        #if !defined(STANDARD_MOBILE) || (defined(_AUDIOLINK_ON) && defined(_AUDIOLINK_META_ON))
            [branch]
            if (_AudioLinkEmission > 0 && _AudioLinkEmissionMeta > 0)
                emissTex *= GetAudioLinkEmission();
        #endif
    #elif AUDIOLINK_VERTEX
        emissTex *= i.audioLinkEmission;
    #elif AUDIOLINK_ENABLED
        [branch]
        if (_AudioLinkEmission > 0)
            emissTex *= GetAudioLinkEmission();
    #endif

    return emissTex;
}
#endif

float3 project(float3 a, float3 b)
{
    return b * dot(a, b) / dot(b, b);
}

float3x3 calculate_planar_tbn(float3x3 tangentToWorld, bool localSpace, int swizzle)
{
    float3 normal = tangentToWorld[2];
    float3 tangent = 0;
    float3 bitangent = 0;

    switch (swizzle)
    {
    case 0:
        tangent.x = bitangent.y = -1;
        break;
    case 1:
        tangent.x = bitangent.z = -1;
        break;
    case 2:
        tangent.y = bitangent.z = -1;
        break;
    default:
        break;
    }

    normal = normalize(normal);
    if (localSpace)
    {
        tangent = normalize(mul((float3x3) unity_ObjectToWorld, tangent));
        bitangent = normalize(mul((float3x3) unity_ObjectToWorld, bitangent));
    }

    // give up if the vectors are not linearly independent
    if (abs(dot(normal, tangent)) < 0.999 && abs(dot(normal, bitangent)) < 0.999)
    {
        tangent = tangent - project(tangent, normal);
        bitangent = bitangent - project(bitangent, normal) - project(bitangent, tangent);

        tangentToWorld[0] = normalize(tangent);
        tangentToWorld[1] = normalize(bitangent);
    }

    return tangentToWorld;
}

void CalculateNormals(v2f i, inout InputData id, float3x3 tangentToWorld, float detailMask){

    id.vNormal = i.normal;
    id.tsNormal = half3(0,0,1);

    _NormalStrength *= 1-id.puddleMask;
    _DetailNormalStrength *= 1-id.puddleMask;

    half3 tsNormalBase;
    half3 tsNormalDetail;

    float3x3 tbnDetail = tangentToWorld;

    // this should be skipped if we're using triplanar sampling – the _UVMainSet property isn't even shown in
    // the inspector when using this sampling mode
    #if !defined(_TRIPLANAR_DETAIL_ON)
    if (_UVDetailSet == 5 || _UVDetailSet == 6)
    {
        tbnDetail = calculate_planar_tbn(tangentToWorld, _UVDetailSet == 6, _UVDetailSwizzle);
    }
    #endif

    // same rationale as above
    #if !defined(_TRIPLANAR_ON)
    if (_UVMainSet == 5 || _UVMainSet == 6)
    {
        // Does this save registers vs. creating a new tbnMain variable? I'm guessing it does
        tangentToWorld = calculate_planar_tbn(tangentToWorld, _UVMainSet == 6, _UVMainSwizzle);
    }
    #endif

    #if NORMALMAP_ENABLED
        tsNormalBase = half3(0,0,1);
        [branch]
        if (_SampleNormal == 1){
            #if defined(_TRIPLANAR_ON)
                tsNormalBase = mul(triplanar_normal(_NormalMap, sampler_DefaultSampler, _MainTex_ST, _NormalStrength), transpose(tangentToWorld));
            #else
                tsNormalBase = SampleNormalMap(i.uv0.xy);
            #endif
        }
    #endif
    
    #if defined(_DETAIL_NORMAL_ON)
        half detailStrength = detailMask;
        #if NORMALMAP_ENABLED
            // Replace fades to the whole detail normal
            if (_SampleNormal == 1 && _DetailMaskMode == 1)
                detailStrength = 1;
        #endif
        #if defined(_TRIPLANAR_DETAIL_ON)
            // even though this is the detail texture, we need to have all of our normals in the same tangent space – so, use tangentToWorld here
            tsNormalDetail = mul(triplanar_normal(_DetailNormalMap, sampler_DefaultDetailSampler, _DetailMainTex_ST, _DetailNormalStrength * detailStrength), transpose(tangentToWorld));
        #else
            tsNormalDetail = SampleDetailNormalMap(i.uv0.zw, detailStrength);
            // we now need to decide if this is the correct tangent-space!

            // if triplanar sampling is enabled for the main texture, then we act like it's using UV0.
            // otherwise, we check if the UV sources are incompatible: this happens when they aren't equal AND
            // when they aren't both from a UV map
            #if defined(_TRIPLANAR_ON)
                if (_UVDetailSet == 5 || _UVDetailSet == 6)
            #else
                if (_UVDetailSet != _UVMainSet && (_UVMainSet >= 5 || _UVDetailSet >= 5))
            #endif
                {
                    tsNormalDetail = mul(tsNormalDetail, tbnDetail);
                    tsNormalDetail = mul(tsNormalDetail, transpose(tangentToWorld));
                }
                    
        #endif
    #endif
    
    #if NORMALMAP_ENABLED && !defined(_DETAIL_NORMAL_ON)
        id.tsNormal = tsNormalBase;
    #elif !NORMALMAP_ENABLED && defined(_DETAIL_NORMAL_ON)
        id.tsNormal = tsNormalDetail;
    #elif NORMALMAP_ENABLED && defined(_DETAIL_NORMAL_ON)
        half3 blendedNormal0 = BlendNormals(tsNormalBase, tsNormalDetail);
        half3 blendedNormal1 = lerp(tsNormalBase, tsNormalDetail, detailMask);
        id.tsNormal = _SampleNormal == 1 ? lerp(blendedNormal0, blendedNormal1, _DetailMaskMode) : tsNormalDetail;
    #endif

    ApplyRainNormal(i, id);

    #if NORMALMAP_ENABLED || defined(_DETAIL_NORMAL_ON) || RAIN_ENABLED
        id.normal = Unity_SafeNormalize(mul(id.tsNormal, tangentToWorld));
    #else
        id.normal = id.vNormal;
    #endif
}

void ApplyGSAA(float3 normal, inout half4 roughness){
    #if !defined(STANDARD_MOBILE) || defined(_GSAA_ON)
        if (_GSAAToggle == 1){
            float3 normalDDX = ddx(normal);
            float3 normalDDY = ddy(normal);
            float dotX = dot(normalDDX, normalDDX);
            float dotY = dot(normalDDY, normalDDY);
            float base = saturate(max(dotX, dotY));
            roughness = max(roughness, pow(base, 0.333)*_GSAAStrength);
        }
    #endif
}

#if WETNESS_ENABLED
void ApplyStandardWetness(inout InputData id){
    float4 parts = GetWetnessParts(_WetnessDarkening, _WetnessRoughnessToggle, _WetnessRoughness, _WetnessOcclusionToggle, _WetnessOcclusion, _WetnessNormalsToggle, _WetnessNormals);
    float roughness = id.roughness.x;
    ApplyWetness(wetness, parts, id.metallic.x, id.baseColor.rgb, roughness);
    id.roughness = roughness;
    id.normal = normalize(lerp(id.normal, id.vNormal, wetness.y * parts.w));
    id.occlusion = lerp(id.occlusion, 1, wetness.y * parts.z);
}
#endif

void InitializeInputData(v2f i, inout InputData id, float3x3 tangentToWorld, bool isFrontFace){

    id.facingAngle = abs(dot(i.normal, float3(0,1,0)));
    id.isFrontFace = isFrontFace;

    half detailMask = 1;
    #if (DETAIL_MASK_NEEDED) && !defined(MOBILE_NO_DETAIL_MASK)
        detailMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_DetailMask, sampler_DefaultSampler, i.uv1.xy)[_DetailMaskChannel];
    #endif

    id.baseColor = SampleBaseColor(i.uv0.xy, i.uv4.zw, i.color.a, i.pos.xy);
    #if IS_TRANSPARENT
        id.alpha = saturate(id.baseColor.a);
    #else
        id.alpha = 1;
    #endif
    #if defined(_DETAIL_MAINTEX_ON)
        half4 detailBaseColor = SampleDetailBaseColor(i.uv0.zw);
        half3 blendedBaseColor = BlendColorsAlpha(id.baseColor, detailBaseColor, _DetailMainTexBlend, detailBaseColor.a);
        blendedBaseColor = lerp(blendedBaseColor, detailBaseColor, _DetailMaskMode);
        id.baseColor.rgb = lerp(id.baseColor, blendedBaseColor, _DetailMainTexStrength * detailMask);
    #endif
    if (_VertexBaseColor == 1)
        id.baseColor *= i.color;

    #if !defined(STANDARD_MOBILE)
        CalculatePuddleMask(i, id);
    #endif

    CalculateNormals(i, id, tangentToWorld, detailMask);
    
    #if defined(_WORKFLOW_PACKED_ON)
        half4 packedMap = SamplePackedMap(i.uv0.xy);
        id.metallic = packedMap[_MetallicChannel] * _PackedMetallicStrength;
        id.roughness = packedMap[_RoughnessChannel] * _PackedRoughnessStrength;
        id.occlusion = lerp(1, packedMap[_OcclusionChannel], _PackedOcclusionStrength);
    #elif defined(_WORKFLOW_SPECULAR_ON)
        id.specular = SampleSpecularMap(i.uv0.xy);
        if (_SmoothnessSource == 1)
            id.roughness = id.specular.a * _RoughnessStrength;
        else
            id.roughness = SampleRoughnessMap(i.uv0.xy).g;
        id.occlusion = SampleOcclusionMap(i.uv0.xy).g;
        id.metallic = 0;
    #else
        id.metallic = SampleMetallicMap(i.uv0.xy).g;
        id.roughness = SampleRoughnessMap(i.uv0.xy).g;
        id.occlusion = SampleOcclusionMap(i.uv0.xy).g;
    #endif

    half blendedMetallic, blendedRoughness, blendedOcclusion;
    blendedMetallic = blendedRoughness = blendedOcclusion = 0;
    #if defined(_WORKFLOW_DETAIL_PACKED_ON)
        half4 detailPackedMap = SampleDetailPackedMap(i.uv0.zw);
        if (_DetailMaskMode == 1){
            blendedMetallic = detailPackedMap[_DetailMetallicChannel];
            blendedRoughness = detailPackedMap[_DetailRoughnessChannel];
            blendedOcclusion = detailPackedMap[_DetailOcclusionChannel];
        }
        else {
            blendedMetallic = BlendScalarsAlpha(id.metallic, detailPackedMap[_DetailMetallicChannel], _DetailMetallicBlend, detailPackedMap.a);
            blendedRoughness = BlendScalarsAlpha(id.roughness, detailPackedMap[_DetailRoughnessChannel], _DetailRoughnessBlend, detailPackedMap.a);
            blendedOcclusion = BlendScalarsAlpha(id.occlusion, detailPackedMap[_DetailOcclusionChannel], _DetailOcclusionBlend, detailPackedMap.a);
        }
        id.metallic = lerp(id.metallic, saturate(blendedMetallic), _DetailMetallicStrength * detailMask);
        id.roughness = lerp(id.roughness, blendedRoughness, _DetailRoughnessStrength * detailMask);
        id.occlusion = lerp(id.occlusion, saturate(blendedOcclusion), _DetailOcclusionStrength * detailMask);
    #else
        #if defined(_DETAIL_METALLIC_ON)
            half4 detailMetallic = SampleDetailMetallicMap(i.uv0.zw);
            blendedMetallic = BlendScalarsAlpha(id.metallic, detailMetallic, _DetailMetallicBlend, detailMetallic.a);
            blendedMetallic = lerp(blendedMetallic, detailMetallic, _DetailMaskMode);
            id.metallic = lerp(id.metallic, saturate(blendedMetallic), _DetailMetallicStrength * detailMask);
        #endif
        #if defined(_DETAIL_ROUGHNESS_ON)
            half4 detailRoughness = SampleDetailRoughnessMap(i.uv0.zw);
            blendedRoughness = BlendScalarsAlpha(id.roughness, detailRoughness, _DetailRoughnessBlend, detailRoughness.a);
            blendedRoughness = lerp(blendedRoughness, detailRoughness, _DetailMaskMode);
            id.roughness = lerp(id.roughness, blendedRoughness, _DetailRoughnessStrength * detailMask);
        #endif
        #if defined(_DETAIL_OCCLUSION_ON)
            half4 detailOcclusion = SampleDetailOcclusionMap(i.uv0.zw);
            blendedOcclusion = BlendScalarsAlpha(id.occlusion, detailOcclusion, _DetailOcclusionBlend, detailOcclusion.a);
            blendedOcclusion = lerp(blendedOcclusion, detailOcclusion, _DetailMaskMode);
            id.occlusion = lerp(id.occlusion, saturate(blendedOcclusion), _DetailOcclusionStrength * detailMask);
        #endif
    #endif

    id.roughness = abs(_SmoothnessToggle - id.roughness);

    #if !defined(STANDARD_MOBILE)
        ApplyPuddles(i, id);
    #endif

    #if WETNESS_ENABLED
        ApplyStandardWetness(id);
    #endif

    id.diffuse = id.baseColor;

    #if defined(_RAIN_DROPLETS_ON) || defined(_RAIN_AUTO_ON)
        id.rainFlipbook = smoothstep(0, 0.1, id.rainFlipbook);
        id.rainFlipbook *= smoothstep(0, 0.1, rainStrength);
        #if defined(_RAIN_AUTO_ON)
            id.rainFlipbook *= rainThreshold;
        #endif
        id.roughness = saturate(id.roughness-id.rainFlipbook);
    #endif

    #if !defined(META_PASS)
        ApplyGSAA(id.vNormal, id.roughness);
    #endif

    #if defined(_EMISSION_ON)
        id.emission = GetEmission(i);
    #endif
}

#endif