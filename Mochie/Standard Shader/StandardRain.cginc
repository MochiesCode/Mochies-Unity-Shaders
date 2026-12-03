#ifndef STANDARD_RAIN_INCLUDED
#define STANDARD_RAIN_INCLUDED

float horizonAdj;

float GetHorizonAdjustment(float3 worldPos, float3 normal){
    float3 viewDir = normalize(GetCameraPos() - worldPos);
    float vdn = abs(dot(viewDir, normal));
    float rim = saturate(1-pow(1-vdn, 3));
    rim = smoothstep(0, max(1-_RippleHorizonAdjustmentDistance, 0.0001), rim * rim);
    return rim;
}

float3 GetFlipbookNormals(float2 uv, float4 uvGrad, inout float flipbookBase, float mask){
    rainStrength = _RainStrength * mask;
    return GetDropletFlipbookNormal(_RainSheet, uv, uvGrad, _RainColumns, _RainRows, _RainSpeed, _RainStrength, mask, flipbookBase);
}

void ApplyExtraDroplets(float2 uv, float4 uvGrad, inout float3 rainNormal, inout float flipbookBase, float mask){
    ApplyDynamicDroplets(_DropletMask, uv, uvGrad, _DynamicDroplets, _RainStrength, _RainSpeed, mask, rainNormal, flipbookBase);
}

float3 GetRippleNormal(v2f i, InputData id, float rainMask, float horizonAdjustment, float4 uvGrad){
    float3 rainNormal = 0;
    [branch]
    if (_PuddleToggle == 1){
        float3 dryRain = 0;
        float3 puddleRain = 0;
        [branch]
        if (id.puddleMask < 1)
            dryRain = GetRipplesNormal(i.uv3.zw, uvGrad, 1, _RippleStrength*rainMask*horizonAdjustment, _RippleSpeed, _RippleSize, _RippleDensity);
        [branch]
        if (id.puddleMask > 0)
            puddleRain = GetRipplesNormal(i.uv3.zw, uvGrad, 1, _PuddleRippleStrength*rainMask*horizonAdjustment, _PuddleRippleSpeed, _PuddleRippleSize, _PuddleRippleDensity);
        rainNormal = lerp(dryRain, puddleRain, id.puddleMask);
    }
    else {
        rainNormal = GetRipplesNormal(i.uv3.zw, uvGrad, 1, _RippleStrength*rainMask*horizonAdjustment, _RippleSpeed, _RippleSize, _RippleDensity);
    }
    return rainNormal;
}

void ApplyRainNormal(v2f i, inout InputData id){
    #if RAIN_ENABLED
        #if defined(_PARALLAX_ON) // Doing this here to facilitate rain ripples being at the same offset as puddle surfaces
            float4 rainDX = ddx(float4(i.uv2.xy, i.uv3.zw));
            float4 rainDY = ddy(float4(i.uv2.xy, i.uv3.zw));
            float parallaxStrength = lerp(1, lerp(_PuddleHeightStrength, 1, _PuddleUseHeightMap), id.puddleMask);
            float2 mainTiling = abs(_MainTex_ST.xy) > 0.0001 ? _MainTex_ST.xy : 0.0001;
            i.uv2.xy += parallaxOffset * (_RainScale / mainTiling) * parallaxStrength;
            i.uv2.zw += parallaxOffset * (_RainMask_ST.xy / mainTiling) * parallaxStrength;
            i.uv3.zw += parallaxOffset * (_RippleScale / mainTiling) * parallaxStrength;
            rainDX = GetParallaxDerivative(ddx(float4(i.uv2.xy, i.uv3.zw)), rainDX);
            rainDY = GetParallaxDerivative(ddy(float4(i.uv2.xy, i.uv3.zw)), rainDY);
        #else
            float4 rainDX = ddx(float4(i.uv2.xy, i.uv3.zw));
            float4 rainDY = ddy(float4(i.uv2.xy, i.uv3.zw));
        #endif
        float rainMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_RainMask, sampler_DefaultSampler, i.uv2.zw)[_RainMaskChannel];
        #if defined(_RAIN_RIPPLES_ON) || defined(_RAIN_AUTO_ON)
            float4 rippleUVGrad = float4(rainDX.zw, rainDY.zw);
            float horizonAdjustment = 1;
            [branch]
            if (_RippleHorizonAdjustment > 0)
                horizonAdjustment = lerp(1, GetHorizonAdjustment(i.worldPos, id.vNormal), _RippleHorizonAdjustment);
            horizonAdj = horizonAdjustment;
        #endif
        #if defined(_RAIN_DROPLETS_ON) || defined(_RAIN_AUTO_ON)
            float4 rainUVGrad = float4(rainDX.xy, rainDY.xy);
        #endif
        #if defined(_RAIN_DROPLETS_ON)
            float3 rainNormal = GetFlipbookNormals(i.uv2.xy, rainUVGrad, id.rainFlipbook, rainMask);
            ApplyExtraDroplets(i.uv2.xy, rainUVGrad, rainNormal, id.rainFlipbook, rainMask);
        #elif defined(_RAIN_RIPPLES_ON)
            float3 rainNormal = GetRippleNormal(i, id, rainMask, horizonAdjustment, rippleUVGrad);
        #elif defined(_RAIN_AUTO_ON)
            float threshAngle = max(_RainThresholdSize, 0.001) * 0.5;
            float3 rainNormal0 = float3(0,0,1);
            float3 rainNormal1 = float3(0,0,1);
            [branch]
            if (id.facingAngle > 1 - _RainThreshold - threshAngle - 0.001)
                rainNormal0 = GetRippleNormal(i, id, rainMask, horizonAdjustment, rippleUVGrad);
            rainThreshold = smoothstep(_RainThreshold - threshAngle, _RainThreshold + threshAngle, 1-id.facingAngle);
            rainNormal0 = rainThreshold < 1 ? rainNormal0 : float3(0,0,1);
            rainMask = MOCHIE_SAMPLE_TEX2D_SAMPLER_BIAS(_RainMask, sampler_DefaultSampler, i.uv2.zw, rainThreshold > 0 ? 0 : 1)[_RainMaskChannel];
            rainStrength = _RainStrength * rainMask;
            [branch]
            if (rainThreshold > 0){
                rainNormal1 = GetFlipbookNormals(i.uv2.xy, rainUVGrad, id.rainFlipbook, rainMask);
                ApplyExtraDroplets(i.uv2.xy, rainUVGrad, rainNormal1, id.rainFlipbook, rainMask);
            }
            float3 rainNormal = lerp(rainNormal0, rainNormal1, rainThreshold);
        #endif
        #if NORMALMAP_ENABLED || defined(_DETAIL_NORMAL_ON)
            id.tsNormal = BlendNormals(id.tsNormal, rainNormal);
        #else
            id.tsNormal = rainNormal;
        #endif
    #endif
}

void CalculatePuddleMask(v2f i, inout InputData id){
    [branch]
    if (_PuddleToggle == 1 && id.facingAngle > 0 && id.isFrontFace){
        float puddleThreshold = smoothstep(0.98 - 0.02, 0.98 + 0.02, id.facingAngle);
        #if defined(_PARALLAX_ON)
            [branch]
            if (_PuddleUseHeightMap == 1){
                #if defined(_WORKFLOW_PACKED_ON)
                    id.puddleMask = (1-MOCHIE_SAMPLE_TEX2D_SAMPLER(_PackedMap, sampler_DefaultSampler, i.uv5.xy)[_HeightChannel]) * _PuddleStrength * puddleThreshold;
                #else
                    id.puddleMask = (1-MOCHIE_SAMPLE_TEX2D_SAMPLER(_HeightMap, sampler_DefaultSampler, i.uv5.xy).g) * _PuddleStrength * puddleThreshold;
                #endif
            }
            else {
                id.puddleMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_PuddleTexture, sampler_DefaultSampler, i.uv5.xy).g * _PuddleStrength * puddleThreshold;
            }
        #else
            id.puddleMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_PuddleTexture, sampler_DefaultSampler, i.uv5.xy).g * _PuddleStrength * puddleThreshold;
        #endif
        id.puddleMask = linearstep(_PuddleThresholdMin, _PuddleThresholdMax, id.puddleMask);
    }
}

void ApplyPuddles(v2f i, inout InputData id){
    if (_PuddleToggle == 1){
        id.roughness = saturate(id.roughness - id.puddleMask);
        #if !defined(_WORKFLOW_SPECULAR_ON)
            id.metallic = lerp(id.metallic, _PuddleMetallic, id.puddleMask);
        #endif
        id.occlusion = lerp(id.occlusion, 1, id.puddleMask * (1-_PuddleOcclusionStrength));
        float tintStrength = id.puddleMask * _PuddleTint.a;
        #if defined(_PARALLAX_ON)
            if (_PuddleHeightBasedTint == 1)
                tintStrength *= 1-finalSurfaceHeight;
        #endif
        id.baseColor.rgb = lerp(id.baseColor.rgb, _PuddleTint, tintStrength);
        #if defined(_WORKFLOW_SPECULAR_ON)
            float3 puddleSpecular = lerp(unity_ColorSpaceDielectricSpec.rgb, id.baseColor.rgb, _PuddleMetallic);
            id.specular.rgb = lerp(id.specular.rgb, puddleSpecular, id.puddleMask);
        #endif
    }
}

#endif