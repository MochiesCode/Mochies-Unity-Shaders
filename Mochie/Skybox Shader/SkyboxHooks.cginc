#ifndef SKYBOX_HOOKS_INCLUDED
#define SKYBOX_HOOKS_INCLUDED

// Where Mochie Pro plugs into the skybox shader. In the free shader every hook is empty.
#if defined(SKYBOX_PRO)
    #include "Assets/Mochie Pro/Skybox Shader/SkyboxProHooks.cginc"
#else
    #define SKYBOX_PRO_V2F
    #define SKYBOX_PRO_VERT(o)
    #define SKYBOX_PRO_WIND
    #define SKYBOX_PRO_AIR(single, multi, p, h, sunDir, t, stepSize)
    #define SKYBOX_PRO_NIGHT_LIGHT(o)
    #define SKYBOX_PRO_SUN_LIGHT(sunColor, sunDir)
    #define SKYBOX_PRO_SKY_LIGHT(skyUp, skySide, ground, sunDir, alt)
    #define SKYBOX_PRO_AIR_SPLIT(split, i, airDir, alt)
    #define SKYBOX_PRO_FRONT_AIR(i, dir, alt, split, rise, jitter) GetLitAir(i, dir, alt, 0, split, 8, 1.5, 0.5)
    #define SKYBOX_PRO_HIGH_CLOUDS(behind, transmittance, dir, light, alt, jitter)
    #define SKYBOX_PRO_HIGH_CLOUD_MAP(o, i, dir, alt, clear)
    #define SKYBOX_PRO_HIGH_CLOUD_CLEAR(clear, uv)
    #define SKYBOX_PRO_HIGH_CLOUD_GUIDE(clear, i, dir, alt)
    #define SKYBOX_PRO_RAIN(o, dir, light, alt, ground)
    #define SKYBOX_PRO_LIGHTNING(o, i, dir, alt, clouds)
    #define SKYBOX_PRO_LIGHTNING_MAP(o, i, dir, alt, transmittance)
    #define SKYBOX_PRO_SPACE(col, i, dir, night, pixelSize)
    #define SKYBOX_PRO_PLANETS(col, i, dir, dirDX, dirDY, night, pixelSize)
#endif

#endif