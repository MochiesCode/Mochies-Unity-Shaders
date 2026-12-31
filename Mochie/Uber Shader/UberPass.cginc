#ifndef UBER_PASS_INCLUDED
#define UBER_PASS_INCLUDED

#if defined(_VERTEX_MANIP_ON)
void WaveVertex(inout appdata v, float mask){
    float t = frac(GetTime().y * round(_VertexWaveSpeed * 57.29578) / 3600.0) * 62.831853;
    float3 p = v.vertex.xyz * _VertexWaveScale;
    float3 a = p.yzx + p.zxy * 0.6 + t * float3(1.0, 1.3, 0.7) + float3(0.0, 2.1, 4.2);
    float3 b = p.zxy * 1.4 - p.yzx * 0.9 + t * float3(0.6, 0.9, 1.1) + float3(1.7, 5.0, 3.1);
    float3 amount = _VertexWave * mask * 0.5;
    float3 slope = amount * _VertexWaveScale;
    float3 s1 = slope * (cos(a) - cos(b) * 0.9);
    float3 s2 = slope * (cos(a) * 0.6 + cos(b) * 1.4);
    float3 jx = float3(1.0, s2.y, s1.z);
    float3 jy = float3(s1.x, 1.0, s2.z);
    float3 jz = float3(s2.x, s1.y, 1.0);
    v.vertex.xyz += amount * (sin(a) + sin(b));
    v.normal.xyz = normalize(cross(jy, jz) * v.normal.x + cross(jz, jx) * v.normal.y + cross(jx, jy) * v.normal.z);
    v.tangent.xyz = normalize(jx * v.tangent.x + jy * v.tangent.y + jz * v.tangent.z);
}

void BlendVertex(inout appdata v, float3 position, float3 normal, float3 tangent, float mask){
    v.vertex.xyz = lerp(v.vertex.xyz, position, mask);
    normal = lerp(v.normal.xyz, normal, mask);
    tangent = lerp(v.tangent.xyz, tangent, mask);
    if (dot(normal, normal) > 0.0001)
        v.normal.xyz = normalize(normal);
    if (dot(tangent, tangent) > 0.0001)
        v.tangent.xyz = normalize(tangent);
}

void RotateVertex(inout appdata v, float mask){
    BlendVertex(v, Rotate3D(v.vertex.xyz, _VertexRotation), Rotate3D(v.normal.xyz, _VertexRotation), Rotate3D(v.tangent.xyz, _VertexRotation), mask);
}

void LockVertexToWorld(inout appdata v, float mask){
    float3x3 m = (float3x3)unity_ObjectToWorld;
    float3x3 undo = float3x3(normalize(m._m00_m10_m20), normalize(m._m01_m11_m21), normalize(m._m02_m12_m22));
    BlendVertex(v, mul(undo, v.vertex.xyz), mul(undo, v.normal.xyz), mul(undo, v.tangent.xyz), mask);
}

float3 GetVertexSpin(){
    return frac(GetTime().y * round(_VertexRotationSpeed * 10.0) / 3600.0) * 360.0;
}

float GetClockAngle(){
    float seconds = ((_VRChatTimeEncoded1 >> 11) & 0x3F) + (_VRChatTimeEncoded2 & 0x3FF) * 0.001;
    float minutes = ((_VRChatTimeEncoded1 >> 22) & 0x3F) + seconds / 60.0;
    float hours = ((_VRChatTimeEncoded1 >> 17) & 0x1F) % 12 + minutes / 60.0;
    return _VertexClock == 1 ? hours * 30.0 : (_VertexClock == 2 ? minutes * 6.0 : floor(seconds) * 6.0);
}
#endif

#if !SHADOW_PASS
void TransferEmissionUVs(appdata v, inout v2g o){
    float2 emissUV = lerp3(v.uv, v.uv1, v.uv2, _EmissUVSet);
    float2 emiss2UV = lerp3(v.uv, v.uv1, v.uv2, _EmissUVSet2);
    o.uv.zw = Rotate2DCentered(TRANSFORM_TEX(emissUV, _EmissionMap), GetTime().y * _EmissRotSpeed) + (GetTime().y * _EmissScroll);
    o.uv4 = Rotate2DCentered(TRANSFORM_TEX(emiss2UV, _EmissionMap2), GetTime().y * _EmissRotSpeed2) + (GetTime().y * _EmissScroll2);
}
#endif

//----------------------------
// FORWARD && ADD PASSES
//----------------------------
#if (FORWARD_PASS && !OUTLINE_PASS) || ADDITIVE_PASS

v2g vert (appdata v) {
    v2g o = (v2g)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

    MAINTEX_KEEPALIVE(v.vertex, v.uv.xy);

    o.rawUV = v.uv.xy;

    audioLinkData al = (audioLinkData)1;
    #if defined(_AUDIOLINK_ON)
        InitializeAudioLink(al);
    #endif

    float roundingMask = 0;
    #if defined(_VERTEX_MANIP_ON)
        float4 vertManipMask = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_VertexManipMask, sampler_MainTex, v.uv.xy, 0);
        roundingMask = vertManipMask.g;
        #if defined(_AUDIOLINK_ON)
            float vertManipAL = GetAudioLinkBand(al, _AudioLinkVertManipBand, _AudioLinkRemapVertManipMin, _AudioLinkRemapVertManipMax);
            float vertManipALStr = lerp(1, vertManipAL, _AudioLinkVertManipMultiplier*_AudioLinkStrength);
            _VertexExpansion *= vertManipALStr;
            _VertexRotation *= vertManipALStr;
        #endif
        v.vertex.xyz += _VertexExpansion * lerp(v.normal.xyz, abs(v.normal.xyz), _VertexExpansionClamp) * vertManipMask.r * 0.001;
        if (any(_VertexWave))
            WaveVertex(v, vertManipMask.a);
        _VertexRotation += GetVertexSpin();
        if (_VertexClock > 0)
            _VertexRotation.x -= GetClockAngle();
        if (any(_VertexRotation))
            RotateVertex(v, vertManipMask.b);
        v.vertex.xyz += _VertexPosition * vertManipMask.b;
        if (_VertexWorldLock > 0)
            LockVertexToWorld(v, vertManipMask.b);
    #endif
    float4 localPos = v.vertex;

    UBER_PRO_VERT(o, v, al, roundingMask)
    #if !defined(UBER_PRO)
        o.worldPos = mul(unity_ObjectToWorld, localPos);
        #if defined(_VERTEX_MANIP_ON)
            if (_VertexRounding > 0){
                #if defined(_AUDIOLINK_ON)
                    _VertexRounding *= lerp(1, vertManipAL, _AudioLinkVertManipMultiplier*_AudioLinkStrength);
                #endif
                ApplyVertRounding(o.worldPos, localPos, _VertexRoundingPrecision, _VertexRounding, roundingMask);
            }
        #endif
        o.pos = UnityObjectToClipPos(localPos);
        o.normal = UnityObjectToWorldNormal(v.normal);
        o.tangent.xyz = UnityObjectToWorldDir(v.tangent.xyz);
    #endif
    #if REFRACTION_ENABLED && !UBER_PRO_GEOMETRY_STAGE
        o.grabPos = ComputeGrabScreenPos(o.pos);
    #endif
    TransferNearClip(o, v.uv.xy);

    UBER_PRO_VERT_LOCAL_POS(o, localPos)
    o.tangent.w = v.tangent.w;

    float2 detailUV = lerp3(v.uv, v.uv1, v.uv2, _UVSec);
    o.uv.xy = TRANSFORM_TEX(v.uv, _MainTex) + (GetTime().y * _MainTexScroll);
    TransferEmissionUVs(v, o);
    o.uv2.xy = TRANSFORM_TEX(detailUV, _DetailAlbedoMap) + (GetTime().y * _DetailScroll);
    o.uv2.zw = TRANSFORM_TEX(v.uv, _RimTex) + (GetTime().y * _RimScroll);
    o.uv3 = TRANSFORM_TEX(v.uv, _DistortUVMap) + (GetTime().y * _DistortUVScroll);
    o.color = v.color;
    #if SPRITESHEET_FRAMES_INTERPOLATED
        o.spriteFrames = GetSpritesheetFrames();
    #endif

    o.uv.xy = Rotate2D(o.uv.xy, _MainTexRot);
    o.uv2.xy = Rotate2D(o.uv2.xy, _DetailRot);

    #if FORWARD_PASS && defined(VERTEXLIGHT_ON)
        o.vertexLights = 1;
    #endif

    #if !defined(UBER_PRO_GEOMETRY)
        MOCHIE_TRANSFER_SHADOW(o, v.uv1);
        MOCHIE_TRANSFER_FOG(o, o.pos);
        if (_Hide == 1 || IsMirrorHidden())
            o.pos = 0.0/_NaNLmao;
    #endif
    return o;
}

#if defined(UBER_PRO_GEOMETRY)
    #include "Assets/Mochie Pro/Uber Shader/UberProGeom.cginc"
#endif

#if defined(_PARALLAXMAP_ON) && PARALLAX_DEPTH_ENABLED
float4 frag (g2f i, bool frontFace : SV_IsFrontFace, out float depth : SV_PARALLAX_DEPTH) : SV_Target {
#else
float4 frag (g2f i, bool frontFace : SV_IsFrontFace) : SV_Target {
#endif

    UNITY_SETUP_INSTANCE_ID(i);
    GetProbeSH();

    float4 mainTexSampler = 0;
    MAINTEX_KEEPALIVE(mainTexSampler, i.uv.xy);

    #if defined(_PARALLAXMAP_ON)
        float2 uvCenterShift = PARALLAX_UV_CENTER_SHIFT(i.uv.xy);
    #endif

    #if defined(_PBR_PREVIEW_ON) && ADDITIVE_PASS
        return 0;
    #endif

    #if ADDITIVE_PASS
        bool lightOnly = true;
    #else
        bool lightOnly = false;
    #endif

    audioLinkData al = (audioLinkData)1;
    #if defined(_AUDIOLINK_ON)
        InitializeAudioLink(al);
    #endif

    UBER_PRO_FRAG_FALLOFF(i)

    NearClip(i);

    #if defined(_UV_DISTORTION_ON)
        ApplyUVDistortion(i, al, uvOffset);
    #endif

    #if defined(_PARALLAXMAP_ON)
        float3 parallaxViewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos.xyz);
        float rayDistance = ApplyParallax(i, parallaxViewDir, uvCenterShift);
        #if PARALLAX_DEPTH_ENABLED
            depth = GetParallaxDepth(i.pos.z, i.worldPos.xyz, parallaxViewDir, rayDistance);
        #endif
    #elif defined(_PACKED_WORKFLOW_ON)
        packedTex = MOCHIE_SAMPLE_TEX2D_SAMPLER(_PackedMap, sampler_MainTex, i.uv.xy);
    #endif

    UBER_PRO_FRAG_DISSOLVE(i, al)

    #if REFRACTION_ENABLED
        i.grabPos = UNITY_PROJ_COORD(i.grabPos);
    #endif

    #if defined(POINT) || defined(SPOT) || defined(POINT_COOKIE)
        POI_LIGHT_ATTENUATION(atten, shadows, i, i.worldPos.xyz);
        float scatterAtten = atten * lerp(1, shadows, _ScatterShadow * GetShadowStrength());
    #elif defined(_SUBSURFACE_ON) || defined(DIRECTIONAL_COOKIE)
        float shadow = MOCHIE_SHADOW_ATTENUATION(i, i.worldPos.xyz);
        float lightFalloff = GetDirectionalLightFalloff(i, i.worldPos.xyz);
        float atten = lightFalloff * shadow;
        float scatterShadow = lerp(1, shadow, _ScatterShadow * GetShadowStrength());
        float scatterAtten = lightFalloff * scatterShadow;
    #else
        MOCHIE_LIGHT_ATTENUATION(atten, i, i.worldPos.xyz);
        float scatterAtten = atten;
    #endif

    #if defined(UNITY_PASS_FORWARDBASE)
        [branch]
        if (_UdonLightVolumeEnabled == 1 && _LightVolumesToggle == 1){
            float3 L0, L1r, L1g, L1b;
            #if defined(_SHADING_ON)
                float3 lightVolumeNormal = normalize(i.normal) * (frontFace || _Screenspace == 1 || _FlipBackfaceNormals == 0 ? 1 : -1);
                LightVolumeSH(i.worldPos, L0, L1r, L1g, L1b, i.normal * _LightVolumeBias, lightVolumeNormal, GetLightVolumeShading());
            #else
                LightVolumeSH(i.worldPos, L0, L1r, L1g, L1b);
            #endif
            ApplyLightVolumeSH(L0, L1r, L1g, L1b);
        }
    #endif

    atten = FadeShadows(i, atten);
    masks m = GetMasks(i);
    float4 albedo = GetAlbedo(i, m, al);
    #if defined(_SUBSURFACE_ON)
        InitializeSubsurface(i, m, albedo.rgb);
    #endif
    lighting l = GetLighting(i, m, atten, frontFace);
    #if defined(DIRECTIONAL_COOKIE)
        l.rtShadow = shadow;
    #endif

    #if NON_OPAQUE_RENDERING
        albedo.a = lerp(1, albedo.a, _AlphaStrength);
    #endif

    #if defined(_ALPHATEST_ON)
        if (!UsesUnlitSpritesheetAlpha())
            ApplyCutout(i, albedo);
    #endif

    #if defined(_EMISSION_ON)
        float4 emiss, emiss2;
        SampleEmission(i, lightOnly, emiss, emiss2);
    #endif

    float4 diffuse = albedo;
    float3 shadowCol = 1;

    #if defined(_SHADING_ON)
        #if defined(POINT) || defined(SPOT) || defined(POINT_COOKIE)
            shadowCol = GetAddRamp(i, l, m, shadows, atten);
        #elif defined(DIRECTIONAL_COOKIE)
            shadowCol = GetForwardRamp(i, l, m, shadow, scatterShadow) * GetSoftShadow(shadow, l, m) * lightFalloff;
        #elif ADDITIVE_PASS
            shadowCol = GetForwardRamp(i, l, m, atten, scatterAtten) * GetSoftShadow(atten, l, m);
        #else
            shadowCol = GetForwardRamp(i, l, m, atten, scatterAtten);
        #endif
        diffuse.rgb = GetWorkflow(i, l, m, albedo.rgb);
        [branch]
        if (_GSAA == 1)
            smoothness = 1 - GSAARoughness(l.normal, 1 - smoothness);
        roughness = GetRoughness(smoothness);

        float3 reflCol = 1;
        #if defined(_REFLECTIONS_ON)
            reflCol = GetReflections(i, l, m, lerp(roughness, _ReflRough, _ReflUseRough)) * _ReflCol.rgb;
        #endif

        #if defined(_ALPHAPREMULTIPLY_ON)
            diffuse = PremultiplyAlpha(diffuse, omr);
        #endif

        diffuse.rgb = GetMochieBRDF(i, l, m, diffuse, albedo, specularTint, reflCol, omr, smoothness, shadowCol, metallic, scatterAtten);
        
        #if FORWARD_PASS && defined(_RIM_ON)
            ApplyRimLighting(i, l, m, al, diffuse.rgb);	
        #endif

        #if defined(_ENVIRONMENT_RIM_ON)
            ApplyERimLighting(i, l, m, diffuse.rgb, lerp(roughness, _ERimRoughness, _ERimUseRough));
        #endif

    // SHADING OFF
    #else
        #if FORWARD_PASS
            diffuse = GetDiffuse(l, albedo, 1);
        #else
            float ramp = smoothstep(0, 0.005, l.NdotL) * atten;
            diffuse = GetDiffuse(l, albedo, ramp);
        #endif
    #endif

    #if REFRACTION_ENABLED
        if (_UnlitRefraction == 1)
            ApplyRefraction(i, l, m, diffuse.rgb);
    #endif

    #if defined(_EMISSION_ON)
        float emissStrength = GetEmissionStrength(m, al) * m.emissMask;
        #if !ADDITIVE_PASS
            emissStrength *= GetLightReactivity(l, shadowCol);
        #endif
        ApplyEmission(emiss, emiss2, diffuse.rgb, emissStrength, lightOnly);
    #endif

    #if defined(_FLIPBOOK_ON)
        if (_EnableSpritesheet == 1 && _UnlitSpritesheet == 1)
            ApplySpritesheet0(i, diffuse, lightOnly);
        if (_EnableSpritesheet1 == 1 && _UnlitSpritesheet1 == 1)
            ApplySpritesheet1(i, diffuse, lightOnly);
        #if defined(_ALPHATEST_ON)
            if (UsesUnlitSpritesheetAlpha())
                ApplyCutout(i, diffuse);
        #endif
    #endif

    UBER_PRO_FRAG_RIMS(i, diffuse)

    #if defined(_AUDIOLINK_ON) && FORWARD_PASS
        ApplyVisualizers(i.rawUV, diffuse.rgb);
    #endif

    #if defined(_BASECOLOR_DISSOLVE_ON) && FORWARD_PASS
        diffuse.rgb += bcRimColor;
    #endif

    #if defined(_POST_FILTERING_ON)
        ApplyFiltering(i, m, diffuse.rgb, lightOnly);
    #endif

    #if FORWARD_PASS && defined(_ALPHAPREMULTIPLY_ON)
        MOCHIE_APPLY_FOG_COLOR(i.fogCoord, diffuse, unity_FogColor * saturate(diffuse.a));
    #else
        MOCHIE_APPLY_FOG(i.fogCoord, diffuse);
    #endif

    #if defined(_PBR_PREVIEW_ON)
        ApplyMetallicPreview(diffuse.rgb);
        ApplyRoughPreview(diffuse.rgb);
        ApplySmoothPreview(diffuse.rgb);
        ApplyAOPreview(diffuse.rgb);
        ApplyHeightPreview(diffuse.rgb);
    #endif
    
    float4 finalCol = diffuse + (mainTexSampler*0.000001);
    #if NON_OPAQUE_RENDERING
        finalCol.a = saturate(finalCol.a);
    #else
        finalCol.a = 1;
    #endif

    return finalCol;
}
#endif

//----------------------------
// OUTLINE PASS
//----------------------------
#if OUTLINE_PASS

v2g vert (appdata v) {
    v2g o = (v2g)0;

    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

    MAINTEX_KEEPALIVE(v.vertex, v.uv.xy);

    o.rawUV = v.uv.xy;

    #if TRANSPARENT_RENDERING
        o.pos = 0.0/_NaNLmao;
    #else
        audioLinkData al = (audioLinkData)1;
        #if defined(_AUDIOLINK_ON)
            InitializeAudioLink(al);
        #endif
        o.thicknessMask = 1;
        #if defined(_SEPARATE_MASKING_ON)
            float2 thickMaskUV = v.uv.xy;
            #if defined(_MASK_TRANSFORMS_ON)
                thickMaskUV = TRANSFORM_TEX(v.uv, _OutlineMask) + (GetTime().y * _OutlineMaskScroll);
            #endif
            o.thicknessMask = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_OutlineMask, sampler_MainTex, thickMaskUV,0);
        #elif defined(_PACKED_MASKING_ON)
            o.thicknessMask = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_PackedMask3, sampler_MainTex, v.uv.xy, 0).a;
        #endif
        float outlineThickness = _OutlineThicc*0.01*_OutlineMult*o.thicknessMask;
        #if defined(_AUDIOLINK_ON)
            float alThicc = GetAudioLinkBand(al, _AudioLinkOutlineBand, _AudioLinkRemapOutlineMin, _AudioLinkRemapOutlineMax);
            outlineThickness *= lerp(1, alThicc, _AudioLinkOutlineMultiplier * _AudioLinkStrength);
        #endif
        v.vertex.xyz += v.normal*outlineThickness*lerp(1,max(v.color.r, max(v.color.g, v.color.b)),_UseVertexColor);

        float roundingMask = 0;
        #if defined(_VERTEX_MANIP_ON)
            float4 vertManipMask = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_VertexManipMask, sampler_MainTex, v.uv.xy, 0);
            roundingMask = vertManipMask.g;
            #if defined(_AUDIOLINK_ON)
                float vertManipAL = GetAudioLinkBand(al, _AudioLinkVertManipBand, _AudioLinkRemapVertManipMin, _AudioLinkRemapVertManipMax);
                float vertManipALStr = lerp(1, vertManipAL, _AudioLinkVertManipMultiplier*_AudioLinkStrength);
                _VertexExpansion *= vertManipALStr;
                _VertexRotation *= vertManipALStr;
            #endif
            v.vertex.xyz += _VertexExpansion * lerp(v.normal.xyz, abs(v.normal.xyz), _VertexExpansionClamp) * vertManipMask.r * 0.001;
            if (any(_VertexWave))
                WaveVertex(v, vertManipMask.a);
            _VertexRotation += GetVertexSpin();
            if (_VertexClock > 0)
                _VertexRotation.x -= GetClockAngle();
            if (any(_VertexRotation))
                RotateVertex(v, vertManipMask.b);
            v.vertex.xyz += _VertexPosition * vertManipMask.b;
            if (_VertexWorldLock > 0)
                LockVertexToWorld(v, vertManipMask.b);
        #endif
        float4 localPos = v.vertex;

        UBER_PRO_VERT(o, v, al, roundingMask)
        #if !defined(UBER_PRO)
            o.worldPos = mul(unity_ObjectToWorld, localPos);
            #if defined(_VERTEX_MANIP_ON)
                if (_VertexRounding > 0){
                    #if defined(_AUDIOLINK_ON)
                        _VertexRounding *= lerp(1, vertManipAL, _AudioLinkVertManipMultiplier*_AudioLinkStrength);
                    #endif
                    ApplyVertRounding(o.worldPos, localPos, _VertexRoundingPrecision, _VertexRounding, roundingMask);
                }
            #endif
            o.pos = UnityObjectToClipPos(localPos);
            o.normal = UnityObjectToWorldNormal(v.normal);
            o.tangent.xyz = UnityObjectToWorldDir(v.tangent.xyz);
        #endif
        TransferNearClip(o, v.uv.xy);

        UBER_PRO_VERT_LOCAL_POS(o, localPos)
        o.tangent.w = v.tangent.w;

        float2 detailUV = lerp3(v.uv, v.uv1, v.uv2, _UVSec);
        o.uv.xy = TRANSFORM_TEX(v.uv, _MainTex) + (GetTime().y * _MainTexScroll);
        TransferEmissionUVs(v, o);
        o.uv2.xy = TRANSFORM_TEX(detailUV, _DetailAlbedoMap) + (GetTime().y * _DetailScroll);
        o.uv2.zw = TRANSFORM_TEX(v.uv, _OutlineTex) + (GetTime().y * _OutlineScroll);
        o.uv3 = TRANSFORM_TEX(v.uv, _DistortUVMap) + (GetTime().y * _DistortUVScroll);
        o.color = v.color;
        TransferOutlineClip(o);
        #if SPRITESHEET_FRAMES_INTERPOLATED
            o.spriteFrames = GetSpritesheetFrames();
        #endif

        o.uv.xy = Rotate2D(o.uv.xy, _MainTexRot);
        o.uv2.xy = Rotate2D(o.uv2.xy, _DetailRot);

        #if defined(VERTEXLIGHT_ON)
            o.vertexLights = 1;
        #endif

        #if !defined(UBER_PRO_GEOMETRY)
            MOCHIE_TRANSFER_SHADOW(o, v.uv1);
            MOCHIE_TRANSFER_FOG(o, o.pos);
        #endif
    #endif
    #if !defined(UBER_PRO_GEOMETRY)
        if (_Hide == 1 || IsMirrorHidden())
            o.pos = 0.0/_NaNLmao;
    #endif

    return o;
}

#if defined(UBER_PRO_GEOMETRY)
    #include "Assets/Mochie Pro/Uber Shader/UberProGeom.cginc"
#endif

float4 frag(g2f i) : SV_Target {

    UNITY_SETUP_INSTANCE_ID(i);
    GetProbeSH();

    OutlineClip(i);

    float4 mainTexSampler = 0;
    MAINTEX_KEEPALIVE(mainTexSampler, i.uv.xy);

    float4 col = 0;

    #if defined(_PBR_PREVIEW_ON)
        discard;
    #endif

    #if defined(_FLIPBOOK_ON) && (NON_OPAQUE_RENDERING)
        if (_UseSpritesheetAlpha == 1)
            discard;
    #endif

    audioLinkData al = (audioLinkData)1;
    #if defined(_AUDIOLINK_ON)
        InitializeAudioLink(al);
    #endif

    UBER_PRO_OUTLINE_FALLOFF(i, al)

    NearClip(i);

    #if defined(_PACKED_WORKFLOW_ON)
        packedTex = MOCHIE_SAMPLE_TEX2D_SAMPLER(_PackedMap, sampler_MainTex, i.uv.xy);
    #endif

    masks m = GetMasks(i);

    bool needsBaseColor = _ApplyAlbedoTint == 1;
    #if defined(_ALPHATEST_ON)
        needsBaseColor = needsBaseColor || (_UseAlphaMask != 1 && _UseOutlineTexAlpha != 1);
    #endif
    float atten = 1;
    lighting l = (lighting)0;
    [branch]
    if (needsBaseColor || _ApplyOutlineLighting == 1 || (_ApplyOutlineEmiss == 1 && _ReactToggle == 1)){
        MOCHIE_LIGHT_ATTENUATION(lightAtten, i, i.worldPos.xyz);
        atten = FadeShadows(i, lightAtten);
        #if defined(UNITY_PASS_FORWARDBASE)
            [branch]
            if (_UdonLightVolumeEnabled == 1 && _LightVolumesToggle == 1){
                float3 L0, L1r, L1g, L1b;
                #if defined(_SHADING_ON)
                    LightVolumeSH(i.worldPos, L0, L1r, L1g, L1b, i.normal * _LightVolumeBias, normalize(i.normal), GetLightVolumeShading());
                #else
                    LightVolumeSH(i.worldPos, L0, L1r, L1g, L1b);
                #endif
                ApplyLightVolumeSH(L0, L1r, L1g, L1b);
            }
        #endif
        l = GetLighting(i, m, atten, true);
    }

    float4 baseColor = 1;
    [branch]
    if (needsBaseColor)
        baseColor = GetAlbedo(i, m, al);
    float4 outlineTex = MOCHIE_SAMPLE_TEX2D_SAMPLER(_OutlineTex, sampler_MainTex, i.uv2.zw) * _OutlineCol;
    float4 albedo = lerp(outlineTex, outlineTex * baseColor, _ApplyAlbedoTint);

    #if defined(_ALPHATEST_ON)
        if (_UseAlphaMask == 1){
            float2 alphaMaskUV = TRANSFORM_TEX(i.rawUV, _AlphaMask);
            float4 alphaMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_AlphaMask, sampler_MainTex, alphaMaskUV) * _Color.a * lerp(1, i.color.a, _VertexColor);
            albedo.a = ChannelCheck(alphaMask, _AlphaMaskChannel);
        }
        else {
            albedo.a = lerp(baseColor.a, outlineTex.a, _UseOutlineTexAlpha);
        }
        albedo.a = lerp(1, albedo.a, _AlphaStrength);
        ApplyCutout(i, albedo);
    #endif

    float4 diffuse = albedo;
    float3 shadowCol = 1;

    if (_ApplyOutlineLighting == 1){
        #if defined(_SHADING_ON)
            shadowCol = GetForwardRamp(i, l, m, atten, atten);
            diffuse.rgb = GetMochieBRDF(i, l, m, diffuse, albedo, specularTint, 0, omr, smoothness, shadowCol, metallic, atten);
        #else
            diffuse = GetDiffuse(l, albedo, 1);
        #endif
    }

    col = diffuse;
    
    #if defined(_EMISSION_ON)
        [branch]
        if (_ApplyOutlineEmiss == 1){
            float emissStrength = GetEmissionStrength(m, al);
            float3 emiss = clamp(diffuse.rgb + _EmissionColor.rgb * emissStrength, 0, _EmissionColor.rgb);
            [branch]
            if (_ApplyAlbedoTint == 1){
                float4 emissMap, emissMap2;
                SampleEmission(i, false, emissMap, emissMap2);
                emiss = diffuse.rgb;
                ApplyEmission(emissMap, emissMap2, emiss, emissStrength * m.emissMask, false);
                emiss = max(0, emiss);
            }
            col.rgb = lerp(diffuse.rgb, emiss, GetLightReactivity(l, shadowCol));
        }
    #endif
    
    UBER_PRO_OUTLINE_RIMS(i, col)

    #if defined(_POST_FILTERING_ON)
        ApplyFiltering(i, m, col.rgb);
    #endif

    MOCHIE_APPLY_FOG(i.fogCoord, col);
    float4 finalCol = col + (mainTexSampler*0.000001);
    
    #if NON_OPAQUE_RENDERING
        finalCol.a = saturate(finalCol.a);
    #else
        finalCol.a = 1;
    #endif

    return finalCol;
}
#endif

//----------------------------
// SHADOWCASTER PASS
//----------------------------
#if SHADOW_PASS

v2g vert (appdata v) {
    v2g o = (v2g)0;

    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    MAINTEX_KEEPALIVE(v.vertex, v.uv.xy);

    o.rawUV = v.uv.xy;

    audioLinkData al = (audioLinkData)1;
    #if defined(_AUDIOLINK_ON)
        InitializeAudioLink(al);
    #endif

    #if defined(OUTLINE_VARIANT)
        float thicknessMask = 1;
        #if defined(_SEPARATE_MASKING_ON)
            float2 thickMaskUV = v.uv.xy;
            #if defined(_MASK_TRANSFORMS_ON)
                thickMaskUV = TRANSFORM_TEX(v.uv, _OutlineMask) + (GetTime().y * _OutlineMaskScroll);
            #endif
            thicknessMask = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_OutlineMask, sampler_MainTex, thickMaskUV,0);
        #elif defined(_PACKED_MASKING_ON)
            thicknessMask = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_PackedMask3, sampler_MainTex, v.uv.xy, 0).a;
        #endif
        float outlineThickness = _OutlineThicc*0.01*_OutlineMult*thicknessMask;
        #if defined(_AUDIOLINK_ON)
            float alThicc = GetAudioLinkBand(al, _AudioLinkOutlineBand, _AudioLinkRemapOutlineMin, _AudioLinkRemapOutlineMax);
            outlineThickness *= lerp(1, alThicc, _AudioLinkOutlineMultiplier * _AudioLinkStrength);
        #endif
        v.vertex.xyz += v.normal*outlineThickness*lerp(1,max(v.color.r, max(v.color.g, v.color.b)),_UseVertexColor);
    #endif

    float roundingMask = 0;
    #if defined(_VERTEX_MANIP_ON)
        float4 vertManipMask = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(_VertexManipMask, sampler_MainTex, v.uv.xy, 0);
        roundingMask = vertManipMask.g;
        #if defined(_AUDIOLINK_ON)
            float vertManipAL = GetAudioLinkBand(al, _AudioLinkVertManipBand, _AudioLinkRemapVertManipMin, _AudioLinkRemapVertManipMax);
            float vertManipALStr = lerp(1, vertManipAL, _AudioLinkVertManipMultiplier*_AudioLinkStrength);
            _VertexExpansion *= vertManipALStr;
            _VertexRotation *= vertManipALStr;
        #endif
        v.vertex.xyz += _VertexExpansion * lerp(v.normal.xyz, abs(v.normal.xyz), _VertexExpansionClamp) * vertManipMask.r * 0.001;
        if (any(_VertexWave))
            WaveVertex(v, vertManipMask.a);
        _VertexRotation += GetVertexSpin();
        if (_VertexClock > 0)
            _VertexRotation.x -= GetClockAngle();
        if (any(_VertexRotation))
            RotateVertex(v, vertManipMask.b);
        v.vertex.xyz += _VertexPosition * vertManipMask.b;
        if (_VertexWorldLock > 0)
            LockVertexToWorld(v, vertManipMask.b);
    #endif
    float4 localPos = v.vertex;

    UBER_PRO_VERT(o, v, al, roundingMask)
    #if !defined(UBER_PRO)
        o.worldPos = mul(unity_ObjectToWorld, localPos);
        #if defined(_VERTEX_MANIP_ON)
            if (_VertexRounding > 0){
                #if defined(_AUDIOLINK_ON)
                    _VertexRounding *= lerp(1, vertManipAL, _AudioLinkVertManipMultiplier*_AudioLinkStrength);
                #endif
                ApplyVertRounding(o.worldPos, localPos, _VertexRoundingPrecision, _VertexRounding, roundingMask);
            }
        #endif
        o.pos = UnityObjectToClipPos(localPos);
        #if REFRACTION_ENABLED
            o.grabPos = ComputeGrabScreenPos(o.pos);
        #endif
        #if defined(_PARALLAXMAP_ON)
            o.normal = UnityObjectToWorldNormal(v.normal);
        #endif
        v.vertex = localPos;
    #endif
    TransferNearClip(o, v.uv.xy);

    UBER_PRO_VERT_LOCAL_POS(o, localPos)
    o.uv.xy = TRANSFORM_TEX(v.uv, _MainTex) + (GetTime().y * _MainTexScroll);
    o.uv.xy = Rotate2D(o.uv.xy, _MainTexRot);
    o.color = v.color;

    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    #if !defined(UBER_PRO_GEOMETRY)
        bool hidden = _Hide == 1 || IsMirrorHidden() || IsShadowCasterHidden();
        UBER_PRO_SHADOW_HIDDEN(hidden)
        if (hidden)
            o.pos = 0.0/_NaNLmao;
    #endif
    return o;
}

#if defined(UBER_PRO_GEOMETRY)
    #include "Assets/Mochie Pro/Uber Shader/UberProGeom.cginc"
#endif

#if defined(_PARALLAXMAP_ON)
float4 frag(g2f i, out float depth : SV_PARALLAX_DEPTH) : SV_Target {
#else
float4 frag(g2f i) : SV_Target {
#endif

    UNITY_SETUP_INSTANCE_ID(i);

    float4 mainTexSampler = 0;
    MAINTEX_KEEPALIVE(mainTexSampler, i.uv.xy);

    NearClip(i);

    #if defined(_PARALLAXMAP_ON)
        float3 parallaxViewDir = GetParallaxViewDir(i.worldPos.xyz);
        float rayDistance = ApplyParallax(i, parallaxViewDir, 0);
        depth = GetParallaxDepth(i.pos.z, i.worldPos.xyz, parallaxViewDir, rayDistance);
    #endif

    #if NON_OPAQUE_RENDERING
        audioLinkData al = (audioLinkData)1;
        #if defined(_AUDIOLINK_ON)
            InitializeAudioLink(al);
        #endif
        UBER_PRO_SHADOW_FALLOFF(i)

        float4 albedo = _MainTex.Sample(sampler_MainTex, i.uv.xy) * _Color;
        ApplyBCDissolve(i, al, albedo, bcRimColor);
        if (_UseAlphaMask == 1){
            float2 alphaMaskUV = TRANSFORM_TEX(i.rawUV, _AlphaMask);
            float4 alphaMask = MOCHIE_SAMPLE_TEX2D_SAMPLER(_AlphaMask, sampler_MainTex, alphaMaskUV) * _Color.a;
            albedo.a = ChannelCheck(alphaMask, _AlphaMaskChannel);
        }
        albedo.a *= lerp(1, i.color.a, _VertexColor);
        #if defined(_ALPHAPREMULTIPLY_ON)
            albedo.a = ShadowPremultiplyAlpha(i, albedo.a);
        #endif
        
        #if NON_OPAQUE_RENDERING
            albedo.a = lerp(1, albedo.a, _AlphaStrength);
        #endif

        if (_BlendMode == 1){
            if (_SoftenEdgeToggle == 1)
                albedo.a = SoftenEdge(albedo.a, i.pos.xy, _SoftenEdge, _SoftenEdgeBias);
            clip(albedo.a - _Cutoff);
        }
        else if (_BlendMode > 1){
            DitherClip(albedo.a, i.pos.xy);
        }

    #endif

    UBER_PRO_SHADOW_DISSOLVE(i, al)

    return mainTexSampler*0.0000001;
    // SHADOW_CASTER_FRAGMENT(i);
}
#endif

#endif // UBER_PASS_INCLUDED