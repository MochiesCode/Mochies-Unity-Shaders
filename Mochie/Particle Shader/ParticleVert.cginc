#ifndef PARTICLE_VERT_INCLUDED
#pragma exclude_renderers gles
#define PARTICLE_VERT_INCLUDED

v2f vert (appdata v){
    v2f o = (v2f)0;

    #if EMPTY_ADD_PASS
        o.pos = 0.0/_NaNLmao;
        return o;
    #endif

    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(v2f, o);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

    float3 center;
    #if defined(UNITY_PARTICLE_INSTANCING_ENABLED)
        UNITY_PARTICLE_INSTANCE_DATA data = unity_ParticleInstanceData[unity_InstanceID];
        float3 texcoord2AndBlend;
        vertInstancingUVs(v.uv.xy, o.uv0.xy, texcoord2AndBlend);
        o.color = v.color;
        vertInstancingColor(o.color);
        o.uv0.zw = texcoord2AndBlend.xy;
        #if defined(_FLIPBOOK_BLENDING)
            o.animBlend = texcoord2AndBlend.z;
        #endif
        center = data.center;
        PARTICLES_PRO_INSTANCE_CUSTOM_DATA(o, data)
    #else
        o.color = v.color;
        o.uv0 = v.uv;
        #if defined(_FLIPBOOK_BLENDING)
            o.animBlend = v.uv1.x;
        #endif
        center = float3(v.uv1.zw, v.uv2.x);
        PARTICLES_PRO_CUSTOM_DATA(o, v)
    #endif

    o.pos = UnityObjectToClipPos(v.vertex);
    #if SOFTENING_ENABLED
        o.projPos = GetProjPos(o.pos);
    #endif
    #if WORLDPOS_ENABLED
        o.worldPos = mul((float3x4)unity_ObjectToWorld, float4(v.vertex.xyz, 1));
    #endif
    #if NORMAL_ENABLED
        o.normal = UnityObjectToWorldNormal(v.normal);
    #endif
    #if defined(_NORMALMAP_ON)
        o.tangent.xyz = UnityObjectToWorldDir(v.tangent.xyz);
        o.tangent.w = v.tangent.w;
    #endif

    #if defined(_FALLOFF_ON)
        o.falloff = GetFalloff(center);
        [branch]
        if (o.falloff <= 0.0001)
            o.pos = 0.0/_NaNLmao;
    #endif

    #if defined(_PULSE_ON)
        o.pulse = GetPulse();
    #endif

    #if defined(_DISTORTION_ON)
        o.uvGrab = ComputeGrabScreenPos(o.pos);
    #endif

    #if defined(UNITY_PASS_FORWARDBASE) && defined(_LIGHTING_ON) && defined(VERTEXLIGHT_ON)
        o.vertexLights = 1;
    #endif

    #if defined(UNITY_PASS_FORWARDBASE) && defined(_LIGHTING_SIMPLE_ON)
        SetSimpleLight(o, o.worldPos, UnityObjectToWorldNormal(v.normal));
    #endif

    #if defined(UNITY_PASS_SHADOWCASTER)
        TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    #else
        #if SHADING_ENABLED
            UNITY_TRANSFER_SHADOW(o, v.uv1);
        #endif
        MOCHIE_TRANSFER_FOG(o,o.pos);
    #endif
    return o;
}

#endif // PARTICLE_VERT_INCLUDED
