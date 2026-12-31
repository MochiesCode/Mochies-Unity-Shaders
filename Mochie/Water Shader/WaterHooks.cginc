#ifndef WATER_HOOKS_INCLUDED
#define WATER_HOOKS_INCLUDED

// Where Mochie Pro plugs into the water. In the free shader every hook is empty
#if defined(WATER_PRO)
    #include "Assets/Mochie Pro/Water Shader/WaterProHooks.cginc"
#else
    #define WATER_PRO_SHORE(shore, rest)
    #define WATER_PRO_WAVES(s, rest, lod, slopes, strength)
    #define WATER_PRO_SHORE_WAVES(s, waves, rest, slopes)
    #define WATER_PRO_SHORE_CAUSTICS(s, curvature, variance, waves, rest, reach)
    #define WATER_PRO_SHORE_FLOW(dir, rest)
    #define WATER_PRO_EDGE_FOAM(edge, rest)
    #define WATER_PRO_VERTEX_LOD 0
    #define WATER_PRO_PIXEL_LOD(rest) 0
    #define WATER_PRO_LOST_VARIANCE 0
    #define WATER_PRO_CAUSTICS_WAVES(s, curvature, variance, rest, reach, blur, strength)
    #define WATER_PRO_WAVE_HEIGHT 0
    #define WATER_PRO_PIXEL_FIELDS
    #define WATER_PRO_PIXEL_DECALS(p, rest)
    #define WATER_PRO_DECAL_FOAM(cover, p)
    #define WATER_PRO_DECAL_LIGHT(col, throughShare, p, handedness, isFrontFace, light, viewDir, sunVisibility, skyVisibility, L0, L1r, L1g, L1b, localShare)
    #define WATER_PRO_DECAL_ADD_LIGHT(col, p, handedness, isFrontFace, light)
    #define WATER_PRO_DECAL_SHADOW(result, entry, restHeight, footprint, lit, sunShare)
    #define WATER_PRO_OCEAN(v)
    #define WATER_PRO_OCEAN_WAVES(waves)
    #define WATER_PRO_LIGHTMAPPED true
    #define WATER_PRO_FAR_WATER(p, isFrontFace, viewDir, variance)
#endif

#endif // WATER_HOOKS_INCLUDED
