#ifndef LED_PASS_INCLUDED
#define LED_PASS_INCLUDED

#if defined(UNITY_PASS_FORWARDBASE) && defined(UNITY_HALF_PRECISION_FRAGMENT_SHADER_REGISTERS)
    #define FOG_COMBINED_WITH_WORLD_POS
#endif

struct v2f {
    UNITY_POSITION(pos);
    float4 uv : TEXCOORD0;
    #if defined(_SPECGLOSSMAP) || defined(_METALLICGLOSSMAP)
        float4 uvSurface : TEXCOORD1;
    #endif
    float3 worldNormal : TEXCOORD2;
    #if defined(FOG_COMBINED_WITH_WORLD_POS)
        float4 worldPos : TEXCOORD3;
    #else
        float3 worldPos : TEXCOORD3;
        UNITY_FOG_COORDS(4)
    #endif
    nointerpolation float4 led : TEXCOORD5;
    #if defined(BRDF_TERMS_PER_VERTEX)
        nointerpolation float4 brdfTerms : TEXCOORD10;
    #endif
    #if defined(UNITY_PASS_FORWARDBASE)
        #if defined(LIGHTMAP_ON)
            float2 lmap : TEXCOORD6; // for the shadowmask
        #endif
        nointerpolation float3 emissionScale : TEXCOORD9;
    #endif
    #if defined(_ALPHAPREMULTIPLY_ON)
        DECLARE_LIGHT_COORDS(7)
    #else
        UNITY_LIGHTING_COORDS(7,8)
    #endif
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

v2f vert (appdata v){
    UNITY_SETUP_INSTANCE_ID(v);
    v2f o;
    UNITY_INITIALIZE_OUTPUT(v2f, o);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos = UnityObjectToClipPos(v.vertex);
    GetLEDVertex(v.texcoord.xy, o.uv, o.led);
    #if defined(_SPECGLOSSMAP) || defined(_METALLICGLOSSMAP)
        o.uvSurface.xy = TRANSFORM_TEX(v.texcoord, _SpecGlossMap);
        o.uvSurface.zw = TRANSFORM_TEX(v.texcoord, _MetallicGlossMap);
    #endif
    float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
    float3 worldNormal = UnityObjectToWorldNormal(v.normal);
    o.worldPos.xyz = worldPos;
    o.worldNormal = worldNormal;
    #if defined(BRDF_TERMS_PER_VERTEX)
        o.brdfTerms = GetBRDFTerms(1 - _Glossiness, _Metallic);
    #endif

    #if defined(UNITY_PASS_FORWARDBASE)
        #if defined(LIGHTMAP_ON)
            o.lmap = v.texcoord1.xy * unity_LightmapST.xy + unity_LightmapST.zw;
        #endif
        o.emissionScale = GetLEDEmissionScale();
    #endif

    #if defined(_ALPHAPREMULTIPLY_ON)
        COMPUTE_LIGHT_COORDS(o);
    #else
        UNITY_TRANSFER_LIGHTING(o, v.texcoord1.xy);
    #endif
    #if defined(FOG_COMBINED_WITH_WORLD_POS)
        UNITY_TRANSFER_FOG_COMBINED_WITH_WORLD_POS(o, o.pos);
    #else
        UNITY_TRANSFER_FOG(o, o.pos);
    #endif
    #if defined(UNITY_PASS_FORWARDADD)
        if (_SpecularHighlightsToggle == 0)
            o.pos = 0.0/_NaNLmao;
    #endif
    return o;
}

fixed4 frag (v2f IN, bool isFrontFace : SV_IsFrontFace) : SV_Target {
    UNITY_SETUP_INSTANCE_ID(IN);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(IN);
    #if defined(FOG_COMBINED_WITH_WORLD_POS)
        UNITY_EXTRACT_FOG_FROM_WORLD_POS(IN);
    #else
        UNITY_EXTRACT_FOG(IN);
    #endif

    float3 worldPos = IN.worldPos.xyz;
    #if defined(USING_DIRECTIONAL_LIGHT)
        fixed3 lightDir = _WorldSpaceLightPos0.xyz;
    #else
        fixed3 lightDir = normalize(UnityWorldSpaceLightDir(worldPos));
    #endif
    float3 worldViewDir = normalize(UnityWorldSpaceViewDir(worldPos));
    float3 worldNormal = isFrontFace ? IN.worldNormal : -IN.worldNormal;

    SurfaceOutputStandard o = (SurfaceOutputStandard)0;
    o.Occlusion = 1.0;
    o.Normal = worldNormal;
    #if defined(_SPECGLOSSMAP) || defined(_METALLICGLOSSMAP)
        GetScreenSurface(IN.uvSurface, o);
    #else
        GetScreenSurface(0, o);
    #endif
    #if defined(BRDF_TERMS_PER_VERTEX)
        float4 brdfTerms = IN.brdfTerms;
        half reflectionMip = brdfTerms.x;
    #else
        float4 brdfTerms = 0;
        half reflectionMip = GetReflectionMip(SmoothnessToPerceptualRoughness(o.Smoothness));
    #endif
    #if defined(UNITY_PASS_FORWARDBASE)
        fixed3 viewDir = worldViewDir;
        float3 image = SampleLEDImage(IN.uv, IN.led);
        float alpha;
        o.Emission = GetLEDEmission(image, IN.uv.xy, IN.emissionScale, viewDir, worldNormal, alpha);
        o.Alpha = alpha;
        o.Albedo = saturate(image * _Color);
    #else
        [branch]
        if (_Metallic > 0)
            o.Albedo = saturate(SampleLEDImage(IN.uv, IN.led) * _Color);
    #endif

    UnityGI gi;
    UNITY_INITIALIZE_OUTPUT(UnityGI, gi);
    gi.indirect.diffuse = 0;
    gi.indirect.specular = 0;
    gi.light.color = 0;
    gi.light.dir = lightDir;

    #if defined(UNITY_PASS_FORWARDBASE)
        bool highlights = _SpecularHighlightsToggle == 1;
        bool reflections = _ReflectionsToggle == 1;

        UnityGIInput giInput;
        UNITY_INITIALIZE_OUTPUT(UnityGIInput, giInput);
        giInput.light.color = _LightColor0.rgb;
        giInput.light.dir = lightDir;
        giInput.worldPos = worldPos;
        giInput.worldViewDir = worldViewDir;
        #if defined(LIGHTMAP_ON)
            giInput.lightmapUV = float4(IN.lmap, 0, 0);
        #else
            giInput.lightmapUV = 0.0;
        #endif
        giInput.ambient.rgb = 0.0;
        giInput.probeHDR[0] = unity_SpecCube0_HDR;
        giInput.probeHDR[1] = unity_SpecCube1_HDR;
        #if defined(UNITY_SPECCUBE_BLENDING) || defined(UNITY_SPECCUBE_BOX_PROJECTION)
            giInput.boxMin[0] = unity_SpecCube0_BoxMin; // .w holds lerp value for blending
        #endif
        #if defined(UNITY_SPECCUBE_BOX_PROJECTION)
            giInput.boxMax[0] = unity_SpecCube0_BoxMax;
            giInput.probePosition[0] = unity_SpecCube0_ProbePosition;
            giInput.boxMax[1] = unity_SpecCube1_BoxMax;
            giInput.boxMin[1] = unity_SpecCube1_BoxMin;
            giInput.probePosition[1] = unity_SpecCube1_ProbePosition;
        #endif

        [branch]
        if (highlights){
            UNITY_LIGHT_ATTENUATION(atten, IN, worldPos)
            giInput.atten = atten;
            gi = UnityGI_Base(giInput, o.Occlusion, o.Normal);
            gi.light.color *= _SpecularHighlightStrength * GetHorizonFade(_WorldSpaceLightPos0.y);
        }
        [branch]
        if (reflections)
            gi.indirect.specular = LEDIndirectSpecular(giInput, reflect(-worldViewDir, o.Normal), reflectionMip) * _ReflectionStrength;

        fixed4 c = LightingLED(o, brdfTerms, worldViewDir, gi, highlights, reflections);
        c.rgb += o.Emission;
    #else
        UNITY_LIGHT_ATTENUATION(atten, IN, worldPos)
        gi.light.color = _LightColor0.rgb * atten * _SpecularHighlightStrength * GetHorizonFade(_WorldSpaceLightPos0.y);
        fixed4 c = LightingLED(o, brdfTerms, worldViewDir, gi, true, false);
        #if !defined(_ALPHAPREMULTIPLY_ON)
            c.a = 0.0;
        #endif
    #endif

    #if defined(UNITY_PASS_FORWARDBASE) && defined(_ALPHAPREMULTIPLY_ON)
        UNITY_APPLY_FOG_COLOR(_unity_fogCoord, c, unity_FogColor * c.a);
    #else
        UNITY_APPLY_FOG(_unity_fogCoord, c);
    #endif
    #if !defined(_ALPHAPREMULTIPLY_ON)
        UNITY_OPAQUE_ALPHA(c.a);
    #endif
    return c;
}

#endif
