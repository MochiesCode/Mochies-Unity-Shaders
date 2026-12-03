#ifndef SCREENFX_PASS_INCLUDED
#define SCREENFX_PASS_INCLUDED

#if MAIN_PASS
v2f vert (appdata v){
    v2f o;
    UNITY_INITIALIZE_OUTPUT(v2f, o);
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

    o.pulseSpeed = SCREENFX_PRO_PULSE;
    o.cameraPos = GetCameraPos();
    o.objPos = GetObjPos();
    o.objDist = distance(o.cameraPos, o.objPos);

    float gf = GetGlobalFalloff(o.cameraPos, o.objPos, o.objDist);
    o.globalF = gf;
    o.colorF = GetFalloff(_ColorUseGlobal, gf, _ColorFalloffMode, _ColorMinRange, _ColorMaxRange, _ColorBoxSize.xyz, _ColorBoxOffset.xyz, _ColorBlendDistance, o.cameraPos, o.objPos, o.objDist);
    o.shakeF = GetFalloff(_ShakeUseGlobal, gf, _ShakeFalloffMode, _ShakeMinRange, _ShakeMaxRange, _ShakeBoxSize.xyz, _ShakeBoxOffset.xyz, _ShakeBlendDistance, o.cameraPos, o.objPos, o.objDist);
    o.distortionF = GetFalloff(_DistortionUseGlobal, gf, _DistortionFalloffMode, _DistortionMinRange, _DistortionMaxRange, _DistortionBoxSize.xyz, _DistortionBoxOffset.xyz, _DistortionBlendDistance, o.cameraPos, o.objPos, o.objDist);
    o.blurF = GetFalloff(_BlurUseGlobal, gf, _BlurFalloffMode, _BlurMinRange, _BlurMaxRange, _BlurBoxSize.xyz, _BlurBoxOffset.xyz, _BlurBlendDistance, o.cameraPos, o.objPos, o.objDist);
    o.noiseF = GetFalloff(_NoiseUseGlobal, gf, _NoiseFalloffMode, _NoiseMinRange, _NoiseMaxRange, _NoiseBoxSize.xyz, _NoiseBoxOffset.xyz, _NoiseBlendDistance, o.cameraPos, o.objPos, o.objDist);
    SCREENFX_PRO_VERT_FALLOFFS(o, gf)

    if (unity_OrthoParams.w == 1){
        v.vertex.y *= 10;
        v.vertex.x *= 20;
    }
    else {
        v.vertex.x *= 1.4;
    }

    float4 wPos = mul(unity_CameraToWorld, v.vertex);
    float4 oPos = mul(unity_WorldToObject, wPos);
    o.raycast = UnityObjectToViewPos(oPos).xyz * float3(-1,-1,1);

    o.worldPos = wPos;
    o.pos = UnityObjectToClipPos(oPos);
    o.uv = ComputeGrabScreenPos(o.pos);
    audioLinkData ald = (audioLinkData)0;
    #if defined(_AUDIOLINK_ON)
        InitializeAudioLink(ald, 0);
        TransferAudioLink(o, ald);
    #endif
    #if defined(_SHAKE_ON)
        ApplyNoiseShake(o, ald);
    #endif
    if (IsHiddenFromCamera() || IsMainPassFadedOut(o))
        o.pos = 0;
    return o;
}

float4 frag (v2f i) : SV_Target {

    #if defined(SHADER_API_MOBILE)
        discard;
    #endif

    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

    float2 uv = i.uv.xy / i.uv.w;
    i.uv.xy = uv;
    i.viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);

    audioLinkData ald = GetAudioLinkData(i);

    SCREENFX_PRO_FRAG_START(i, ald)

    #if defined(_SHAKE_ON)
        ApplyShake(i, ald);
    #endif

    #if defined(_DISTORTION_ON)
        ApplyMapDistortion(i, ald);
    #elif defined(_DISTORTION_WORLD_ON)
        ApplyWGDistortion(i, ald);
    #endif

    SCREENFX_PRO_OVERLAY_DISTORTION(i)

    #if BLUR_ENABLED
        #if defined(_DOF_ON)
            float dof = GetDoF(i);
            _BlurStr = lerp(_BlurStr, 0, dof);
            _RippleGridStr = lerp(_RippleGridStr, 0, dof);
            _PixelationStr = lerp(_PixelationStr, 0, dof);
        #endif
        ApplyRipplePixelate(i, ald);
        float4 col = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_MSFXGrab, i.uv.xy);
        ApplyDitherBlur(i, ald);
        float4 blurCol = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_MSFXGrab, i.uv.xy);
        ApplyBlur(i, col.rgb, blurCol.rgb, ald);
    #else
        float4 col = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_MSFXGrab, i.uv.xy);
    #endif

    SCREENFX_PRO_EFFECTS(i, col, ald)

    #if defined(_COLOR_ON)
        ApplyColor(i, col.rgb, ald);
    #endif

    #if defined(_NOISE_ON)
        ApplyNoise(i, col.rgb, ald);
    #endif

    #if defined(_COLOR_ON)
        ApplyClamp(i, col.rgb);
    #endif

    SCREENFX_PRO_OVERLAY(i, col, ald)

    ApplyTransparency(i, col);
    return col;
}
#elif defined(SCREENFX_PRO)
    #include "Assets/Mochie Pro/ScreenFX Shader/ScreenFXProPasses.cginc"
#endif
#endif
