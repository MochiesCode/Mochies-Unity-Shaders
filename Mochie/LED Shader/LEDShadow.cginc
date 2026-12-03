#ifndef LED_SHADOW_INCLUDED
#define LED_SHADOW_INCLUDED

#include "UnityCG.cginc"

struct appdata_shadow {
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f_shadow {
    V2F_SHADOW_CASTER;
    UNITY_VERTEX_OUTPUT_STEREO
};

v2f_shadow vert_shadow (appdata_shadow v){
    v2f_shadow o;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_OUTPUT(v2f_shadow, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    return o;
}

float4 frag_shadow (v2f_shadow i) : SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    SHADOW_CASTER_FRAGMENT(i)
}

#endif
