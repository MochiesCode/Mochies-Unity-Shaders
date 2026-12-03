#ifndef MOCHIE_FOG_INCLUDED
#define MOCHIE_FOG_INCLUDED

#if defined(UNITY_PASS_SHADOWCASTER)
    #define MOCHIE_FOG_COORDS(idx)
    #define MOCHIE_TRANSFER_FOG(o, outpos)
    #define MOCHIE_APPLY_FOG_COLOR(coord, col, fogCol)
    #define MOCHIE_APPLY_FOG(coord, col)

    bool IsFogOn(){
        return false;
    }
#else
    bool IsFogOn(){
        return FOG_LINEAR || FOG_EXP || FOG_EXP2;
    }

    float GetFogFactor(float clipZ){
        float depth = UNITY_Z_0_FAR_FROM_CLIPSPACE(clipZ);
        if (FOG_LINEAR)
            return depth * unity_FogParams.z + unity_FogParams.w;
        if (FOG_EXP)
            return exp2(-unity_FogParams.y * depth);
        float density = unity_FogParams.x * depth;
        return exp2(-density * density);
    }

    #if (SHADER_TARGET < 30) || defined(SHADER_API_MOBILE)
        #define MOCHIE_TRANSFER_FOG(o, outpos) o.fogCoord = GetFogFactor((outpos).z)
        #define MOCHIE_FOG_FACTOR(coord) (coord)
    #else
        #define MOCHIE_TRANSFER_FOG(o, outpos) o.fogCoord = (outpos).z
        #define MOCHIE_FOG_FACTOR(coord) GetFogFactor(coord)
    #endif

    float3 ApplyFogColor(float coord, float3 col, float3 fogCol){
        [branch]
        if (IsFogOn())
            col = lerp(fogCol, col, saturate(MOCHIE_FOG_FACTOR(coord)));
        return col;
    }

    #define MOCHIE_FOG_COORDS(idx) float fogCoord : TEXCOORD##idx;
    #define MOCHIE_APPLY_FOG_COLOR(coord, col, fogCol) col.rgb = ApplyFogColor(coord, col.rgb, (fogCol).rgb)
    #if defined(UNITY_PASS_FORWARDADD)
        #define MOCHIE_APPLY_FOG(coord, col) MOCHIE_APPLY_FOG_COLOR(coord, col, float3(0,0,0))
    #else
        #define MOCHIE_APPLY_FOG(coord, col) MOCHIE_APPLY_FOG_COLOR(coord, col, unity_FogColor)
    #endif
#endif

#endif // MOCHIE_FOG_INCLUDED
