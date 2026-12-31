#ifndef GLASS_TINT_INCLUDED
#define GLASS_TINT_INCLUDED

#include "UnityCG.cginc"

float4 _GrabpassTint;

struct appdata {
    float4 vertex : POSITION;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct v2f {
    float4 pos : SV_POSITION;
    UNITY_VERTEX_OUTPUT_STEREO
};

v2f vert (appdata v){
    v2f o = (v2f)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos = UnityObjectToClipPos(v.vertex);
    return o;
}

float4 frag (v2f i) : SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    return float4(_GrabpassTint.rgb, 1);
}

#endif // GLASS_TINT_INCLUDED
