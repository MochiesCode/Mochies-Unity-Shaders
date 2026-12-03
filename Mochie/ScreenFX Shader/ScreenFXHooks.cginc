#ifndef SCREENFX_HOOKS_INCLUDED
#define SCREENFX_HOOKS_INCLUDED

// Where Mochie Pro plugs into the screen fx shader. In the free shader every hook is empty.
#if defined(SCREENFX_PRO)
    #include "Assets/Mochie Pro/ScreenFX Shader/ScreenFXProHooks.cginc"
#else
    #define SCREENFX_PRO_V2F
    #define SCREENFX_PRO_V2F_TRIPLANAR
    #define SCREENFX_PRO_PULSE 1
    #define SCREENFX_PRO_VERT_FALLOFFS(o, gf)
    #define SCREENFX_PRO_PULSE_COLOR(interpolator, i)
    #define SCREENFX_PRO_MAIN_FALLOFF(o, falloff)
    #define SCREENFX_PRO_FRAG_START(i, ald)
    #define SCREENFX_PRO_OVERLAY_DISTORTION(i)
    #define SCREENFX_PRO_EFFECTS(i, col, ald)
    #define SCREENFX_PRO_OVERLAY(i, col, ald)
#endif

#endif
