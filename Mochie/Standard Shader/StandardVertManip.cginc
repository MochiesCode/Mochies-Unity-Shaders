#ifndef STANDARD_VERT_MANIP_INCLUDED
#define STANDARD_VERT_MANIP_INCLUDED

float3 FlowUV (float2 uv, float2 flowVector, float time, float phase) {
    float progress = frac(time + phase);
    float3 uvw;
    uvw.xy = uv - flowVector * progress;
    uvw.xy += phase;
    uvw.xy += (time - progress) * float2(0.1, 0.25);
    uvw.z = 1 - abs(1 - 2 * progress);
    return uvw;
}

float3 GetVertexManipulation(appdata v, inout v2f o, inout float3 worldNormal, inout float3 worldTangent){
    float3 worldPos = mul(unity_ObjectToWorld, v.vertex);
    float3 worldOrigin = mul(unity_ObjectToWorld, float4(0, 0, 0, 1));
    float3 vertexSide = sign(v.vertex.xyz);

    bool mergedParts = v.batchingData.w > 29.5;
    if (mergedParts || (v.batchingData.w > 1.5 && !any(worldOrigin))){
        uint sideCode = v.batchingData.w - (mergedParts ? 30 : 2);
        worldOrigin = worldPos + (mergedParts ? mul((float3x3)unity_ObjectToWorld, v.batchingData.xyz) : v.batchingData.xyz);
        vertexSide = float3(sideCode % 3, sideCode / 3 % 3, sideCode / 9) - 1;
    }
    worldPos -= worldOrigin;
    float2 uvs[5] = {v.uv0, v.uv1, v.uv2, v.uv3, v.uv4};
    float2 vertexMaskUV = ScaleOffsetRotateScrollUV(SelectUVSet(uvs, _UVVertexMaskSet, 0, 0, 0), _VertexMask_ST.xy, _VertexMask_ST.zw, _UVVertexMaskRotation, _UVVertexMaskScroll);
    float3 vertexMask = MOCHIE_SAMPLE_TEX2D_LOD(_VertexMask, vertexMaskUV, 0)[_VertexMaskChannel];
    float3 animatedRotation = _VertexRotationAnimated * GetTime().y * 10 * vertexMask;
    float3 staticRotation = _VertexRotationStatic * vertexMask;
    float3 staticOffset = _VertexOffset * vertexMask;
    Rotate3D3(worldPos, worldNormal, worldTangent, staticRotation + animatedRotation);
    worldPos += staticOffset;
    
    [branch]
    if (_WindToggle == 1 && _WindStrength != 0){
        if (_WindMaskingMode == 1)
            vertexMask = v.color.rgb;
        
        float3 noise0 = 0;
        float3 noise1 = 0;
        float3 noise2 = 0;

        float3 noisePos = worldPos + worldOrigin;
        float2 noiseUV0 = noisePos.xz * _WindScale0 + GetTime().y * _WindSpeed0;
        noise0 = MOCHIE_SAMPLE_TEX2D_LOD(_WindNoiseTex, noiseUV0, _WindSmoothness0) * _WindContribution0;
        noise0 = Remap(noise0, 0, 1, -1, 1);

        if (_WindLayers > 1){
            float2 noiseUV1 = noisePos.yz * _WindScale1 + GetTime().y * _WindSpeed1;
            noise1 = MOCHIE_SAMPLE_TEX2D_LOD(_WindNoiseTex, noiseUV1, _WindSmoothness1) * _WindContribution1;
            noise1 = Remap(noise1, 0, 1, -1, 1);
        }

        if (_WindLayers > 2){
            float2 noiseUV2 = noisePos.xy * _WindScale2 + GetTime().y * _WindSpeed2;
            noise2 = MOCHIE_SAMPLE_TEX2D_LOD(_WindNoiseTex, noiseUV2, _WindSmoothness2) * _WindContribution2;
            noise2 = Remap(noise2, 0, 1, -1, 1);
        }

        float3 noise = (noise0 + noise1 + noise2);
        noise *= _WindDirection * _WindStrength * vertexMask;
        #if defined(_MATERIAL_DEBUG_ON)
            o.wind = noise;
        #endif
        
        if (_WindSymmetry != 3){
            if (vertexSide[_WindSymmetry] != 0)
                Rotate3D3(worldPos, worldNormal, worldTangent, noise * vertexSide[_WindSymmetry]);
        }
        else {
            Rotate3D3(worldPos, worldNormal, worldTangent, noise);
        }
    }

    return worldPos + worldOrigin;
}
#endif