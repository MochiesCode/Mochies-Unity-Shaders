#ifndef STANDARD_META_DEFINED
#define STANDARD_META_DEFINED

float4 frag (v2f i, bool isFrontFace : SV_IsFrontFace) : SV_Target {
    
    InitializeDefaultSampler(defaultSampler, defaultDetailSampler);
    
    float3 viewDir, tangentViewDir;
    float3x3 tangentToWorld = ConstructTBNMatrix(i, isFrontFace);
    CalculateViewDirection(i, tangentToWorld, viewDir, tangentViewDir);
    ApplyParallaxHeight(i, viewDir, isFrontFace);
    InitializeStochasticSampling(i);
    
    // For triplanar
    // Easier to just make these global instead of making a struct and passing them around
    worldVertexPos = i.worldPos;
    worldVertexNormal = i.normal;
    localVertexPos = i.localPos;
    localVertexNormal = i.localNorm;

    InputData id = (InputData)0;
    InitializeInputData(i, id, tangentToWorld, isFrontFace);
    id.baseColor.r += defaultSampler.r;
    id.baseColor.r += defaultDetailSampler.r;

    float omr;
    float3 specularColor = GetSpecularTint(id, omr);
    float3 diffuseColor = id.baseColor.rgb * omr;

    UnityMetaInput o = (UnityMetaInput)0;
    #ifdef EDITOR_VISUALIZATION
        o.Albedo = diffuseColor;
        o.VizUV = i.vizUV;
        o.LightCoord = i.lightCoord;
    #else
        o.Albedo = diffuseColor + specularColor * ((id.roughness * id.roughness) * 0.5);
    #endif
    o.SpecularColor = specularColor;
    o.Emission = id.emission;
    
    return UnityMetaFragment(o);
}

#endif