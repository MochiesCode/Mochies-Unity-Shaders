#ifndef WATER_FRAG_INCLUDED
#define WATER_FRAG_INCLUDED

float2 GetTextureUV(v2f i){
    return IsWorldSpace() ? -i.rest.xy * abs(_GlobalTexCoordScaleWorld) : i.rest.zw * abs(_GlobalTexCoordScaleUV);
}

// The flow map reads where the textures it moves do, so its directions match theirs. Only UV space takes its own UV set
float2 GetFlowUV(v2f i){
    return IsWorldSpace() ? GetTextureUV(i) : i.uvExtra.xy * abs(_GlobalTexCoordScaleUV);
}

// Visualize Flow Map
float3 SampleFlowMap(v2f i){
    return MOCHIE_SAMPLE_TEX2D_SAMPLER(_FlowMap, sampler_NormalMap0, GetFlowUV(i) * _FlowMapScale).rgb;
}

// The water's own surface. A map is only read when one is assigned: Unity's default textures are 4 texels wide
struct SurfaceMaterial {
    float3 baseColor;
    float roughness;
    float metallic;
    float opacity;
};

SurfaceMaterial GetSurfaceMaterial(float2 uv, float2 distortion, bool flowing, WaterFlow f){
    SurfaceMaterial m;
    float time = GetTime().y * 0.1;
    m.baseColor = _Color.rgb;
    [branch]
    if (_MainTex_TexelSize.z > 4){
        float2 baseUV = TRANSFORM_TEX(uv, _MainTex) + _MainTexScroll * time + distortion * _BaseColorDistortionStrength;
        m.baseColor *= SampleLayer(_MainTex, baseUV, flowing && _BaseColorFlowToggle == 1, f, _BaseColorStochasticToggle == 1).rgb;
    }
    m.roughness = _Roughness;
    #if !defined(WATER_TEXTURE_KEYWORDS) || defined(_ROUGHNESS_MAP_ON)
        [branch]
        if (_RoughnessMap_TexelSize.z > 4)
            m.roughness *= SampleLayer(_RoughnessMap, TRANSFORM_TEX(uv, _RoughnessMap), flowing && _RoughnessFlowToggle == 1, f, false).r;
    #endif
    m.metallic = _Metallic;
    #if !defined(WATER_TEXTURE_KEYWORDS) || defined(_METALLIC_MAP_ON)
        [branch]
        if (_MetallicMap_TexelSize.z > 4)
            m.metallic *= SampleLayer(_MetallicMap, TRANSFORM_TEX(uv, _MetallicMap), flowing && _MetallicFlowToggle == 1, f, false).r;
    #endif
    m.opacity = _Opacity;
    [branch]
    if (_OpacityMask_TexelSize.z > 4)
        m.opacity *= MOCHIE_SAMPLE_TEX2D_SAMPLER(_OpacityMask, sampler_NormalMap0, TRANSFORM_TEX(uv, _OpacityMask) + _OpacityMaskScroll * time).r;
    return m;
}

// Water's F0 is 0.02, metallic raises it toward the base color
float3 GetFresnel(float cosTheta, float roughness, float3 f0){
    float3 grazing = max(saturate(1.02 - roughness), f0);
    float t = 1 - saturate(cosTheta);
    return lerp(f0, grazing, t * t * t * t * t);
}

// The world around the surface, from the reflection probes or the cubemap
float3 SampleSurroundings(float3 worldPos, float3 dir, float roughness){
    #if defined(_REFLECTIONS_MANUAL_ON)
        return SampleReflectionCubemap(dir, roughness);
    #else
        return SampleReflectionProbes(worldPos, dir, roughness);
    #endif
}

// A view reflected down into the water meets the surface again, and only that bounce's share goes on up to what the reflection
// shows. The rest is the water itself, so ripples facing away look like the water around them instead of mirrors of the sky
float GetReflectionBounce(float3 reflDir, float3 up){
    float down = -dot(reflDir, up);
    return down > 0 ? GetFresnel(down, 0, 0.02).x : 1;
}

// What the surface is at a pixel: its shape, material, foam and roughness. Every lit pass starts from it
struct WaterPixel {
    float2 uv;
    float3 up, tangent, binormal, normal;
    float3 detail;
    SurfaceMaterial m;
    float3 f0;
    WaterFoam foam;
    bool flowing;
    WaterFlow flow;
    float2 baseUV;
    bool alignUV;
    float backEyeDepth;
    float specRoughBRDF, probeRoughness;
    // The normal the reflections and their Fresnel take
    float3 reflectNormal;
    // How high the waves put the surface over its rest height, in meters
    float crest;
    WATER_PRO_PIXEL_FIELDS
};

WaterPixel GetWaterPixel(v2f i, bool isFrontFace){
    WaterPixel p;
    float2 rest = i.rest.xy;
    #if defined(_VERT_FLIPBOOK_ON)
        flipbookWaveLod = GetFlipbookWaveLod(rest);
    #endif
    GerstnerWaves waves = GetDrawWaves(i);
    float waveVariance = FilterPixelWaves(waves, ddx(rest), ddy(rest));
    WaterSurface s = GetWaterSurface(waves, rest, WATER_PRO_PIXEL_LOD(rest), true);
    waveVariance += WATER_PRO_LOST_VARIANCE;
    float waveMask = GetWaveMask(rest);
    waveVariance *= waveMask * waveMask;
    float handedness = GetDrawFrame(i).w;
    p.crest = WaveVectorToWorld(s.offset).y;
    p.up = GetDrawFrame(i).xyz;
    p.tangent = normalize(WaveVectorToWorld(s.tangent));
    p.binormal = normalize(WaveVectorToWorld(s.binormal));
    float3 waveNormal = normalize(cross(p.binormal, p.tangent)) * handedness;
    p.uv = GetTextureUV(i);
    p.flowing = IsFlowOn();
    p.flow = (WaterFlow)0;
    [branch]
    if (p.flowing)
        p.flow = GetFlow(GetFlowUV(i), p.uv, rest);
    p.detail = GetDetailNormal(p.uv, p.flowing && _NormalFlowToggle == 1, p.flow);
    [branch]
    if (IsRainOn())
        p.detail = BlendNormals(p.detail, GetRainNormal(p.uv));
    float2 tilt = GetBumpTilt(p.detail.xy);
    p.normal = normalize(tilt.x * p.tangent + tilt.y * p.binormal + p.detail.z * waveNormal);
    p.m = GetSurfaceMaterial(p.uv, p.detail.xy, p.flowing, p.flow);
    p.f0 = lerp(0.02, p.m.baseColor, p.m.metallic);
    WATER_PRO_PIXEL_DECALS(p, rest)

    p.baseUV = i.uvGrab.xy / i.uvGrab.w;
    p.alignUV = !IsInMirror();
    // Opaque water is in the depth texture itself, and without Depth Effects nothing reads it, so both are treated as deep
    p.backEyeDepth = i.uvGrab.w + 1e4;
    #if defined(WATER_SCREEN_READS)
        [branch]
        if (_DepthEffectsToggle == 1)
            p.backEyeDepth = 1.0 / GetInvBackgroundDepth(i, p.alignUV ? AlignWithDepthTexel(p.baseUV) : p.baseUV);
    #elif defined(WATER_MOBILE) && !defined(_OPAQUE_MODE_ON)
        // Without a depth texture the water map's seabed gives the water's thickness: the eye depth where the view ray reaches
        // the seabed's depth under the surface
        [branch]
        if (_DepthEffectsToggle == 1 && HasSkyView()){
            float drop = max(dot(_WorldSpaceCameraPos - i.worldPos, GetDrawFrame(i).xyz), 0.001);
            p.backEyeDepth = i.uvGrab.w * (1 + GetWaterMapDepth(i.worldPos.xz) / drop);
        }
    #endif

    // Foam, which roughens the surface under it
    p.foam = (WaterFoam)0;
    [branch]
    if (IsFoamOn()){
        float placed = 0;
        [branch]
        if (_PlacedFoamToggle == 1)
            placed = _FoamMode == 0 ? MOCHIE_SAMPLE_TEX2D_SAMPLER(_FoamMap, sampler_NormalMap0, i.uvExtra.zw).r : i.vertexValues.x;
        float thickness = isFrontFace ? p.backEyeDepth - i.uvGrab.w : -1;
        #if defined(_OPAQUE_MODE_ON)
            // Opaque water has no depth texture to read, so its edge foam takes the water's thickness from the water map's seabed
            thickness = -1;
            [branch]
            if (isFrontFace && _DepthEffectsToggle == 1 && HasSkyView())
                thickness = i.uvGrab.w * GetWaterMapDepth(i.worldPos.xz) / max(dot(_WorldSpaceCameraPos - i.worldPos, GetDrawFrame(i).xyz), 0.001);
        #endif
        float edge = GetEdgeFoam(thickness);
        WATER_PRO_EDGE_FOAM(edge, rest)
        float cover = GetFoamCoverage(edge, GetWaterSurfaceFolding(s), waveVariance, placed, s.foam);
        WATER_PRO_DECAL_FOAM(cover, p)
        p.foam = GetFoam(cover, p.uv, p.detail.xy, p.flowing && _FoamFlowToggle == 1, p.flow);
    }
    p.m.roughness = lerp(p.m.roughness, _FoamRoughness, saturate(p.foam.cover * 2));

    // Tokuyoshi and Kaplanyan 2019, "Improved Geometric Specular Antialiasing", for the sun's highlight, which also spreads with the
    // slopes of the waves too short for the pixel. Reflections keep the material's roughness: the waves fade out smoothly and the
    // FFT and detail normals are filtered, so there's nothing for a blur to hide, and far water keeps its detail. With waves on,
    // the probes and the cubemap take the highlight's floor too
    float roughBRDF = max(p.m.roughness * p.m.roughness, 0.003);
    // From the waves' own normal: the detail normal maps are already filtered by their mips, so their ripples would only blur the
    // highlight a second time
    float3 normalDX = WATER_DDX_FINE(waveNormal);
    float3 normalDY = WATER_DDY_FINE(waveNormal);
    float pixelVariance = min(0.318 * (dot(normalDX, normalDX) + dot(normalDY, normalDY)), 0.18);
    p.specRoughBRDF = sqrt(saturate(roughBRDF * roughBRDF + pixelVariance + waveVariance));
    p.probeRoughness = _VertOffsetToggle == 1 ? sqrt(roughBRDF) : p.m.roughness;
    p.reflectNormal = p.normal;
    WATER_PRO_FAR_WATER(p, isFrontFace, normalize(_WorldSpaceCameraPos - i.worldPos), waveVariance)
    return p;
}

float4 frag (v2f i, bool isFrontFace : SV_IsFrontFace) : SV_Target {

    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    #if defined(NETWORK_TIME_INTERPOLATED)
        SetNetworkTime(i.networkTime);
    #endif

    WaterPixel p = GetWaterPixel(i, isFrontFace);
    float2 uv = p.uv;
    float3 up = p.up, tangent = p.tangent, binormal = p.binormal, normal = p.normal, detail = p.detail;
    SurfaceMaterial m = p.m;
    float3 f0 = p.f0;
    WaterFoam foam = p.foam;
    bool flowing = p.flowing;
    WaterFlow flow = p.flow;
    float2 baseUV = p.baseUV;
    float invSurfaceDepth = 1.0 / i.uvGrab.w;
    bool alignUV = p.alignUV;
    float backEyeDepth = p.backEyeDepth;
    float specRoughBRDF = p.specRoughBRDF, probeRoughness = p.probeRoughness;

    float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
    WaterLight light = GetDrawLight(i);
    // Only lightmaps, Light Volumes and Specular Occlusion shade the surface, from above and from below
    // Lightmaps and Light Volumes: their SH at the pixel takes the probes' place in the same split into sun and sky. Lightmapped
    // water takes the additive volumes on top of the lightmap, like other lightmapped surfaces
    float3 lvL0 = 0, lvL1r = 0, lvL1g = 0, lvL1b = 0;
    float3 lvSpecular = 0;
    float3 lightmapHighlight = 0;
    float localShare = 0;
    float3 lightmapLight = 0;
    #if defined(LIGHTMAP_ON)
        float2 lightmapUV = i.lightmapUV;
        if (WATER_PRO_LIGHTMAPPED){
            // The shore fix reads the water map's grid, which is in world space. In UV mode the rest position is the mesh's own, flat
            lightmapUV = GetShoreFixLightmapUV(i.lightmapUV, IsWorldSpace() ? i.rest.xy : mul(unity_ObjectToWorld, float4(i.rest.x, 0, i.rest.y, 1)).xz);
            GetLightmapSH(lightmapUV + detail.xy * (_LightmapDistortion * 0.05), up, lvL0, lvL1r, lvL1g, lvL1b);
            #if defined(BAKERY_LMSPEC)
                // Before the additive volumes come in, which make their own highlight
                [branch]
                if (isFrontFace)
                    lightmapHighlight = GetLightmapHighlight(lvL0, lvL1r, lvL1g, lvL1b, normal, viewDir, specRoughBRDF, f0);
            #endif
            #if defined(_LIGHTVOLUMES_ON)
                [branch]
                if (LightVolumesEnabled() && _AdditiveLightVolumesToggle == 1){
                    float3 aL0, aL1r, aL1g, aL1b;
                    #if defined(_LIGHTVOLUMES_PERLIGHT_ON)
                        LightVolumeAdditiveSHSpecular(i.worldPos, aL0, aL1r, aL1g, aL1b, lvSpecular, f0, 1 - m.roughness, normal, viewDir, GetDrawFrame(i).xyz * _LightVolumeBias, 0);
                    #else
                        LightVolumeAdditiveSH(i.worldPos, aL0, aL1r, aL1g, aL1b, GetDrawFrame(i).xyz * _LightVolumeBias);
                        [branch]
                        if (isFrontFace && _LightVolumeSpecularity != 0)
                            lvSpecular = LightVolumeSpecularDominant(f0, 1 - m.roughness, normal, viewDir, aL0, aL1r, aL1g, aL1b);
                    #endif
                    lvSpecular *= _AdditiveLightVolumeStrength;
                    lvL0 += aL0 * _AdditiveLightVolumeStrength;
                    lvL1r += aL1r * _AdditiveLightVolumeStrength;
                    lvL1g += aL1g * _AdditiveLightVolumeStrength;
                    lvL1b += aL1b * _AdditiveLightVolumeStrength;
                    _LightVolumesActive = 1;
                }
            #endif
            // Specular Occlusion reads the lightmap at the normal with the additive volumes on
            lightmapLight = max(lvL0 + float3(dot(lvL1r, normal), dot(lvL1g, normal), dot(lvL1b, normal)), 0);
            localShare = _IndirectStrength;
        }
        else light = GetProbeLight(light);
    #elif defined(_LIGHTVOLUMES_ON)
        [branch]
        if (LightVolumesEnabled()){
            _LightVolumesActive = 1;
            #if defined(_LIGHTVOLUMES_PERLIGHT_ON)
                LightVolumeSHSpecular(i.worldPos, lvL0, lvL1r, lvL1g, lvL1b, lvSpecular, f0, 1 - m.roughness, normal, viewDir, GetDrawFrame(i).xyz * _LightVolumeBias, 0);
            #else
                LightVolumeSH(i.worldPos, lvL0, lvL1r, lvL1g, lvL1b, GetDrawFrame(i).xyz * _LightVolumeBias);
            #endif
            localShare = _LightVolumeStrength;
        }
    #endif
    [branch]
    if (localShare > 0){
        #if defined(LIGHTMAP_ON)
            WaterLight localLight = GetLightmapLight(lvL0, lvL1r, lvL1g, lvL1b);
        #else
            WaterLight localLight = GetWaterLight(lvL0, lvL1r, lvL1g, lvL1b);
        #endif
        // Past 1 the strength brightens the baked light instead of overshooting it
        float boost = max(localShare, 1);
        light.sun = lerp(light.sun, localLight.sun, saturate(localShare)) * (HasRealtimeSun() ? 1 : boost);
        light.sky = lerp(light.sky, localLight.sky, saturate(localShare)) * boost;
        SetSunShare(light);
    }

    float2 baseUVDX = ddx(baseUV);
    float2 baseUVDY = ddy(baseUV);
    float2 invDepthSlope = float2(ddx(invSurfaceDepth) / (abs(baseUVDX.x) > 1e-9 ? baseUVDX.x : 1e-9), ddy(invSurfaceDepth) / (abs(baseUVDY.y) > 1e-9 ? baseUVDY.y : 1e-9));

    float3 col = 0;
    float3 grab = 0;
    float3 throughShare = 0;
    // AreaLit's diffuse light, for the foam
    float3 areaDiffuse = 0;
    [branch]
    if (isFrontFace){
        // Refraction: the shift the surface's tilt gives the ray at the depth of what's under it, checked against the depth
        float3 down = -up;
        float2 screenUV = baseUV;
        float seenEyeDepth = backEyeDepth;
        #if defined(WATER_SCREEN_READS)
        // Without Depth Effects the depth under the surface isn't known, so it bends as if the bottom were as deep as the bend
        // goes, and nothing checks what's in front of the water
        bool depthKnown = _DepthEffectsToggle == 1;
        float drop = dot(i.worldPos - _WorldSpaceCameraPos, down);
        float straightScale = depthKnown ? max(backEyeDepth - i.uvGrab.w, 0) * invSurfaceDepth : MAX_BEND_DEPTH / max(drop, 0.001);
        float depthBelow = clamp(drop * straightScale, 0, MAX_BEND_DEPTH);
        float3 bend = GetBendOffset(viewDir, normal, down, depthBelow);
        // A crest above the eye: the ray rises through its face, so it takes the face's whole bend, for as far above the
        // face as what's behind it is (up to the bend's limit), which starts at 0 at eye height
        [branch]
        if (drop < 0)
            bend = GetCrestBendOffset(viewDir, normal, clamp(-drop * straightScale, 0, MAX_BEND_DEPTH));
        float4 straightGrab = i.uvGrab * (1 + straightScale);
        float4 offsetGrab = MOCHIE_GRAB_SCREEN_POS(mul(UNITY_MATRIX_VP, float4(bend, 0)));
        float2 bentUV = GrabPosToUV(straightGrab + offsetGrab);
        bentUV = GrabPosToUV(straightGrab + offsetGrab * GetShiftFit(baseUV, bentUV));
        grab = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_GrabTexture, bentUV).rgb;
        [branch]
        if (depthKnown){
            // Most bent rays land behind the surface, so the grab is read there next to that depth check. Rays that land in front of
            // it try half the bend, then none
            float2 bentDepthUV = alignUV ? AlignWithDepthTexel(bentUV) : bentUV;
            float invBent = GetInvBackgroundDepth(i, bentDepthUV);
            [branch]
            if (invBent <= max(invSurfaceDepth + dot(invDepthSlope, bentDepthUV - baseUV), 1e-7)){
                screenUV = bentUV;
                seenEyeDepth = 1.0 / invBent;
            }
            else {
                float2 halfUV = lerp(baseUV, bentUV, 0.5);
                float2 halfDepthUV = alignUV ? AlignWithDepthTexel(halfUV) : halfUV;
                float invHalf = GetInvBackgroundDepth(i, halfDepthUV);
                if (invHalf <= max(invSurfaceDepth + dot(invDepthSlope, halfDepthUV - baseUV), 1e-7)){
                    screenUV = halfUV;
                    seenEyeDepth = 1.0 / invHalf;
                }
                grab = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_GrabTexture, screenUV).rgb;
            }
        }
        #endif

        // What's seen through the water, and the water between
        float3 seenRay = (i.worldPos - _WorldSpaceCameraPos) * invSurfaceDepth + GetScreenRayOffset(screenUV - baseUV);
        float3 seenPos = _WorldSpaceCameraPos + seenRay * seenEyeDepth;
        float seenDepth = max(dot(seenPos - i.worldPos, down), 0);
        float3 waterViewDir = GetWaterViewDir(viewDir, up);
        // The water runs from the surface to what's seen, along the view as it's drawn, so what shows far behind a wave or through
        // a crest above the eye takes all the water in between
        float waterPath = distance(seenPos, i.worldPos);
        float visibility = lerp(1, GetFogVisibility(waterPath), GetSurfaceFogAmount());
        float3 absorption = GetWaterAbsorption(GetDrawAbsorption(i).rgb, waterPath, seenDepth);
        float3 fogLight = GetFogLight(light, waterViewDir, 1, 1, waterPath) * GetSurfaceFogAmount();
        // Subsurface: sunlight glowing through the crests from Threshold's level up, through faces tilted toward the eye
        [branch]
        if (_SubsurfaceToggle == 1 && _SubsurfaceStrength > 0 && light.dir.y > 0){
            float crestHeight = max(GetWorldWaveHeight(GetDrawWaves(i)), 0.0001);
            float crest = smoothstep(-crestHeight * (1 - _SubsurfaceThreshold), crestHeight * _SubsurfaceThreshold, p.crest);
            float3 viewIn = GetWaterViewDir(viewDir, normal);
            const float g = 0.5;
            float phase = (1 - g * g) / pow(1 + g * g - 2 * g * dot(GetWaterLightDir(light.dir), viewIn), 1.5);
            float shallowness = saturate(1 + viewIn.y / sqrt(1 - 1 / (WATER_IOR * WATER_IOR)));
            float glow = crest * shallowness * phase * _SubsurfaceStrength * 40;
            fogLight += _DepthTint.rgb * light.sun * (light.sunLit * saturate(light.dir.y * 10) * glow);
        }

        // Reflections and the sun
        float NdotV = saturate(dot(p.reflectNormal, viewDir));
        float3 reflDir = reflect(-viewDir, p.reflectNormal);
        float3 fresnel = GetFresnel(NdotV, m.roughness, f0) * GetReflectionBounce(reflDir, up);
        reflDir -= 2 * min(dot(reflDir, up), 0) * up;
        float reflOcclusion = 1, highlightOcclusion = 1;
        #if defined(LIGHTMAP_ON)
            [branch]
            if (_SpecularOcclusionToggle == 1 && WATER_PRO_LIGHTMAPPED)
                GetSpecularOcclusion(lightmapLight, lightmapUV, reflOcclusion, highlightOcclusion);
        #elif defined(WATER_SCREEN_SHADOWS) && defined(_OPAQUE_MODE_ON)
            [branch]
            if (_SpecularOcclusionToggle == 1 && SHADOWS_SCREEN)
                reflOcclusion = highlightOcclusion = lerp(1, GetSunShadow(i.worldPos, GetDepthTextureUV(baseUV)), 0.9 * _SpecularOcclusionStrength);
        #endif
        float3 sun = GetSunHighlight(light, normal, viewDir, specRoughBRDF, f0) * highlightOcclusion;
        #if defined(LIGHTMAP_ON) && defined(BAKERY_LMSPEC)
            sun += lightmapHighlight * (reflOcclusion * _BakeryLMSpecStrength);
        #endif
        float3 reflection = 0;
        [branch]
        if (_ReflectionsToggle == 1){
            #if defined(_REFLECTIONS_MANUAL_ON)
                reflection = SampleReflectionCubemap(reflDir, probeRoughness);
            #elif defined(_REFLECTIONS_MIRROR_ON)
                reflection = SampleMirrorReflection(i.reflUV, normal, m.roughness);
            #else
                reflection = SampleReflectionProbes(i.worldPos, reflDir, probeRoughness);
            #endif
            reflection *= reflOcclusion * _ReflStrength;
            #if defined(_SCREENSPACE_REFLECTIONS_ON)
                // The rays bounce off the flat surface first (reflDir), so ripples facing away don't trace into the floor
                [branch]
                if ((_VRSSR == 1 || IsNotVR()) && _SSRStrength > 0 && _DepthEffectsToggle == 1){
                    float4 ssr = GetSSR(i.worldPos, reflDir, normal, m.roughness, i.pos.xy, _SSRSteps, _EdgeFadeSSR);
                    ssr.a *= smoothstep(0.7, 1, 1 - foam.cover);
                    if (_EdgeFadeSSR == 0)
                        ssr.a = ssr.a > 0 ? 1 : 0;
                    reflection = lerp(reflection, ssr.rgb * max(1, _SSRStrength), ssr.a * saturate(_SSRStrength));
                    sun *= 1 - ssr.a * saturate(_SSRStrength);
                }
            #endif
            reflection *= _ReflTint.rgb;
        }
        #if defined(_LIGHTVOLUMES_ON)
            [branch]
            if (_LightVolumesActive == 1 && _LightVolumeSpecularity != 0){
                #if defined(_LIGHTVOLUMES_PERLIGHT_ON) || defined(LIGHTMAP_ON)
                    sun += lvSpecular * _LightVolumeSpecularityStrength;
                #else
                    sun += LightVolumeSpecularDominant(f0, 1 - m.roughness, normal, viewDir, lvL0, lvL1r, lvL1g, lvL1b) * _LightVolumeSpecularityStrength;
                #endif
            }
        #endif
        #if defined(LTCGI)
            [branch]
            if (_LTCGIStrength > 0)
                reflection += GetLTCGIReflection(i.worldPos, normal, viewDir, m.roughness) * lerp(1, reflOcclusion, _LTCGISpecularOcclusion);
        #endif
        #if defined(_AREALIT_ON)
            [branch]
            if (_AreaLitStrength > 0){
                float3 areaSpecular;
                GetAreaLitLight(i.worldPos, normal, viewDir, specRoughBRDF, i.pos.xy, uv, areaDiffuse, areaSpecular);
                reflection += areaSpecular * lerp(1, reflOcclusion, _AreaLitSpecularOcclusion);
            }
        #endif

        // A metal lets nothing through
        float3 transmitted = (1 - fresnel) * (1 - m.metallic) * m.baseColor * (1 - foam.cover);
        throughShare = transmitted * absorption * visibility;
        col = grab * throughShare + fogLight * transmitted + reflection * fresnel + sun;
        #if defined(WATER_MOBILE)
            // The absorption pass already took the fog's and absorption's colored share off what's behind
            if (HasMobileAbsorption())
                throughShare = transmitted;
        #endif
    }
    else {
        // From below: Snell's window, and outside it the surface mirrors the lit depths
        float3 n = -normal;
        [branch]
        if (_SnellsWindow == 1){
            // A steeper copy of the ripples pokes holes in the mirror, as today
            float2 tilt = GetBumpTilt(detail.xy);
            float3 rippleNormal = -normalize(normal + 2 * (tilt.x * tangent + tilt.y * binormal));
            float windowSoftness = 0.03 + fwidth(GetSnellsWindowSinT2(viewDir, n));
            float rippleSoftness = 0.03 + fwidth(GetSnellsWindowSinT2(viewDir, rippleNormal));
            float3 windowDir, rippleDir;
            float windowBlur, rippleBlur;
            float reflected = GetSnellsWindow(viewDir, n, windowSoftness, windowDir, windowBlur);
            float rippleReflected = GetSnellsWindow(viewDir, rippleNormal, rippleSoftness, rippleDir, rippleBlur);
            windowDir = normalize(lerp(windowDir, rippleDir, reflected));
            windowBlur = lerp(windowBlur, rippleBlur, reflected);
            reflected = min(min(reflected, rippleReflected), 1 - GetSnellsWindowLeak(viewDir, n));

            // Inside the window: the probe, or the grab where the bent view leaves the screen
            float windowRoughness = lerp(m.roughness, max(m.roughness, 0.6), windowBlur);
            float3 window = SampleSurroundings(i.worldPos, windowDir, windowRoughness);
            #if defined(WATER_SCREEN_READS)
                float4 windowGrabPos = MOCHIE_GRAB_SCREEN_POS(UnityWorldToClipPos(i.worldPos + windowDir * 1000));
                float2 windowUV = windowGrabPos.xy / max(windowGrabPos.w, 0.00001);
                float2 windowEyeUV = ScreenUVToEyeUV(windowUV);
                float2 windowEdgeFade = saturate(min(windowEyeUV, 1 - windowEyeUV) * 10);
                float onScreen = windowGrabPos.w > 0 ? windowEdgeFade.x * windowEdgeFade.y * (1 - windowBlur) : 0;
                // The sun only shows through the window where it sees the sky
                float windowSky = 1;
                [branch]
                if (onScreen > 0){
                    window = lerp(window, MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_GrabTexture, windowUV).rgb, onScreen);
                    [branch]
                    if (_DepthEffectsToggle == 1)
                        windowSky = lerp(1, 1.0 / GetInvBackgroundDepth(i, windowUV) > _ProjectionParams.z * 0.99, onScreen);
                }
            #else
                float windowSky = 1;
            #endif

            float3 mirror = GetSnellsWindowMirror(_DepthTint.rgb, viewDir, n, -up) * GetFogLightSeen(light, 1, 1, 1);
            col = lerp(window * m.baseColor * _SnellsWindowBrightness, mirror, reflected);

            // The sun through the window, spread by the ripples' refraction and held down like glare
            float spread = specRoughBRDF * (WATER_IOR * saturate(dot(n, viewDir)) / max(-dot(windowDir, n), 0.01) - 1);
            float width2 = SUN_RADIUS * SUN_RADIUS + spread * spread;
            float angle2 = max(2 - 2 * dot(windowDir, light.dir), 0);
            float glow = light.dir.y > 0 ? exp(-angle2 / (2 * width2)) / (2 * width2) : 0;
            float3 windowSun = light.sun * min(glow, 1000 / max(max(light.sun.r, light.sun.g), max(light.sun.b, 1e-4))) * (_SpecularToggle * _SpecStrength) * _SpecTint.rgb;
            col += LimitGlare(windowSun, light.sun) * ((1 - reflected) * _SnellsWindowBrightness * windowSky);
        }
        else {
            #if defined(WATER_SCREEN_READS)
                col = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_GrabTexture, baseUV).rgb * m.baseColor;
            #elif defined(_OPAQUE_MODE_ON)
                col = SampleSurroundings(i.worldPos, -viewDir, m.roughness) * m.baseColor;
            #else
                throughShare = m.baseColor * (1 - foam.cover);
            #endif
        }
        col *= 1 - foam.cover;
    }

    [branch]
    if (foam.cover > 0){
        float2 foamTilt = GetBumpTilt(foam.normal.xy);
        float3 foamNormal = normalize(foamTilt.x * tangent + foamTilt.y * binormal + foam.normal.z * normal);
        foamNormal = isFrontFace ? foamNormal : -foamNormal;
        float3 foamLocal = lvL0 + float3(dot(lvL1r, foamNormal), dot(lvL1g, foamNormal), dot(lvL1b, foamNormal));
        float3 foamLight = GetFoamLight(light, foamNormal, 1, 1, float4(foamLocal, localShare)) + areaDiffuse;
        // From below, the light on the foam's top scatters through it where it's thin
        [branch]
        if (!isFrontFace){
            float3 topLocal = lvL0 - float3(dot(lvL1r, foamNormal), dot(lvL1g, foamNormal), dot(lvL1b, foamNormal));
            foamLight += GetFoamLight(light, -foamNormal, 1, 1, float4(topLocal, localShare)) * GetFoamTransmission(foam.thickness);
        }
        col += foam.albedo * foamLight * foam.cover;
    }
    [branch]
    if (IsEmissionOn())
        col += GetEmission(uv, detail.xy, flowing, flow);
    WATER_PRO_DECAL_LIGHT(col, throughShare, p, GetDrawFrame(i).w, isFrontFace, light, viewDir, 1, 1, lvL0, lvL1r, lvL1g, lvL1b, localShare)

    // From inside the water, the water between the camera and the surface, in the light over the viewer like the underwater pass
    UnderwaterView view = (UnderwaterView)0;
    view.transmittance = 1;
    [branch]
    if (!isFrontFace && IsUnderwaterOn()){
        float viewDist = distance(_WorldSpaceCameraPos, i.worldPos);
        WaterLight viewLight = GetViewerLight(GetDrawLight(i), i.vertexValues.y);
        float3 viewShafts = GetUnderwaterShafts(_WorldSpaceCameraPos, -viewDir, viewDist, viewLight.dir);
        view = GetUnderwaterView(viewLight, GetDrawWaves(i), -viewDir, viewDist, i.vertexValues.y - _WorldSpaceCameraPos.y, 0, GetDrawAbsorption(i).rgb, viewShafts, GetWaterLightDir(viewLight.dir, normal));
        col = col * view.transmittance + view.light;
    }

    // Below full opacity, and where the edge fade thins it, the water fades to what's straight behind it
    float fade = m.opacity;
    if (_EdgeFadeToggle == 1 && isFrontFace)
        fade *= GetEdgeFade(backEyeDepth - i.uvGrab.w);
    // From inside the water the view to the surface is all water, so Unity's fog stays off it
    bool airFog = isFrontFace || !IsUnderwaterOn();
    #if defined(_OPAQUE_MODE_ON)
        if (airFog){
            UNITY_APPLY_FOG(i.fogCoord, col);
        }
        #if !defined(WATER_MOBILE)
            [branch]
            if (_VisualizeFlowmap == 1)
                col = SampleFlowMap(i);
        #endif
        return float4(col, 1);
    #elif defined(WATER_MOBILE)
        // Premultiplied: what's behind shows through by the grey average of the surface's share
        float alpha = (1 - dot(throughShare, 1.0 / 3)) * fade;
        col *= fade;
        if (airFog){
            UNITY_APPLY_FOG_COLOR(i.fogCoord, col, unity_FogColor * alpha);
        }
        return float4(col, alpha);
    #endif
    float3 plain = 0;
    [branch]
    if (fade < 1){
        plain = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_GrabTexture, baseUV).rgb * view.transmittance + view.light;
        col = lerp(plain, col, fade);
    }

    // Unity's fog covers the water's own light; what's seen through it already has its own
    float3 fogFactor = 1;
    if (airFog){
        UNITY_APPLY_FOG_COLOR(i.fogCoord, fogFactor, float4(0, 0, 0, 0));
    }
    float3 seenShare = throughShare * fade;
    float3 seenThrough = grab * seenShare + plain * (1 - fade);
    col = (col - seenThrough) * fogFactor + seenThrough + (1 - fogFactor) * unity_FogColor.rgb * (1 - seenShare - (1 - fade));
    [branch]
    if (_VisualizeFlowmap == 1)
        col = SampleFlowMap(i);
    return float4(col, 1);
}

#if defined(UNITY_PASS_FORWARDADD)
#if defined(WATER_MOBILE)
// Coarse derivatives can't see the whole quad, so the light's reach is widened by a few pixels instead
bool IsQuadNearLight(float3 worldPos){
    #if defined(DIRECTIONAL_COOKIE)
        return true;
    #else
        float3 lightCoord = mul(unity_WorldToLight, float4(worldPos, 1)).xyz;
        float reach = 1 + 2 * (length(ddx(lightCoord)) + length(ddy(lightCoord)));
        #if defined(WATER_RUNTIME_LIGHT_TYPE)
            if (!IsLocalLight())
                return true;
        #endif
        return length(lightCoord) < reach;
    #endif
}
#else
// True for a whole 2x2 quad when any of its pixels wants it, so gradients inside the branch stay valid
bool GetQuadAny(bool want){
    float any = want ? 1 : 0;
    any = max(any, abs(ddx_fine(any)));
    any = max(any, abs(ddy_fine(any)));
    return any > 0.5;
}
#endif

// Extra lights: their highlight on the water and their diffuse light on the foam
float4 fragAdd (v2f i, bool isFrontFace : SV_IsFrontFace) : SV_Target {

    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    #if defined(NETWORK_TIME_INTERPOLATED)
        SetNetworkTime(i.networkTime);
    #endif

    float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
    #if defined(WATER_RUNTIME_LIGHT_TYPE)
        fixed atten = GetLightAttenuation(i.worldPos);
    #else
        UNITY_LIGHT_ATTENUATION(atten, i, i.worldPos);
    #endif
    WaterLight light = (WaterLight)0;
    light.sun = _LightColor0.rgb * atten;
    light.dir = normalize(UnityWorldSpaceLightDir(i.worldPos));
    light.disc = float2(GetDrawAbsorption(i).w, GetDrawLight(i).disc.y);
    // What the light can add is known before the surface: the highlight and the foam's light need it to reach this point, the
    // glow needs the view through the water to pass within its range, and from inside the water the fog can hide the surface.
    // The surface is only built where one of them can be more than 0, for whole quads so its gradients stay valid
    float shown = 1;
    [branch]
    if (!isFrontFace && IsUnderwaterOn())
        shown = dot(GetUnderwaterTransmittance(distance(_WorldSpaceCameraPos, i.worldPos), 0, GetDrawAbsorption(i).rgb), 1);
    bool lit = atten > 0 && shown > 0;
    bool glows = false;
    #if defined(WATER_SCREEN_READS)
        float2 glowSpan = 0;
        [branch]
        if (isFrontFace && GetFogAmount() > 0){
            float2 baseUV = i.uvGrab.xy / i.uvGrab.w;
            float backEyeDepth = 1.0 / GetInvBackgroundDepth(i, !IsInMirror() ? AlignWithDepthTexel(baseUV) : baseUV);
            // Along the view as it's drawn, so the glow sits on the lamp
            float waterPath = distance(_WorldSpaceCameraPos, i.worldPos) * max(backEyeDepth / i.uvGrab.w - 1, 0);
            glowSpan = GetLocalLightSpan(i.worldPos, -viewDir, waterPath);
            glows = glowSpan.y > glowSpan.x;
        }
    #endif
    #if defined(WATER_MOBILE)
        bool shade = IsQuadNearLight(i.worldPos);
    #else
        bool shade = GetQuadAny(lit || glows);
    #endif
    float3 col = 0;
    [branch]
    if (shade){
        WaterPixel p = GetWaterPixel(i, isFrontFace);
        float3 normal = isFrontFace ? p.normal : -p.normal;
        col = GetSunHighlight(light, normal, viewDir, p.specRoughBRDF, p.f0);
        [branch]
        if (p.foam.cover > 0){
            float2 foamTilt = GetBumpTilt(p.foam.normal.xy);
            float3 foamNormal = normalize(foamTilt.x * p.tangent + foamTilt.y * p.binormal + p.foam.normal.z * p.normal);
            foamNormal = isFrontFace ? foamNormal : -foamNormal;
            float reach = isFrontFace ? saturate(dot(foamNormal, light.dir)) : saturate(dot(foamNormal, light.dir)) + saturate(-dot(foamNormal, light.dir)) * GetFoamTransmission(p.foam.thickness);
            col += p.foam.albedo * light.sun * (reach * p.foam.cover);
        }
        // The light's glow in the water seen through the surface, straight down to what's behind it
        #if defined(WATER_SCREEN_READS)
            [branch]
            if (glows){
                float3 fresnel = GetFresnel(saturate(dot(p.normal, viewDir)), p.m.roughness, p.f0) * GetReflectionBounce(reflect(-viewDir, p.normal), p.up);
                float3 transmitted = (1 - fresnel) * (1 - p.m.metallic) * p.m.baseColor * (1 - p.foam.cover);
                col += transmitted * _DepthTint.rgb * GetLocalFogLightSpan(i.worldPos, -viewDir, glowSpan, i.worldPos.y) * GetFogAmount();
            }
        #endif
        WATER_PRO_DECAL_ADD_LIGHT(col, p, GetDrawFrame(i).w, isFrontFace, light)
        float fade = p.m.opacity;
        if (_EdgeFadeToggle == 1 && isFrontFace)
            fade *= GetEdgeFade(p.backEyeDepth - i.uvGrab.w);
        col *= fade;
    }
    // From inside the water, the water between the camera and the surface, and the light's glow in it
    [branch]
    if (!isFrontFace && IsUnderwaterOn()){
        float viewDist = distance(_WorldSpaceCameraPos, i.worldPos);
        col *= GetUnderwaterTransmittance(viewDist, 0, GetDrawAbsorption(i).rgb);
        col += _DepthTint.rgb * GetLocalFogLight(_WorldSpaceCameraPos, -viewDir, viewDist, i.vertexValues.y) * GetFogAmount();
    }
    if (isFrontFace || !IsUnderwaterOn()){
        UNITY_APPLY_FOG_COLOR(i.fogCoord, col, float4(0, 0, 0, 0));
    }
    return float4(col, 0);
}
#endif

#if defined(WATER_META_PASS)
// Lightmap bakes: the base color, with the water's color and the emission as emission
float _FogContribution;

v2f vertMeta (appdata v){
    v2f o = vert(v);
    if (v.marker.w < 1.5)
        o.pos = UnityMetaVertexPosition(v.vertex, v.uv1, v.uv2, unity_LightmapST, unity_DynamicLightmapST);
    return o;
}

float4 fragMeta (v2f i) : SV_Target {
    float2 uv = GetTextureUV(i);
    UnityMetaInput o = (UnityMetaInput)0;
    o.Albedo = GetSurfaceMaterial(uv, 0, false, (WaterFlow)0).baseColor;
    o.Emission = _DepthTint.rgb * (_FogContribution * GetFogAmount());
    [branch]
    if (_EmissionToggle == 1)
        o.Emission += GetEmission(uv, 0, false, (WaterFlow)0);
    return UnityMetaFragment(o);
}
#endif

#endif // WATER_FRAG_INCLUDED
