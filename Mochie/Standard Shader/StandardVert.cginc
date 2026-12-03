#ifndef STANDARD_VERT_INCLUDED
#define STANDARD_VERT_INCLUDED

#if defined(META_PASS)
    #include "UnityMetaPass.cginc"
#endif

v2f vert (appdata v){
    v2f o = (v2f)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

    float3 worldPos = mul(unity_ObjectToWorld, v.vertex);
    float3 worldNormal = UnityObjectToWorldNormal(v.normal);
    float3 worldTangent = UnityObjectToWorldDir(v.tangent.xyz);
    #if VERTEX_MANIPULATION_ENABLED && !defined(META_PASS)
        bool manipulated = _VertexManipulationToggle == 1;
        [branch]
        if (manipulated)
            worldPos = GetVertexManipulation(v, o, worldNormal, worldTangent);
    #endif

    #if defined(META_PASS)
        o.pos = UnityMetaVertexPosition(v.vertex, v.uv1.xy, v.uv2.xy, unity_LightmapST, unity_DynamicLightmapST);
    #elif defined(SHADOWCASTER_PASS)
        #if VERTEX_MANIPULATION_ENABLED
            [branch]
            if (manipulated){
                o.pos = UnityClipSpaceShadowCasterWorldPos(float4(worldPos, v.vertex.w), worldNormal);
                o.pos = UnityApplyLinearShadowBias(o.pos);
            }
            else {
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o);
            }
        #else
            TRANSFER_SHADOW_CASTER_NORMALOFFSET(o);
        #endif
        #if defined(_MATERIAL_DEBUG_ON)
            if (_DebugFlags != 0)
                o.pos = 0;
        #endif
    #else
        #if VERTEX_MANIPULATION_ENABLED
            if (manipulated)
                o.pos = UnityWorldToClipPos(float4(worldPos, v.vertex.w));
            else
                o.pos = UnityObjectToClipPos(v.vertex);
        #else
            o.pos = UnityObjectToClipPos(v.vertex);
        #endif
        #if defined(ADD_PASS) && defined(_MATERIAL_DEBUG_ON)
            if (_DebugFlags != 0 && (_DebugFlags & ((1 << 9) | (1 << 10) | (1 << 12))) == 0)
                o.pos = 0;
        #endif
    #endif

    o.worldPos = worldPos;
    o.normal = worldNormal;
    o.tangent.xyz = worldTangent;
    o.tangent.w = v.tangent.w;
    o.color = v.color;
    o.localNorm = v.normal;
    #if VERTEX_MANIPULATION_ENABLED && !defined(META_PASS)
        if (manipulated){
            o.localPos = mul(unity_WorldToObject, float4(worldPos, 1)).xyz;
            o.localNorm = normalize(mul(worldNormal, (float3x3)unity_ObjectToWorld));
        }
        else
            o.localPos = v.vertex;
    #else
        o.localPos = v.vertex;
    #endif
    
    InitializeUVs(v, o);

    #if defined(BASE_PASS) && defined(VERTEXLIGHT_ON) && !defined(SHADER_API_MOBILE)
        o.uv5.z = 1;
    #endif

    #if defined(META_PASS)
        #ifdef EDITOR_VISUALIZATION
            o.vizUV = 0;
            o.lightCoord = 0;
            if (unity_VisualizationMode == EDITORVIZ_TEXTURE)
                o.vizUV = UnityMetaVizUV(unity_EditorViz_UVIndex, v.uv0.xy, v.uv1.xy, v.uv2.xy, unity_EditorViz_Texture_ST);
            else if (unity_VisualizationMode == EDITORVIZ_SHOWLIGHTMASK)
            {
                o.vizUV = v.uv1.xy * unity_LightmapST.xy + unity_LightmapST.zw;
                o.lightCoord = mul(unity_EditorViz_WorldToLight, mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)));
            }
        #endif
    #else
        #if !defined(SHADOWCASTER_PASS)
            UNITY_TRANSFER_SHADOW(o, v.uv1);
        #endif
        UNITY_TRANSFER_FOG(o,o.pos);
    #endif

    return o;
}

#endif