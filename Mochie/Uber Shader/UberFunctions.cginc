#ifndef UBER_FUNCTIONS_INCLUDED
#define UBER_FUNCTIONS_INCLUDED

//----------------------------
// Color Filtering
//----------------------------

void ApplyGeneralFilters(inout float3 albedo, bool lightOnly){
    albedo = GetSaturation(albedo, _Saturation);
    [branch]
    if (_HDR > 0)
        albedo = lerp(albedo, GetHDR(albedo), _HDR);
    albedo = Tonemap(albedo, _Tonemapping);
    albedo = lightOnly ? albedo * _Contrast : GetContrast(albedo, _Contrast);
    albedo *= _Brightness;
}

void ApplyHSVFilter(inout float3 albedo){
    _Hue += lerp(0, frac(GetTime().y*_AutoShiftSpeed), _AutoShift);
    [branch]
    if (frac(_Hue) != 0 || _MonoTint == 1){
        if (_HueMode == 0)
            albedo = HueShift(albedo, _Hue, _MonoTint);
        else
            albedo = HueShiftOklab(albedo, _Hue, _MonoTint);
    }
}

void ApplyTeamColors(masks m, inout float3 albedo){;

    // Alloy team colors implementation
    [branch]
    if (_TeamFiltering == 1){
        float3 baseCol = albedo;
        float weight = dot(m.teamMask, float4(1.0h, 1.0h, 1.0h, 1.0h));
        m.teamMask /= max(1.0h, weight);
        float3 teamColor = _TeamColor0 * m.teamMask.r 
                        + _TeamColor1 * m.teamMask.g 
                        + _TeamColor2 * m.teamMask.b 
                        + _TeamColor3 * m.teamMask.a 
                        + saturate(1.0h - weight).rrr;
        albedo *= teamColor;
        albedo = baseCol + 2 * (albedo-baseCol);
    }
}

void ApplyFiltering(g2f i, masks m, inout float3 albedo, bool lightOnly = false){
    float3 albedoOut = albedo;
    ApplyTeamColors(m, albedoOut);
    ApplyHSVFilter(albedoOut);
    albedoOut *= _RGB;
    ApplyGeneralFilters(albedoOut, lightOnly);
    albedo = lerp(albedo, albedoOut, m.filterMask);
}

//------------------------------------
// Albedo
//------------------------------------

void ApplyCutout(g2f i, inout float4 albedo){
    if (_BlendMode == 1){
        float alphaWidth = max(fwidth(albedo.a), 0.0001);
        if (_SoftenEdgeToggle == 1)
            albedo.a = SoftenEdge(albedo.a, i.pos.xy, _SoftenEdge, _SoftenEdgeBias);
        albedo.a = (albedo.a - _Cutoff) / alphaWidth + 0.5;
    }
    else if (_BlendMode == 2){
        DitherClip(albedo.a, i.pos.xy);
        albedo.a = 1;
    }
}

float2 ScaleUV(float2 uv, float2 pos,  float2 scale, float rot){
    uv -= pos + 0.5;
    uv = Rotate2D(uv, rot) + 0.5;
    uv = (uv - 0.5) / (abs(scale) > 0.0001 ? scale : 0.0001) + 0.5;
    return uv;
}

bool FrameClip(float2 uv, float2 rowsColumns, float2 fco){
    float2 size = float2(1/rowsColumns.x, 1/rowsColumns.y)-fco;
    bool xClip = uv.x < size.x || uv.x > 1-size.x;
    bool yClip = uv.y < size.y || uv.y > 1-size.y;
    return !(xClip || yClip);
}

float2 GetSpritesheetFrame(Texture2DArray flipbook, float2 rowsColumns, float scrubPos, float fps, int manualScrub, int mode){
    float2 frame = 0;
    rowsColumns = max(rowsColumns, 1);
    [branch]
    if (mode == 0){
        float width, height, elements;
        flipbook.GetDimensions(width, height, elements);
        uint arrayIndex = frac(GetTime().y*fps*(1/elements))*elements;
        uint index = lerp(arrayIndex, scrubPos, manualScrub);
        frame.x = index;
    }
    else {
        float2 size = float2(1/rowsColumns.x, 1/rowsColumns.y);
        uint totalFrames = rowsColumns.x * rowsColumns.y;
        uint index = lerp(GetTime().y*fps, scrubPos, manualScrub);
        uint indexX = index % rowsColumns.x;
        uint indexY = floor((index % totalFrames) / rowsColumns.x);
        frame = float2(size.x*indexX,-size.y*indexY);
    }
    return frame;
}

float4 GetSpritesheetFrames(){
    float4 frames = 0;
    [branch]
    if (_EnableSpritesheet == 1)
        frames.xy = GetSpritesheetFrame(_Flipbook0, _RowsColumns, _ScrubPos, _FPS, _ManualScrub, _SpritesheetMode0);
    [branch]
    if (_EnableSpritesheet1 == 1)
        frames.zw = GetSpritesheetFrame(_Flipbook1, _RowsColumns1, _ScrubPos1, _FPS1, _ManualScrub1, _SpritesheetMode1);
    return frames;
}

float4 GetSpritesheetColor(g2f i, 
        Texture2D tex, Texture2DArray flipbook, SamplerState ss, float4 spriteColor,
        float2 pos, float2 scale, float2 rowsColumns, float2 fco, float2 scroll,
        float rot, float2 frame, float brightness, int mode, int clipEdge
    ) {

    rowsColumns = max(rowsColumns, 1);
    float2 scrolledUV = frac(i.rawUV.xy + (GetTime().y * scroll));
    float2 scaledUV = ScaleUV(scrolledUV, pos, scale, rot);
    // Not from scaledUV, which jumps where the scroll wraps
    float2 safeScale = abs(scale) > 0.0001 ? scale : 0.0001;
    float2 dx = Rotate2D(ddx(i.rawUV.xy), rot) / safeScale;
    float2 dy = Rotate2D(ddy(i.rawUV.xy), rot) / safeScale;
    float4 col = 0;

    UNITY_BRANCH
    if (mode == 1){
        float2 size = float2(1/rowsColumns.x, 1/rowsColumns.y);
        float2 uv = scaledUV*size;
        uv.y = uv.y + size.y*(rowsColumns.y - 1);
        col = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, sampler_MainTex, uv + frame, dx*size, dy*size) * spriteColor * brightness * FrameClip(scaledUV, rowsColumns, fco);
    }
    else
        col = MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_GRAD(flipbook, ss, float3(scaledUV, frame.x), dx, dy) * spriteColor * brightness * lerp(1, FrameClip(scrolledUV, 1, 0.99), clipEdge);

    return col;
}

void ApplySpritesheetBlending(g2f i, inout float4 col, float4 gifCol, int blendMode, bool lightOnly){
    if (!lightOnly)
        col.rgb = BlendColors(col.rgb, gifCol.rgb, blendMode, gifCol.a);
    else if (blendMode == 5)
        col.rgb *= 1 - gifCol.rgb * gifCol.a;
    else if (blendMode == 6)
        col.rgb *= 1 - gifCol.a;
    else if (blendMode >= 2)
        col.rgb = BlendColors(col.rgb, gifCol.rgb, blendMode, gifCol.a);
    if (_UseSpritesheetAlpha == 1){
        spritesheetAlpha += (1 - saturate(spritesheetAlpha)) * gifCol.a;
        col.a = spritesheetAlpha;
    }
}

bool UsesUnlitSpritesheetAlpha(){
    #if defined(_FLIPBOOK_ON)
        return _UseSpritesheetAlpha == 1 && ((_EnableSpritesheet == 1 && _UnlitSpritesheet == 1) || (_EnableSpritesheet1 == 1 && _UnlitSpritesheet1 == 1));
    #else
        return false;
    #endif
}

void ApplySpritesheet0(g2f i, inout float4 col, bool lightOnly = false){
    float4 spriteCol = GetSpritesheetColor(i,
        _Spritesheet, _Flipbook0, sampler_Flipbook0,
        _SpritesheetCol, _SpritesheetPos, _SpritesheetScale,
        _RowsColumns, _FrameClipOfs, _Flipbook0Scroll, _SpritesheetRot, SPRITESHEET_FRAMES(i).xy,
        _SpritesheetBrightness, _SpritesheetMode0, _Flipbook0ClipEdge
    );
    ApplySpritesheetBlending(i, col, spriteCol, _SpritesheetBlending, lightOnly);
}

void ApplySpritesheet1(g2f i, inout float4 col, bool lightOnly = false){
    float4 spriteCol = GetSpritesheetColor(i,
        _Spritesheet1, _Flipbook1, sampler_Flipbook0,
        _SpritesheetCol1, _SpritesheetPos1, _SpritesheetScale1,
        _RowsColumns1, _FrameClipOfs1, _Flipbook1Scroll, _SpritesheetRot1, SPRITESHEET_FRAMES(i).zw,
        _SpritesheetBrightness1, _SpritesheetMode1, _Flipbook1ClipEdge
    );
    ApplySpritesheetBlending(i, col, spriteCol, _SpritesheetBlending1, lightOnly);
}

void ApplyBCDissolve(g2f i, audioLinkData al, inout float4 albedo, out float3 bcRimColor){
    bcRimColor = 0;
    #if defined(_BASECOLOR_DISSOLVE_ON)
        float2 texUV = TRANSFORM_TEX(i.rawUV, _MainTex2);
        float2 noiseUV = TRANSFORM_TEX(i.rawUV, _BCNoiseTex);
        float4 albedo2 = MOCHIE_SAMPLE_TEX2D_SAMPLER(_MainTex2, sampler_MainTex, texUV) * _BCColor;
        float noise = MOCHIE_SAMPLE_TEX2D_SAMPLER(_BCNoiseTex, sampler_MainTex, noiseUV);
        #if defined(_AUDIOLINK_ON)
            float bcDissolveValueAL = GetAudioLinkBand(al, _AudioLinkBCDissolveBand, _AudioLinkRemapBCDissolveMin, _AudioLinkRemapBCDissolveMax);
            _BCDissolveStr *= lerp(1, bcDissolveValueAL, _AudioLinkBCDissolveMultiplier*_AudioLinkStrength);
        #endif
        float dissolveStr = noise - _BCDissolveStr;
        float rimInner = step(dissolveStr, _BCRimWidth*0.035);
        float rimOuter = step(dissolveStr+_BCRimWidth*0.035, _BCRimWidth*0.035);
        float3 rim = (rimInner - rimOuter) * _BCRimCol;
        albedo = lerp(albedo2, albedo, saturate(ceil(dissolveStr)));
        bcRimColor = rim * _BCRimCol.a;
    #endif
}

float3 GetDetailAlbedo(g2f i, float3 albedo){
    float4 detailAlbedo = MOCHIE_SAMPLE_TEX2D_SAMPLER(_DetailAlbedoMap, sampler_MainTex, i.uv2.xy);
    return BlendColorsAlpha(albedo, detailAlbedo.rgb, _DetailAlbedoBlending, detailAlbedo.a);
}

float4 GetAlbedo(g2f i, masks m, audioLinkData al){
    float4 mainTex = UNITY_SAMPLE_TEX2D(_MainTex, i.uv.xy);

    float4 albedo = 1;
    cubeMask = 1;

    #if !defined(_CUBEMAP_ON) && !defined(_CUBEMAP_COMBINED_ON)
        albedo = mainTex;
        [branch]
        if (_MirrorBehavior == 2 && IsInMirror())
            albedo = MOCHIE_SAMPLE_TEX2D_SAMPLER(_MirrorTex, sampler_MainTex, i.uv.xy);
        albedo *= _Color;

    #elif defined(_CUBEMAP_ON)
        _CubeRotate0 = lerp(_CubeRotate0, _CubeRotate0 *GetTime().y, _AutoRotate0);
        float3 vDir = Rotate3D(normalize(_WorldSpaceCameraPos.xyz - i.worldPos.xyz), _CubeRotate0);
        albedo = texCUBE(_MainTexCube0, vDir);
        albedo *= _CubeColor0;

    #elif defined(_CUBEMAP_COMBINED_ON)
        _CubeRotate0 = lerp(_CubeRotate0, _CubeRotate0 *GetTime().y, _AutoRotate0);
        float3 vDir = Rotate3D(normalize(_WorldSpaceCameraPos.xyz - i.worldPos.xyz), _CubeRotate0);
        float4 albedo0 = mainTex;
        [branch]
        if (_MirrorBehavior == 2 && IsInMirror())
            albedo0 = MOCHIE_SAMPLE_TEX2D_SAMPLER(_MirrorTex, sampler_MainTex, i.uv.xy);
        float4 albedo1 = texCUBE(_MainTexCube0, vDir);
        albedo0 *= _Color;
        albedo1 *= _CubeColor0;
        cubeMask = lerp(_CubeBlend, MOCHIE_SAMPLE_TEX2D_SAMPLER(_CubeBlendMask, sampler_MainTex, i.rawUV.xy).r, _IsCubeBlendMask); 
        albedo.rgb = BlendColors(albedo0, albedo1, _CubeBlendMode, cubeMask);
        albedo.a = albedo0.a;
    #endif

    ApplyBCDissolve(i, al, albedo, bcRimColor);

    #if defined(_SHADING_ON)
        [branch]
        if (_UsingDetailAlbedo == 1)
            albedo.rgb = lerp(albedo.rgb, GetDetailAlbedo(i, albedo.rgb), _DetailAlbedoStrength * m.detailMask);
    #endif

    #if NON_OPAQUE_RENDERING
        if (_UseAlphaMask == 1){
            float2 alphaMaskUV = TRANSFORM_TEX(i.rawUV, _AlphaMask);
            float4 alphaMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_AlphaMask, sampler_MainTex, alphaMaskUV) * _Color.a;
            albedo.a = ChannelCheck(alphaMask, _AlphaMaskChannel);
        }
    #endif

    #if defined(_FLIPBOOK_ON)
        if (_EnableSpritesheet == 1 && _UnlitSpritesheet == 0)
            ApplySpritesheet0(i, albedo);
        if (_EnableSpritesheet1 == 1 && _UnlitSpritesheet1 == 0)
            ApplySpritesheet1(i, albedo);
    #endif

    #if defined(_FILTERING_ON)
        [branch]
        if (_Invert == 1)
            albedo.rgb = lerp(albedo.rgb, smootherstep(1,0,albedo.rgb), _Invert);
        #if !defined(_POST_FILTERING_ON)
            ApplyFiltering(i, m, albedo.rgb);
        #endif
    #endif

    albedo *= lerp(1, i.color, _VertexColor);
    
    return albedo;
}

//----------------------------
// Emission/Rim
//----------------------------
float GetPulseSeconds(){
    #if defined(_TIME_VRCHAT_ON)
        if (_VRChatTimeEncoded1 != 0 || _VRChatTimeEncoded2 != 0)
            return ((_VRChatTimeEncoded1 >> 5) & 0x3F) * 60.0 + ((_VRChatTimeEncoded1 >> 11) & 0x3F) + (_VRChatTimeEncoded2 & 0x3FF) * 0.001;
    #endif
    return GetTime().y;
}

float GetPulse(masks m){
    float t = GetPulseSeconds() * _PulseSpeed;
    float pulse = 1;
    [flatten]
    switch (_PulseWaveform){
        case 0: pulse = 0.5*(cos(t * 6.2831853)+1); break;      // Sin
        case 1: pulse = frac(t) < 0.5 ? 1 : 0; break;           // Square
        case 2: pulse = abs(frac(t)*2-1); break;                // Triangle
        case 3: pulse = frac(t); break;                         // Saw
        case 4: pulse = 1-frac(t); break;                       // Reverse Saw
        default: break;
    }
    pulse = lerp(1, pulse, _PulseStr*m.emissPulseMask);
    return pulse;
}

float GetEmissionStrength(masks m, audioLinkData al){
    float strength = 1;
    #if defined(_PULSE_ON)
        strength *= GetPulse(m);
    #endif
    #if defined(_AUDIOLINK_ON)
        float emissValueAL = GetAudioLinkBand(al, _AudioLinkEmissionBand, _AudioLinkRemapEmissionMin, _AudioLinkRemapEmissionMax);
        strength *= lerp(1, emissValueAL, _AudioLinkEmissionMultiplier*_AudioLinkStrength);
    #endif
    return strength;
}

void BlendEmissionMap(inout float3 col, float4 emiss, int blendMode, float strength, bool lightOnly){
    [branch]
    if (blendMode == 0){
        if (!lightOnly)
            col += emiss.rgb * strength;
    }
    else {
        float3 k = 0;
        float3 c = emiss.rgb;
        [flatten]
        switch (blendMode){
            case 1: k = 1 - emiss.a; c *= emiss.a; break;                                       // Alpha
            case 2: k = emiss.rgb; c = 0; break;                                                // Mul
            case 3: k = emiss.rgb * mochie_ColorSpaceDouble; c = 0; break;                      // Mulx2
            case 4: k = 1 - abs(2 * emiss.rgb - 1); c = max(0, 2 * emiss.rgb - 1); break;       // Overlay
            case 5: k = 1 - emiss.rgb; break;                                                   // Screen
            default: break;                                                                     // Lerp
        }
        if (lightOnly)
            col *= lerp(1, max(0, k), strength);
        else
            col = col * lerp(1, k, strength) + c * strength;
    }
}

void SampleEmission(g2f i, bool lightOnly, out float4 emiss, out float4 emiss2){
    emiss = 0;
    emiss2 = 0;
    [branch]
    if (!lightOnly || _EmissBlending != 0){
        emiss = MOCHIE_SAMPLE_TEX2D(_EmissionMap, i.uv.zw);
        emiss.rgb *= _EmissionColor.rgb * _EmissIntensity;
    }
    bool usesEmission2 = _EmissBlending2 != 0;
    if (!lightOnly)
        usesEmission2 = usesEmission2 || (any(_EmissionColor2.rgb) && _EmissIntensity2 != 0);
    [branch]
    if (usesEmission2){
        emiss2 = MOCHIE_SAMPLE_TEX2D_SAMPLER(_EmissionMap2, sampler_MainTex, i.uv4);
        emiss2.rgb *= _EmissionColor2.rgb * _EmissIntensity2;
    }
}

void ApplyEmission(float4 emiss, float4 emiss2, inout float3 col, float strength, bool lightOnly){
    BlendEmissionMap(col, emiss, _EmissBlending, strength, lightOnly);
    BlendEmissionMap(col, emiss2, _EmissBlending2, strength, lightOnly);
}

#if defined(_SHADING_ON)
float GetRim(lighting l, float width){
    float rim = GetFresnel(l.NdotV, width, _RimEdge);
    #if defined(_AUDIOLINK_ON)
        float pulseValueAL = 1-GetAudioLinkBandHistory(_AudioLinkRimBand, 1-l.VRNdotV, _AudioLinkRemapRimPulseMin, _AudioLinkRemapRimPulseMax);
        float pulseRim = pow(max(1-pulseValueAL, 0.0001), (1-_AudioLinkRimPulseWidth) * 10);
        float pulseSharp = min(_AudioLinkRimPulseSharp, 0.499);
        pulseRim = smoothstep(pulseSharp, 1-pulseSharp, pulseRim);
        rim += (pulseRim * _AudioLinkRimPulse * _AudioLinkStrength);
    #endif
    return rim;
}

void ApplyRimLighting(g2f i, lighting l, masks m, audioLinkData al, inout float3 diffuse){
    #if defined(_AUDIOLINK_ON)
        float rimValueAL = GetAudioLinkBand(al, _AudioLinkRimBand, _AudioLinkRemapRimMin, _AudioLinkRemapRimMax);
        _RimWidth *= lerp(1, rimValueAL, _AudioLinkRimWidth*_AudioLinkStrength);
    #endif
    float rim = GetRim(l, _RimWidth);
    rim *= m.rimMask;
    float3 rimCol = MOCHIE_SAMPLE_TEX2D_SAMPLER(_RimTex, sampler_MainTex, i.uv2.zw).rgb * _RimCol.rgb;
    float interpolator = rim*_RimStr*lerp(l.worldBrightness, 1, _UnlitRim);
    #if defined(_AUDIOLINK_ON)
        interpolator *= lerp(1, rimValueAL, _AudioLinkRimMultiplier*_AudioLinkStrength);
    #endif
    diffuse = BlendColors(diffuse, rimCol, _RimBlending, interpolator);
}
#endif

//----------------------------
// Workflows
//----------------------------


float3 GetMetallicWorkflow(g2f i, lighting l, masks m, float3 albedo){
    metallic = _Metallic;
    [branch]
    if (_UseMetallicMap == 1)
        metallic = MOCHIE_SAMPLE_TEX2D_SAMPLER(_MetallicGlossMap, sampler_MainTex, i.uv.xy);
    [branch]
    if (_UsingDetailMetallic == 1)
        metallic = lerp(metallic, GetDetailMetallic(i, metallic), _DetailMetallicStrength * m.detailMask);
    metallic = lerp(metallic, Remap(metallic, 0, 1, _MetallicRemapMin, _MetallicRemapMax), _MetallicFiltering);
    ApplyPBRFiltering(metallic, _MetallicContrast, _MetallicIntensity, _MetallicLightness, _MetallicFiltering, prevMetal);
    metallic = saturate(metallic);
    
    roughness = _Glossiness;
    [branch]
    if (_UseSpecMap == 1)
        roughness = MOCHIE_SAMPLE_TEX2D_SAMPLER(_SpecGlossMap, sampler_MainTex, i.uv.xy);
    [branch]
    if (_UsingDetailRough == 1)
        roughness = lerp(roughness, GetDetailRough(i, roughness), _DetailRoughStrength * m.detailMask);
    roughness = lerp(roughness, Remap(roughness, 0, 1, _RoughRemapMin, _RoughRemapMax), _RoughnessFiltering);
    ApplyPBRFiltering(roughness, _RoughContrast, _RoughIntensity, _RoughLightness, _RoughnessFiltering, prevRough);

    smoothness = 1-roughness;
    specularTint = lerp(unity_ColorSpaceDielectricSpec.rgb, albedo, metallic);
    omr = unity_ColorSpaceDielectricSpec.a - metallic * unity_ColorSpaceDielectricSpec.a;
    #if defined(_REFLECTIONS_ON)
        float reflStr = saturate(_ReflectionStr*m.reflectionMask);
        return lerp(albedo, albedo*omr, reflStr);
    #else
        return albedo;
    #endif
}

float3 GetSpecWorkflow(g2f i, lighting l, masks m, float3 albedo){
    if (_UseSpecMap == 1){
        float4 specMap = MOCHIE_SAMPLE_TEX2D_SAMPLER(_SpecGlossMap, sampler_MainTex, i.uv.xy);
        specularTint = specMap.rgb;
        if (_PBRWorkflow == 1){
            if (_UseSmoothMap == 1){
                smoothness = MOCHIE_SAMPLE_TEX2D_SAMPLER(_SmoothnessMap, sampler_MainTex, i.uv.xy).r * _GlossMapScale;
                smoothness = lerp(smoothness, Remap(smoothness, 0, 1, _SmoothRemapMin, _SmoothRemapMax), _SmoothnessFiltering);
                ApplyPBRFiltering(smoothness, _SmoothContrast, _SmoothIntensity, _SmoothLightness, _SmoothnessFiltering, prevSmooth);
            }
            else smoothness = _GlossMapScale;
        }
        else {
            smoothness = specMap.a * _GlossMapScale;
            smoothness = lerp(smoothness, Remap(smoothness, 0, 1, _SmoothRemapMin, _SmoothRemapMax), _SmoothnessFiltering);
            ApplyPBRFiltering(smoothness, _SmoothContrast, _SmoothIntensity, _SmoothLightness, _SmoothnessFiltering, prevSmooth);
        }
    }
    else {
        specularTint = _SpecCol.rgb;
        smoothness = _GlossMapScale;
    }
    omr = 1-max(max(specularTint.r, specularTint.g), specularTint.b);
    albedo = albedo * (float3(1,1,1) - specularTint);
    return albedo;
}


float3 GetPackedWorkflow(g2f i, lighting l, masks m, float3 albedo){
    [branch]
    if (_UsingDetailMetallic == 1)
        metallic = lerp(metallic, GetDetailMetallic(i, metallic), _DetailMetallicStrength * m.detailMask);
    metallic = lerp(metallic, Remap(metallic, 0, 1, _MetallicRemapMin, _MetallicRemapMax), _MetallicFiltering);
    ApplyPBRFiltering(metallic, _MetallicContrast, _MetallicIntensity, _MetallicLightness, _MetallicFiltering, prevMetal);
    metallic = saturate(metallic);

    [branch]
    if (_UsingDetailRough == 1)
        roughness = lerp(roughness, GetDetailRough(i, roughness), _DetailRoughStrength * m.detailMask);
    roughness = lerp(roughness, Remap(roughness, 0, 1, _RoughRemapMin, _RoughRemapMax), _RoughnessFiltering);
    ApplyPBRFiltering(roughness, _RoughContrast, _RoughIntensity, _RoughLightness, _RoughnessFiltering, prevRough);

    smoothness = 1-roughness;
    specularTint = lerp(unity_ColorSpaceDielectricSpec.rgb, albedo, metallic);
    omr = unity_ColorSpaceDielectricSpec.a - metallic * unity_ColorSpaceDielectricSpec.a;
    
    #if defined(_REFLECTIONS_ON)
        float reflStr = saturate(_ReflectionStr*m.reflectionMask);
        return lerp(albedo, albedo*omr, reflStr);
    #else
        return albedo;
    #endif
    
}

void InitializeModularChannels(){
    metallic = ChannelCheck(packedTex, _MetallicChannel);
    roughness = ChannelCheck(packedTex, _RoughnessChannel);
}

float3 GetWorkflow(g2f i, lighting l, masks m, float3 albedo){
    float3 diffuse = albedo;
    #if DEFAULT_WORKFLOW
        diffuse = GetMetallicWorkflow(i, l, m, albedo);
    #elif defined(_SPECULAR_WORKFLOW_ON)
        diffuse = GetSpecWorkflow(i, l, m, albedo);
    #elif defined(_PACKED_WORKFLOW_ON)
        InitializeModularChannels();
        diffuse = GetPackedWorkflow(i, l, m, albedo);
    #endif
    return diffuse;
}

// PBR filtering previews
void ApplyRoughPreview(inout float3 diffuse){
    diffuse = lerp(diffuse, prevRough, _RoughnessFiltering * _PreviewRough);
}

void ApplySmoothPreview(inout float3 diffuse){
    diffuse = lerp(diffuse, prevSmooth, _SmoothnessFiltering * _PreviewSmooth);
}

void ApplyAOPreview(inout float3 diffuse){
    diffuse = lerp(diffuse, prevAO, _AOFiltering * _PreviewAO);
}

void ApplyHeightPreview(inout float3 diffuse){
    #if defined(_PARALLAXMAP_ON)
        diffuse = lerp(diffuse, prevHeight, _HeightFiltering * _PreviewHeight);
    #endif
}

void ApplyMetallicPreview(inout float3 diffuse){
    diffuse = lerp(diffuse, prevMetal, _MetallicFiltering * _PreviewMetallic);
}

//----------------------------
// UV Distortion
//----------------------------
float2 GetTorusOffset(float2 uv) {
    // translated to hlsl and modified from https://www.shadertoy.com/view/Md3Bz7
    // http://web.cs.ucdavis.edu/~amenta/s12/findnorm.pdf
    float phi = UNITY_TWO_PI*uv.x;
    float theta = UNITY_TWO_PI*uv.y;
    float3 c = cos(float3(phi, phi + UNITY_HALF_PI, theta));
    float2 result = float2(c.x*c.z,-c.y*c.z);
    return result * 0.5 + 0.5;  
}

float2 GetSimplexOffset(g2f i){
    float xOfs = GetSimplex3D(i.rawUV.xy, _NoiseScale, GetTime().y*_NoiseSpeed, _NoiseOctaves) * _DistortUVStr;
    float yOfs = GetSimplex3D(i.rawUV.xy, _NoiseScale, (GetTime().y+43.423984)*_NoiseSpeed, _NoiseOctaves) * _DistortUVStr;
    return float2(xOfs, yOfs);
}

float3 GetUVOffset(g2f i){

    _DistortUVStr *= MOCHIE_SAMPLE_TEX2D_SAMPLER(_DistortUVMask, sampler_MainTex, i.uv.xy);
    float3 ofs = 0;

    #if defined(_UV_DISTORTION_NORMALMAP_ON)
        ofs = UnpackScaleNormal(MOCHIE_SAMPLE_TEX2D_SAMPLER(_DistortUVMap, sampler_MainTex, i.uv3.xy), _DistortUVStr);
    #else
        ofs.xy = GetSimplexOffset(i);
    #endif

    ofs *= 0.1;
    uvOffsetOut = ofs;
    
    return ofs;
}

void ApplyUVDistortion(inout g2f i, audioLinkData al, inout float3 uvOffset){
    uvOffset = GetUVOffset(i);
    #if defined(_AUDIOLINK_ON)
        float alValue = GetAudioLinkBand(al, _AudioLinkUVDistortionBand, _AudioLinkRemapUVDistortionMin, _AudioLinkRemapUVDistortionMax);
        uvOffset *= lerp(1, alValue, _AudioLinkUVDistortionMultiplier * _AudioLinkStrength);
    #endif
    i.uv.xy += uvOffset.xy * _DistortMainUV;
    i.uv.zw += uvOffset.xy * _DistortEmissUV;
    i.uv4 += uvOffset.xy * _DistortEmissUV2;
    i.uv2.xy += uvOffset.xy * _DistortDetailUV;
    i.uv2.zw += uvOffset.xy * _DistortRimUV;
}

//----------------------------
// Parallax Mapping
//----------------------------
#if defined(_PARALLAXMAP_ON)
#if defined(SHADER_API_D3D11)
    #define PARALLAX_UV_CENTER_SHIFT(uv) (EvaluateAttributeSnapped(uv, int2(0,0)) - uv)
#else
    #define PARALLAX_UV_CENTER_SHIFT(uv) float2(0,0)
#endif

float2 GetParallaxUV(float2 uv, float2 screenOffset){
    return uv + screenOffset.x * ddx(uv) + screenOffset.y * ddy(uv);
}

float ApplyParallax(inout g2f i, float3 viewDir, float2 uvCenterShift){
    float rayDistance = 0;
    if (_RenderMode == 1){
        float2 dx = ddx(i.uv.xy + uvCenterShift);
        float2 dy = ddy(i.uv.xy + uvCenterShift);
        float2 rayPixels;
        float rayLength;
        float2 ray = GetParallaxRay(ddx(i.worldPos.xyz), ddy(i.worldPos.xyz), normalize(i.normal), viewDir, dx, dy, rayPixels, rayLength);
        float strength = _Parallax * GetParallaxFalloff(_ParallaxFalloff, i.worldPos.xyz, _ParallaxMinRange, _ParallaxMaxRange);
        float surfaceHeight;
        #if defined(_PACKED_WORKFLOW_ON)
            float2 parallaxOffset = GetParallaxOcclusionOffset(_PackedMap, sampler_MainTex, _HeightChannel, i.uv.xy, dx, dy, ray, rayPixels, _PackedMap_TexelSize.zw, strength, _ParallaxOffset, _ParallaxSteps, _ParallaxRefineSteps, surfaceHeight);
        #else
            float2 parallaxOffset = GetParallaxOcclusionOffset(_ParallaxMap, sampler_MainTex, 0, i.uv.xy, dx, dy, ray, rayPixels, _ParallaxMap_TexelSize.zw, strength, _ParallaxOffset, _ParallaxSteps, _ParallaxRefineSteps, surfaceHeight);
        #endif
        rayDistance = (1 - surfaceHeight) * strength * rayLength;
        float2 mainDx = ddx(i.uv.xy);
        float2 mainDy = ddy(i.uv.xy);
        float det = mainDx.x * mainDy.y - mainDx.y * mainDy.x;
        float2 screenOffset = det != 0 ? float2(parallaxOffset.x * mainDy.y - parallaxOffset.y * mainDy.x, mainDx.x * parallaxOffset.y - mainDx.y * parallaxOffset.x) / det : 0;
        i.uv.xy += parallaxOffset;
        i.uv.zw = GetParallaxUV(i.uv.zw, screenOffset);
        i.uv4 = GetParallaxUV(i.uv4, screenOffset);
        UBER_PRO_PARALLAX_UV(i, screenOffset)
        i.uv2.xy = GetParallaxUV(i.uv2.xy, screenOffset);
        i.uv3 = GetParallaxUV(i.uv3, screenOffset);
        #if defined(_PACKED_WORKFLOW_ON)
            packedTex = MOCHIE_SAMPLE_TEX2D_SAMPLER(_PackedMap, sampler_MainTex, i.uv.xy);
        #endif
    }
    return rayDistance;
}
#endif

//----------------------------
// Transparency Stuff
//----------------------------
float4 PremultiplyAlpha(float4 diffuse, float omr){
    float3 diff = diffuse.rgb * diffuse.a;
    float alpha = 1-omr + diffuse.a*omr;
    return float4(diff, alpha);
}

float GetOneMinusReflectivity(g2f i){
    float omr = 0;
    #if DEFAULT_WORKFLOW
        metallic = _Metallic;
        [branch]
        if (_UseMetallicMap == 1)
            metallic = MOCHIE_SAMPLE_TEX2D_SAMPLER(_MetallicGlossMap, sampler_MainTex, i.uv.xy);
        omr = unity_ColorSpaceDielectricSpec.a - metallic * unity_ColorSpaceDielectricSpec.a;
    #elif defined(_SPECULAR_WORKFLOW_ON)
        float3 specularTint = _SpecCol.rgb;
        [branch]
        if (_UseSpecMap == 1)
            specularTint = MOCHIE_SAMPLE_TEX2D_SAMPLER(_SpecGlossMap, sampler_MainTex, i.uv.xy).rgb;
        omr = 1-max(max(specularTint.r, specularTint.g), specularTint.b);
    #elif defined(_PACKED_WORKFLOW_ON)
        float4 packedTex = MOCHIE_SAMPLE_TEX2D_SAMPLER(_PackedMap, sampler_MainTex, i.uv.xy);
        metallic = ChannelCheck(packedTex, _MetallicChannel);
        omr = unity_ColorSpaceDielectricSpec.a - metallic * unity_ColorSpaceDielectricSpec.a;
    #endif
    return omr;
}

float ShadowPremultiplyAlpha(g2f i, float alpha){
    float omr = GetOneMinusReflectivity(i);
    alpha = 1-omr + alpha*omr;
    return alpha;
}

float GetNearClipDistance(float3 worldPos, float mask){
    float clipDist = 1;
    [branch]
    if (_NearClipToggle == 1 && !IsInMirror())
        clipDist = max(distance(worldPos, GetCameraPos()) - _NearClip, (1 - 2*mask) * _NearClip);
    return clipDist;
}

void TransferNearClip(inout v2g o, float2 uv){
    #if NEARCLIP_CLIP_DISTANCE
        float mask = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_NearClipMask, sampler_MainTex, uv, 0);
        UBER_PRO_NEARCLIP_MASK(o, mask)
        #if !defined(UBER_PRO_GEOMETRY)
            NEARCLIP_DISTANCE(o) = GetNearClipDistance(o.worldPos.xyz, mask);
        #endif
    #endif
}

void NearClip(g2f i){
    #if defined(_NEARCLIP_ON) && defined(SHADER_API_MOBILE)
        float mask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_NearClipMask, sampler_MainTex, i.rawUV);
        if (GetNearClipDistance(i.worldPos.xyz, mask) < 0)
            discard;
    #endif
}

float3 GetOutlineClipDistance(float3 worldPos, float thicknessMask, float3 vertexColor){
    float3 clipDist = 0;
    clipDist.x = thicknessMask - 0.0001;
    clipDist.y = _UseVertexColor == 1 ? max(abs(vertexColor.r), max(abs(vertexColor.g), abs(vertexColor.b))) - 0.000001 : 1;
    clipDist.z = distance(worldPos, GetCameraPos()) - _OutlineRange;
    return clipDist;
}

void TransferOutlineClip(inout v2g o){
    #if OUTLINE_CLIP_DISTANCE && !UBER_PRO_GEOMETRY_STAGE
        o.outlineClipDist.xyz = GetOutlineClipDistance(o.worldPos.xyz, o.thicknessMask, o.color.rgb);
    #endif
}

void OutlineClip(g2f i){
    #if OUTLINE_PASS && defined(SHADER_API_MOBILE)
        if (any(GetOutlineClipDistance(i.worldPos.xyz, i.thicknessMask, i.color.rgb) < 0))
            discard;
    #endif
}

bool IsMirrorHidden(){
    bool inMirror = IsInMirror();
    return (inMirror && _MirrorBehavior == 3) || (!inMirror && _MirrorBehavior == 1);
}

bool IsShadowCasterHidden(){
    bool hidden = false;
    #if SHADOW_PASS
        #if defined(_PBR_PREVIEW_ON) || defined(_REFRACTION_ON)
            hidden = true;
        #elif defined(_FLIPBOOK_ON)
            hidden = _UseSpritesheetAlpha == 1;
        #endif
    #endif
    return hidden;
}

//----------------------------
// Mask Sampling
//----------------------------
masks GetMasks(g2f i){
    masks m = (masks)1;
    m.anisoMask = 0;

    // Separate
    #if defined(_SEPARATE_MASKING_ON)
        float2 reflUV, specUV, refractUV, erimUV, matcapUV, matcapBlendUV, anisoUV, subsurfUV, rimUV;
        float2 detailUV, shadowUV, diffuseUV, filterUV, teamUV, emissUV, emissPulseUV;
        reflUV = refractUV = specUV = erimUV = matcapUV = matcapBlendUV = anisoUV = subsurfUV = rimUV = i.uv.xy;
        detailUV = shadowUV = diffuseUV = filterUV = teamUV = emissUV = emissPulseUV = i.uv.xy;
        #if defined(_SHADING_ON)
            #if !OUTLINE_PASS
                #if defined(_MASK_TRANSFORMS_ON)
                    reflUV = TRANSFORM_TEX(i.rawUV, _ReflectionMask) + (GetTime().y*_ReflectionMaskScroll);
                    specUV = TRANSFORM_TEX(i.rawUV, _SpecularMask) + (GetTime().y*_SpecularMaskScroll);
                    erimUV = TRANSFORM_TEX(i.rawUV, _ERimMask) + (GetTime().y*_ERimMaskScroll);
                    matcapUV = TRANSFORM_TEX(i.rawUV, _MatcapMask) + (GetTime().y*_MatcapMaskScroll);
                    matcapBlendUV = TRANSFORM_TEX(i.rawUV, _MatcapBlendMask) + (GetTime().y*_MatcapBlendMaskScroll);
                    anisoUV = TRANSFORM_TEX(i.rawUV, _InterpMask) + (GetTime().y*_InterpMaskScroll);
                    subsurfUV = TRANSFORM_TEX(i.rawUV, _SubsurfaceMask) + (GetTime().y*_SubsurfaceMaskScroll);
                    rimUV = TRANSFORM_TEX(i.rawUV, _RimMask) + (GetTime().y*_RimMaskScroll);
                    refractUV = TRANSFORM_TEX(i.rawUV, _RefractionMask) + (GetTime().y*_RefractionMaskScroll);
                #endif
                #if defined(_REFLECTIONS_ON)
                    m.reflectionMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_ReflectionMask, sampler_MainTex, reflUV);
                #endif
                #if defined(_SPECULAR_ON)
                    m.specularMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_SpecularMask, sampler_MainTex, specUV);
                #endif
                #if defined(_ENVIRONMENT_RIM_ON)
                    m.eRimMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_ERimMask, sampler_MainTex, erimUV);
                #endif
                #if defined(_MATCAP_ON)
                    m.matcapPrimMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_MatcapMask, sampler_MainTex, matcapUV);
                    m.matcapSecMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_MatcapBlendMask, sampler_MainTex, matcapBlendUV);
                #endif
                #if defined(_SPECULAR_COMBINED_ON)
                    m.anisoMask = 1-MOCHIE_SAMPLE_TEX2D_SAMPLER(_InterpMask, sampler_MainTex, anisoUV);
                #endif
                #if REFRACTION_ENABLED
                    m.refractMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_RefractionMask, sampler_MainTex, refractUV);
                #endif
                #if defined(_SUBSURFACE_ON)
                    m.subsurfMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_SubsurfaceMask, sampler_MainTex, subsurfUV);
                #endif
                m.rimMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_RimMask, sampler_MainTex, rimUV);
            #endif
            #if defined(_MASK_TRANSFORMS_ON)
                detailUV = TRANSFORM_TEX(i.rawUV, _DetailMask) + (GetTime().y*_DetailMaskScroll);
                shadowUV = TRANSFORM_TEX(i.rawUV, _ShadowMask) + (GetTime().y*_ShadowMaskScroll);
                diffuseUV = TRANSFORM_TEX(i.rawUV, _DiffuseMask) + (GetTime().y*_DiffuseMaskScroll);
            #endif
            bool usesDetailMask = _UsingDetailAlbedo == 1 || _UsingDetailRough == 1 || _UsingDetailOcclusion == 1 || _UsingDetailMetallic == 1;
            #if defined(_DETAIL_NORMALMAP_ON)
                usesDetailMask = true;
            #endif
            [branch]
            if (usesDetailMask)
                m.detailMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_DetailMask, sampler_MainTex, detailUV);
            [branch]
            if (_ShadowToggle == 1 && (_ToonRampToggle == 1 || _RealtimeShadowToggle == 1))
                m.shadowMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_ShadowMask, sampler_MainTex, shadowUV);
            [branch]
            if (_SHStr > 0 || _DisneyDiffuse > 0)
                m.diffuseMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_DiffuseMask, sampler_MainTex, diffuseUV);
        #endif
        #if defined(_MASK_TRANSFORMS_ON)
            filterUV = TRANSFORM_TEX(i.rawUV, _FilterMask) + (GetTime().y*_FilterMaskScroll);
            teamUV = TRANSFORM_TEX(i.rawUV, _TeamColorMask) + (GetTime().y*_TeamColorMaskScroll);
            emissUV = TRANSFORM_TEX(i.rawUV, _EmissMask) + (GetTime().y*_EmissMaskScroll);
            emissPulseUV = TRANSFORM_TEX(i.rawUV, _PulseMask) + (GetTime().y*_EmissPulseMaskScroll);
        #endif
        #if defined(_FILTERING_ON)
            #if OUTLINE_PASS
                m.filterMask = lerp(MOCHIE_SAMPLE_TEX2D_SAMPLER(_FilterMask, sampler_MainTex, filterUV), 1, _IgnoreFilterMask);
            #else
                m.filterMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_FilterMask, sampler_MainTex, filterUV);
            #endif
            [branch]
            if (_TeamFiltering == 1)
                m.teamMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_TeamColorMask, sampler_MainTex, teamUV);
        #endif
        #if defined(_EMISSION_ON)
            bool usesEmissionMasks = true;
            #if ADDITIVE_PASS
                usesEmissionMasks = _EmissBlending != 0 || _EmissBlending2 != 0;
            #endif
            [branch]
            if (usesEmissionMasks){
                m.emissMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_EmissMask, sampler_MainTex, emissUV);
                m.emissPulseMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_PulseMask, sampler_MainTex, emissPulseUV);
            }
        #endif

    // Packed
    #elif defined(_PACKED_MASKING_ON)
        #if defined(_SHADING_ON)
            #if !OUTLINE_PASS
                float4 mask0 = MOCHIE_SAMPLE_TEX2D_SAMPLER(_PackedMask0, sampler_MainTex, i.uv.xy);
                m.reflectionMask = mask0.r;
                m.specularMask = mask0.g;
                m.matcapPrimMask = mask0.b;
                m.matcapSecMask = mask0.a;
                float4 mask2 = MOCHIE_SAMPLE_TEX2D_SAMPLER(_PackedMask2, sampler_MainTex, i.uv.xy);
                m.rimMask = mask2.r;
                m.eRimMask = mask2.g;
                m.refractMask = mask2.b;
                m.anisoMask = 1-mask2.a;
            #endif
            float4 mask1 = MOCHIE_SAMPLE_TEX2D_SAMPLER(_PackedMask1, sampler_MainTex, i.uv.xy);
            m.shadowMask = mask1.r;
            m.diffuseMask = mask1.g;
            m.subsurfMask = mask1.b;
            m.detailMask = mask1.a;
        #endif
        float4 mask3 = MOCHIE_SAMPLE_TEX2D_SAMPLER(_PackedMask3, sampler_MainTex, i.uv.xy);
        m.emissMask = mask3.r;
        m.emissPulseMask = mask3.g;
        #if OUTLINE_PASS
            m.filterMask = lerp(mask3.b, 1, _IgnoreFilterMask);
        #else
            m.filterMask = mask3.b;
        #endif
        #if defined(_FILTERING_ON)
            [branch]
            if (_TeamFiltering == 1)
                m.teamMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_TeamColorMask, sampler_MainTex, i.uv.xy);
        #endif
    #elif defined(_FILTERING_ON)
        [branch]
        if (_TeamFiltering == 1)
            m.teamMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_TeamColorMask, sampler_MainTex, i.uv.xy);
    #endif

    #if defined(_SHADING_ON)
        if (_Iridescence == 1){
            m.iridescenceMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_IridescenceMask, sampler_MainTex, i.rawUV);
        }
    #endif

    return m;
}

#endif // UBER_FUNCTIONS_INCLUDED