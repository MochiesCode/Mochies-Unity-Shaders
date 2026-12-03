#ifndef PARTICLE_FRAG_INCLUDED
#pragma exclude_renderers gles
#define PARTICLE_FRAG_INCLUDED

float4 frag (v2f i, bool isFrontFace : SV_IsFrontFace) : SV_Target {

    #if EMPTY_ADD_PASS
        discard;
        return 0;
    #endif

    #if !defined(UNITY_PARTICLE_INSTANCING_ENABLED)
        UNITY_SETUP_INSTANCE_ID(i);
    #endif
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

    faceSign = isFrontFace ? 1 : -1;

    PARTICLES_PRO_FRAG_START(i)

    float alpha = 1;
    #if defined(_ALPHA_MASK_ON)
        alpha = GetAlpha(i);
    #endif

    #if SOFTENING_ENABLED && !(IS_OPAQUE)
        fade = 1;
        [branch]
        if (SOFTPARTICLES_ON){
            Softening(i, fade);
            i.color.a *= fade;
        }
    #endif

    audioLinkData al = (audioLinkData)0;
    #if defined(_AUDIOLINK_ON)
        InitializeAudioLink(al);
        if (_AudioLinkOpacityStrength > 0){
            float alOpacity = GetAudioLinkBand(al, _AudioLinkOpacityBand, _AudioLinkRemapOpacityMin, _AudioLinkRemapOpacityMax);
            _Opacity *= lerp(1, alOpacity, _AudioLinkOpacityStrength * _AudioLinkStrength);
        }
    #endif

    float4 baseColor = GetBaseColor(i, al, alpha);
    float omr = 1;
    #if defined(_LIGHTING_ON)
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        InputData id = (InputData)0;
        InitializeInputData(i, id, al, baseColor);
        LightingData ld = (LightingData)0;
        InitializeLightingData(i, id, ld, atten);
        baseColor.rgb *= ld.lightCol;
        #if PBR_ENABLED
            omr = ld.omr;
        #endif
    #elif defined(_LIGHTING_SIMPLE_ON)
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
        LightingData ld = (LightingData)0;
        ld.lightCol = GetSimpleLight(i, atten) * unity_ColorSpaceDielectricSpec.a;
        baseColor.rgb *= ld.lightCol;
    #endif

    float3 grabCol = 0;
    #if SCREEN_DISTORTION_ENABLED && !(IS_OPAQUE)
        #if defined(UNITY_PASS_FORWARDADD)
            baseColor.rgb *= 1 - _DistortionBlend;
        #else
            grabCol = ApplyDistortionBlend(i, baseColor);
        #endif
    #endif

    falloff = 1;
    pulse = 1;
    #if defined(_FALLOFF_ON)
        falloff = i.falloff;
    #endif
    #if defined(_PULSE_ON)
        pulse = i.pulse;
    #endif
    #if !(IS_OPAQUE)
        globalAlpha = falloff * pulse * _Opacity;
    #else
        globalAlpha = pulse;
    #endif

    float4 col = GetColor(i, omr, baseColor);

    float3 grabShare = 0;
    float grabBlend = 0;
    #if SCREEN_DISTORTION_ENABLED && !(IS_OPAQUE) && !defined(UNITY_PASS_FORWARDADD) && !defined(_ALPHA_MUL_ON) && !defined(_ALPHA_MULX2_ON)
        [branch]
        if (IsFogOn()){
            grabShare = GetColor(i, omr, float4(grabCol, baseColor.a)).rgb;
            grabBlend = _DistortionBlend;
        }
    #endif

    #if defined(_LIGHTING_ON) && PBR_ENABLED
        CalculateBRDF(i, id, ld);
        col.rgb += (ld.reflectionCol + ld.specHighlightCol + ld.lightVolumeSpecularity) * coverage;
    #endif

    #if defined(_EMISSION_ON) && SHADING_ENABLED
        ApplyEmission(i, ld, al, col.rgb);
    #endif

    PARTICLES_PRO_FRAG_EFFECTS(i, id, ld, col)

    #if defined(_FILTERING_ON)
        ApplyHSVFilter(col, al);
    #endif

    #if defined(UNITY_PASS_SHADOWCASTER)
        return 0;
    #else
        #if IS_OPAQUE
            col.a = 1;
        #else
            col.a = saturate(col.a);
        #endif
        ApplyFog(i, col, grabShare, grabBlend);
        return col;
    #endif
}

#endif
