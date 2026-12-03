#ifndef LED_META_INCLUDED
#define LED_META_INCLUDED

struct v2f_meta {
    UNITY_POSITION(pos);
    float4 uv : TEXCOORD0;
    #if defined(EDITOR_VISUALIZATION)
        float2 vizUV : TEXCOORD1;
        float4 lightCoord : TEXCOORD2;
    #endif
    nointerpolation float4 led : TEXCOORD3;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

v2f_meta vert_meta (appdata v){
    UNITY_SETUP_INSTANCE_ID(v);
    v2f_meta o;
    UNITY_INITIALIZE_OUTPUT(v2f_meta, o);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos = UnityMetaVertexPosition(v.vertex, v.texcoord1.xy, v.texcoord2.xy, unity_LightmapST, unity_DynamicLightmapST);
    #if defined(EDITOR_VISUALIZATION)
        o.vizUV = 0;
        o.lightCoord = 0;
        if (unity_VisualizationMode == EDITORVIZ_TEXTURE)
            o.vizUV = UnityMetaVizUV(unity_EditorViz_UVIndex, v.texcoord.xy, v.texcoord1.xy, v.texcoord2.xy, unity_EditorViz_Texture_ST);
        else if (unity_VisualizationMode == EDITORVIZ_SHOWLIGHTMASK){
            o.vizUV = v.texcoord1.xy * unity_LightmapST.xy + unity_LightmapST.zw;
            o.lightCoord = mul(unity_EditorViz_WorldToLight, mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)));
        }
    #endif
    GetLEDVertex(v.texcoord.xy, o.uv, o.led);
    return o;
}

fixed4 frag_meta (v2f_meta IN) : SV_Target {
    UNITY_SETUP_INSTANCE_ID(IN);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
    UnityMetaInput metaIN;
    UNITY_INITIALIZE_OUTPUT(UnityMetaInput, metaIN);
    metaIN.Albedo = 0;
    metaIN.Emission = SampleLEDImage(IN.uv, IN.led) * _LightmapEmissionScale * _Color;
    #if defined(EDITOR_VISUALIZATION)
        metaIN.VizUV = IN.vizUV;
        metaIN.LightCoord = IN.lightCoord;
    #endif
    return UnityMetaFragment(metaIN);
}

#endif
