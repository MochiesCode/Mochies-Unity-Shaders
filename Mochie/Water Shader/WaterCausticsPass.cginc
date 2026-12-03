#ifndef WATER_CAUSTICS_PASS_INCLUDED
#define WATER_CAUSTICS_PASS_INCLUDED

// Caustics draw in their own pass before the water's grab, onto what's seen straight through the surface, so the surface pass
// doesn't carry their registers and its refraction moves them with the floor

// On the rest surface: the caustics only need where the light comes in and what's behind each pixel, not the waves' shape
v2f vertCaustics (appdata v){
    v2f o = (v2f)0;
    #if defined(_CAUSTICS_ON) && !defined(_OPAQUE_MODE_ON)
        // Caustics are a depth effect
        [branch]
        if (_DepthEffectsToggle == 0)
            return o;
        UNITY_SETUP_INSTANCE_ID(v);
        UNITY_TRANSFER_INSTANCE_ID(v, o);
        UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
        WATER_PRO_OCEAN(v)
        o.worldPos = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
        o.rest = float4(GetRestPos(v.vertex.xyz, o.worldPos), v.uv);
        // Under the rest surface, with the waves' troughs below it, the camera sees the surface from above but the rest surface
        // from below, so the pass draws a plane just under the camera instead. x is how far it moved down
        float3 up = GetSurfaceFrame().xyz;
        o.vertexValues.x = max(dot(o.worldPos - _WorldSpaceCameraPos, up) + GetNearPlaneReach() + 0.01, 0);
        o.worldPos -= up * o.vertexValues.x;
        o.pos = UnityWorldToClipPos(o.worldPos);
        o.uvGrab = ComputeGrabScreenPos(o.pos);
        #if defined(NETWORK_TIME_INTERPOLATED)
            o.networkTime = GetTime().y;
        #endif
        SetDrawValues(o, GetGerstnerWaves());
        if (v.marker.w > 1.5)
            o.pos = 0;
    #endif
    // Without caustics every vertex lands on one point, so nothing draws
    return o;
}

#if defined(_CAUSTICS_ON)
// Texture coordinates around the pixel per meter of world xz, so the caustics read the normal maps where the light came in
SurfaceUVFrame GetSurfaceUVFrame(v2f i){
    SurfaceUVFrame f;
    f.xz = i.worldPos.xz;
    if (IsWorldSpace()){
        float scale = abs(_GlobalTexCoordScaleWorld);
        f.uv = -f.xz * scale;
        f.uvPerMeter = float2x2(-scale, 0, 0, -scale);
        f.uvScale = scale;
    }
    else {
        f.uv = i.rest.zw * abs(_GlobalTexCoordScaleUV);
        float2 worldX = ddx(i.worldPos.xz);
        float2 worldY = ddy(i.worldPos.xz);
        float det = worldX.x * worldY.y - worldY.x * worldX.y;
        float2x2 metersToScreen = float2x2(worldY.y, -worldY.x, -worldX.y, worldX.x) / (abs(det) > 1e-12 ? det : 1e-12);
        float2 uvX = ddx(f.uv);
        float2 uvY = ddy(f.uv);
        f.uvPerMeter = mul(float2x2(uvX.x, uvY.x, uvX.y, uvY.y), metersToScreen);
        f.uvScale = sqrt(abs(determinant(f.uvPerMeter)));
    }
    return f;
}
#endif

float4 fragCaustics (v2f i, bool isFrontFace : SV_IsFrontFace) : SV_Target {

    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    #if defined(NETWORK_TIME_INTERPOLATED)
        SetNetworkTime(i.networkTime);
    #endif

    float3 caustics = 1;
    #if defined(_CAUSTICS_ON)
        SurfaceUVFrame uvFrame = GetSurfaceUVFrame(i);
        float2 screenUV = i.uvGrab.xy / i.uvGrab.w;
        float seenEyeDepth = 1.0 / GetInvBackgroundDepth(i, screenUV);
        [branch]
        if (isFrontFace && seenEyeDepth > i.uvGrab.w){
            float3 up = GetDrawFrame(i).xyz;
            float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
            float3 seenRay = (i.worldPos - _WorldSpaceCameraPos) / i.uvGrab.w;
            float3 seenPos = _WorldSpaceCameraPos + seenRay * seenEyeDepth;
            float3 restPos = i.worldPos + up * i.vertexValues.x;
            float seenDepth = max(dot(restPos - seenPos, up), 0);
            float waterPath = seenDepth / max(-dot(GetWaterViewDir(viewDir, up), up), 0.05);
            // The surface's Edge Fade shows what's straight behind it, which already has the caustics, so they take the fade here.
            // On the rest surface the water's thickness reaches 0 where the caustics end, so they don't stop at a hard line
            float edgeFade = _EdgeFadeToggle == 1 ? GetEdgeFade(seenEyeDepth - i.uvGrab.w) : 1;
            // Faded on what faces away from the bent sunlight, and skipped where the fog hides the floor
            [branch]
            if (edgeFade > 0 && lerp(1, GetFogVisibility(waterPath), GetFogAmount()) > 0.0002){
                WaterLight light = GetDrawLight(i);
                float2 texel = abs(_CameraDepthTexture_TexelSize.xy);
                float2 seenDepthUV = GetDepthTextureUV(screenUV);
                float2 depthTexel = GetDepthTextureUV(texel) - GetDepthTextureUV(0);
                float2 zbParams = GetZBufferParamsAtGrabUV(i.uvGrab, screenUV);
                float2 zbSlope = GetZBufferParamsGrabUVSlope() * texel;
                float3 seenTangentX = GetSeenTangent(seenDepthUV, float2(depthTexel.x, 0), seenRay, GetScreenRayOffset(float2(1, 0)) * texel.x, seenEyeDepth, zbParams, zbSlope.x);
                float3 seenTangentY = GetSeenTangent(seenDepthUV, float2(0, depthTexel.y), seenRay, GetScreenRayOffset(float2(0, 1)) * texel.y, seenEyeDepth, zbParams, zbSlope.y);
                float3 floorNormal = FaceCamera(cross(seenTangentY, seenTangentX), seenPos);
                [branch]
                if (dot(floorNormal, GetWaterLightDir(light.dir)) < 0.35)
                    floorNormal = GetSmoothNormal(GetDepthNormalFrame(seenPos, seenDepthUV, seenTangentX, seenTangentY));
                float pixelAngle = 2 / (unity_CameraProjection._m11 * _ScreenParams.y);
                float footprint = distance(_WorldSpaceCameraPos, seenPos) * pixelAngle;
                caustics = lerp(1, GetFloorCaustics(seenPos, floorNormal, restPos.y, light, GetDrawWaves(i), uvFrame, footprint, _Color.rgb), edgeFade);
            }
        }
    #endif
    // Blend DstColor SrcColor doubles the source, so LDR targets can brighten too
    return float4(caustics * 0.5, 0.5);
}

#endif // WATER_CAUSTICS_PASS_INCLUDED
