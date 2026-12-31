#ifndef WATER_UNDERWATER_INCLUDED
#define WATER_UNDERWATER_INCLUDED

// The view from inside the water, in one pass: the underwater mesh's marker cube put around the camera covers the screen where the
// near plane is under the surface. What's seen through the water gets its fog and absorption, the sun's glow and the sky's haze,
// and the caustics. The surface's underside draws over it with the same view of the water up to itself

#if defined(WATER_DOF_PASS)
    MOCHIE_DECLARE_TEX2D_SCREENSPACE(_UnderwaterGrab);
    float _DoFToggle, _BlurStr, _BlurSamples, _Radius, _Fade, _BlurDepthAware;
    #include "Packages/com.mochie.shaders/Common/Blur.cginc"
#endif

// The surface's height over the camera. The waterline stencil says where the camera's view is in the water
float GetSurfaceHeightOverCamera(GerstnerWaves waves, float restHeight){
    float3 eyePos = _WorldSpaceCameraPos;
    float3 eyeObject = mul(unity_WorldToObject, float4(eyePos, 1)).xyz;
    float heightScale = IsWorldSpace() ? 1 : unity_ObjectToWorld._m11;
    return restHeight + GetWaterSurfaceHeight(waves, GetRestPos(eyeObject, eyePos), WATER_PRO_VERTEX_LOD) * heightScale;
}

// The water map's heights, on water at several heights like a river's steps or a pool under a waterfall: the lowest and highest
// rest surface over each texel, in world space. The camera takes the lowest unless it's above that surface's waves, so the
// water it's in is the surface right over it
Texture2D _WaterMapHeights;
float4 _WaterMapHeightsUV;
SamplerState water_heights_point_clamp_sampler;

float GetLocalRestHeight(float3 eyePos, float restHeight, float waveHeight){
    float2 uv = eyePos.xz * _WaterMapHeightsUV.xy + _WaterMapHeightsUV.zw;
    [branch]
    if (_WaterMapHeightsUV.x > 0 && all(saturate(uv) == uv)){
        float2 heights = _WaterMapHeights.SampleLevel(water_heights_point_clamp_sampler, uv, 0).xy;
        restHeight = eyePos.y > heights.x + waveHeight + 0.02 ? heights.y : heights.x;
    }
    return restHeight;
}

// Only the marker cube draws, and only while the camera's in the water
v2f vertUnderwater (appdata v){
    v2f o = (v2f)0;
    bool draw = v.marker.w > 1.5 && IsUnderwaterOn() && !IsInMirror();
    #if defined(WATER_DOF_PASS)
        draw = draw && _DoFToggle == 1;
    #endif
    [branch]
    if (draw){
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        GerstnerWaves waves = GetGerstnerWaves();
        float waveHeight = GetWorldWaveHeight(waves);
        float restHeight = GetLocalRestHeight(_WorldSpaceCameraPos, mul(unity_ObjectToWorld, float4(v.surfaceCenter.yzw, 1)).y, waveHeight);
        // Over the highest the waves reach, the waterline marks nothing, so the cube doesn't draw
        if (_WorldSpaceCameraPos.y > restHeight + waveHeight + GetNearPlaneReach() + 1)
            return o;
        o.worldPos = mul(unity_CameraToWorld, float4(v.marker.xyz * float3(1.4, 1, 1), 1)).xyz;
        o.pos = UnityWorldToClipPos(o.worldPos);
        o.uvGrab = ComputeGrabScreenPos(o.pos);
        o.rest = float4(GetSurfaceHeightOverCamera(waves, restHeight), 0, 0, 0);
        o.vertexValues = float2(0, restHeight);
        #if defined(NETWORK_TIME_INTERPOLATED)
            o.networkTime = GetTime().y;
        #endif
        SetDrawValues(o, waves);
        WaterLight light = GetViewerLight(GetDrawLight(o), restHeight);
        #if !defined(WATER_DRAW_VALUES_PER_PIXEL)
            o.lightSun = float4(light.sun, light.sunLit);
            o.lightSky = float4(light.sky, light.sunShare);
        #endif
    }
    return o;
}

float GetSurfaceHeightAt(GerstnerWaves waves, float3 position, float restHeight){
    float3 objectPos = mul(unity_WorldToObject, float4(position, 1)).xyz;
    float heightScale = IsWorldSpace() ? 1 : unity_ObjectToWorld._m11;
    return restHeight + GetWaterSurfaceHeight(waves, GetRestPos(objectPos, position), 0) * heightScale;
}

// Where a view rising toward the surface meets it from below: regula falsi on the height query, between where the lowest and
// highest waves would put it. Past maxDistance the view doesn't leave the water
#define UNDERWATER_EXIT_STEPS 4
float GetUnderwaterExit(GerstnerWaves waves, float3 start, float3 dir, float restHeight, float waveHeight, float maxDistance){
    float exitDistance = 1e30;
    [branch]
    if (dir.y > 1e-4){
        float t0 = max((restHeight - waveHeight - start.y) / dir.y, 0);
        float t1 = (restHeight + waveHeight - start.y) / dir.y;
        [branch]
        if (t0 < maxDistance){
            // The two ends are the loop's first two steps, so the shader holds one copy of the waves (compile time). Where the
            // lower end is already out of the water, the view leaves there
            float f0 = 0, f1 = 0;
            [loop]
            for (int n = -2; n < UNDERWATER_EXIT_STEPS; n++){
                float t = n == -2 ? t0 : n == -1 ? t1 : t0 + (t1 - t0) * f0 / min(f0 - f1, -1e-5);
                float f = start.y + dir.y * t - GetSurfaceHeightAt(waves, start + dir * t, restHeight);
                if (n == -2){
                    f0 = f;
                    if (f >= 0)
                        break;
                }
                else if (n == -1)
                    f1 = f;
                else if (f < 0){
                    t0 = t;
                    f0 = f;
                }
                else {
                    t1 = t;
                    f1 = f;
                }
            }
            exitDistance = f0 < 0 ? t0 + (t1 - t0) * f0 / min(f0 - f1, -1e-5) : t0;
        }
    }
    return exitDistance;
}

#if defined(_CAUSTICS_ON)
// There's no surface pixel here to take texture coordinates from, so the caustics map world xz to them
SurfaceUVFrame GetUnderwaterUVFrame(float restHeight){
    SurfaceUVFrame f;
    f.xz = 0;
    f.uvPerMeter = GetSurfaceUVPerMeter(restHeight, f.uv);
    f.uvScale = sqrt(abs(determinant(f.uvPerMeter)));
    return f;
}
#endif

float4 fragUnderwater (v2f i) : SV_Target {

    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    #if defined(NETWORK_TIME_INTERPOLATED)
        SetNetworkTime(i.networkTime);
    #endif

    float2 screenUV = i.uvGrab.xy / i.uvGrab.w;
    float3 col = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_GrabTexture, screenUV).rgb;
    float2 seenDepthUV = GetDepthTextureUV(screenUV);
    float seenEyeDepth = LinearEyeDepth(MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_CameraDepthTexture, seenDepthUV).r);
    float3 ray = i.worldPos - _WorldSpaceCameraPos;
    float3 seenRay = ray / dot(ray, -UNITY_MATRIX_V[2].xyz);
    float3 seenPos = _WorldSpaceCameraPos + seenRay * seenEyeDepth;
    float rayLength = length(seenRay);
    float dist = seenEyeDepth * rayLength;
    float3 dir = seenRay / rayLength;

    // The surface draws where it's nearer than the scene (the stencil leaves those pixels to it), so a view here only leaves the
    // water where no surface is drawn: past the mesh's edge, or with its underside culled or blended
    float restHeight = i.vertexValues.y;
    WaterLight light = GetDrawLight(i);
    GerstnerWaves waves = GetDrawWaves(i);
    float exitDistance = GetUnderwaterExit(waves, _WorldSpaceCameraPos, dir, restHeight, GetWorldWaveHeight(waves), min(dist, 8 * max(_FogDistance, 0.001)));
    bool seenInWater = dist < exitDistance;
    float path = min(dist, exitDistance);
    float seenDepth = seenInWater ? max(restHeight - seenPos.y, 0) : 0;

    float3 shafts = GetUnderwaterShafts(_WorldSpaceCameraPos, dir, path, light.dir);
    UnderwaterView view = GetUnderwaterView(light, waves, dir, path, restHeight - _WorldSpaceCameraPos.y, seenDepth, GetDrawAbsorption(i).rgb, shafts, GetWaterLightDir(light.dir));

    #if defined(_CAUSTICS_ON)
        // Skipped where the fog and absorption hide what's seen
        [branch]
        if (seenInWater && dot(view.transmittance, 1) > 0.0006){
            float2 texel = abs(_CameraDepthTexture_TexelSize.xy);
            float2 depthTexel = GetDepthTextureUV(texel) - GetDepthTextureUV(0);
            float2 zbParams = _ZBufferParams.zw;
            float3 seenTangentX = GetSeenTangent(seenDepthUV, float2(depthTexel.x, 0), seenRay, GetScreenRayOffset(float2(1, 0)) * texel.x, seenEyeDepth, zbParams, 0);
            float3 seenTangentY = GetSeenTangent(seenDepthUV, float2(0, depthTexel.y), seenRay, GetScreenRayOffset(float2(0, 1)) * texel.y, seenEyeDepth, zbParams, 0);
            float3 floorNormal = FaceCamera(cross(seenTangentY, seenTangentX), seenPos);
            [branch]
            if (dot(floorNormal, GetWaterLightDir(light.dir)) < 0.35)
                floorNormal = GetSmoothNormal(GetDepthNormalFrame(seenPos, seenDepthUV, seenTangentX, seenTangentY));
            float pixelAngle = 2 / (unity_CameraProjection._m11 * _ScreenParams.y);
            col *= GetFloorCaustics(seenPos, floorNormal, restHeight, light, waves, GetUnderwaterUVFrame(restHeight), dist * pixelAngle, _Color.rgb);
        }
    #endif

    // Dithered, so the fog's smooth gradients don't band
    return float4(DitherTo8Bit(col * view.transmittance + view.light, i.pos.xy), 1);
}

#if defined(WATER_DOF_PASS)
// The depth texture's uv from a grab uv
float4 GetDepthST(){
    float4 st = float4(1, 1, 0, 0);
    #if UNITY_UV_STARTS_AT_TOP
        if (_CameraDepthTexture_TexelSize.y < 0)
            st.yw = float2(-1, 1);
    #endif
    st.yw = float2(-_ProjectionParams.x * st.y, _ProjectionParams.x * (0.5 - st.w) + 0.5);
    return st;
}

// Depth of field: past the Vision Radius what's seen blurs, fading in over Fade, the surface's underside too. Where the fog hides
// everything there's nothing to blur
float4 fragDepthOfField (v2f i) : SV_Target {

    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

    float2 screenUV = i.uvGrab.xy / i.uvGrab.w;
    float3 col = MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_UnderwaterGrab, screenUV).rgb;
    float seenEyeDepth = LinearEyeDepth(MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_CameraDepthTexture, GetDepthTextureUV(screenUV)).r);
    float3 ray = i.worldPos - _WorldSpaceCameraPos;
    float3 seenRay = ray / dot(ray, -UNITY_MATRIX_V[2].xyz);
    float3 seenPos = _WorldSpaceCameraPos + seenRay * seenEyeDepth;
    float rayLength = length(seenRay);
    float3 dir = seenRay / rayLength;
    float exitDistance = dir.y > 0 ? max(i.rest.x - _WorldSpaceCameraPos.y, 0) / dir.y : 1e30;
    float path = min(seenEyeDepth * rayLength, exitDistance);
    float focus = 1 - smoothstep(_Radius, _Radius - max(_Fade, 0.001), path);
    float shows = dot(GetUnderwaterTransmittance(path, 0, GetDrawAbsorption(i).rgb), 1.0 / 3);
    [branch]
    if (BlurQuadAny(focus > 0 && shows > 0.002)){
        float2 radius = GetBlurRadiusScreen(_BlurStr * focus * 0.01);
        [branch]
        if (_BlurDepthAware == 1){
            BlurDepth blurDepth = InitBlurDepthFocus(seenPos, seenEyeDepth, unity_CameraToWorld._m03_m13_m23, _WorldSpaceCameraPos, _Radius, _Fade, 0.02 * seenEyeDepth, exitDistance);
            blurDepth.depthST = GetDepthST();
            col = MOCHIE_BLUR_SCREENSPACE_DEPTH(_UnderwaterGrab, screenUV, radius, _BlurSamples, i.pos.xy, blurDepth);
        }
        else col = MOCHIE_BLUR_SCREENSPACE(_UnderwaterGrab, screenUV, radius, _BlurSamples, i.pos.xy);
    }
    return float4(DitherTo8Bit(col, i.pos.xy), 1);
}
#endif

#if defined(UNITY_PASS_FORWARDADD)
// Each extra light's glow in the water along the view, where the surface doesn't draw its own
float4 fragUnderwaterAdd (v2f i) : SV_Target {

    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    #if defined(NETWORK_TIME_INTERPOLATED)
        SetNetworkTime(i.networkTime);
    #endif

    float2 screenUV = i.uvGrab.xy / i.uvGrab.w;
    float seenEyeDepth = LinearEyeDepth(MOCHIE_SAMPLE_TEX2D_SCREENSPACE(_CameraDepthTexture, GetDepthTextureUV(screenUV)).r);
    float3 ray = i.worldPos - _WorldSpaceCameraPos;
    float3 seenRay = ray / dot(ray, -UNITY_MATRIX_V[2].xyz);
    float rayLength = length(seenRay);
    float3 dir = seenRay / rayLength;
    float dist = seenEyeDepth * rayLength;
    float restHeight = i.vertexValues.y;
    GerstnerWaves waves = GetDrawWaves(i);
    // Past the light's reach along the view there's nothing to add, and where its reach ends before the lowest the waves go,
    // the view leaves the water after it, so the exit search can't change anything
    float2 span = GetLocalLightSpan(_WorldSpaceCameraPos, dir, dist);
    [branch]
    if (span.y <= span.x)
        return 0;
    float waveHeight = GetWorldWaveHeight(waves);
    bool search = true;
    if (IsLocalLight())
        search = span.y > (dir.y > 1e-4 ? max((restHeight - waveHeight - _WorldSpaceCameraPos.y) / dir.y, 0) : 1e30);
    float path = dist;
    [branch]
    if (search)
        path = min(dist, GetUnderwaterExit(waves, _WorldSpaceCameraPos, dir, restHeight, waveHeight, min(dist, 8 * max(_FogDistance, 0.001))));
    float3 local = GetLocalFogLightSpan(_WorldSpaceCameraPos, dir, float2(span.x, min(span.y, path)), restHeight);
    return float4(_DepthTint.rgb * local * GetFogAmount(), 0);
}
#endif

#endif // WATER_UNDERWATER_INCLUDED
