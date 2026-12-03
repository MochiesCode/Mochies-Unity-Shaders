#ifndef UBER_HOOKS_INCLUDED
#define UBER_HOOKS_INCLUDED

// Where Mochie Pro plugs into the uber shader. In the free shader every hook is empty.
#if defined(UBER_PRO)
    #include "Assets/Mochie Pro/Uber Shader/UberProHooks.cginc"
#else
    #define UBER_PRO_GEOMETRY_STAGE 0
    #define UBER_PRO_V2F_DISSOLVE_UV
    #define UBER_PRO_V2F_LOCAL_POS
    #define UBER_PRO_VERT(o, v, al, roundingMask)
    #define UBER_PRO_VERT_LOCAL_POS(o, lp)
    #define UBER_PRO_NEARCLIP_MASK(o, mask)
    #define UBER_PRO_PARALLAX_UV(i, screenOffset)
    #define UBER_PRO_FRAG_FALLOFF(i)
    #define UBER_PRO_FRAG_DISSOLVE(i, al)
    #define UBER_PRO_FRAG_RIMS(i, col)
    #define UBER_PRO_OUTLINE_FALLOFF(i, al)
    #define UBER_PRO_OUTLINE_RIMS(i, col)
    #define UBER_PRO_SHADOW_HIDDEN(hidden)
    #define UBER_PRO_SHADOW_FALLOFF(i)
    #define UBER_PRO_SHADOW_DISSOLVE(i, al)
#endif

#endif
