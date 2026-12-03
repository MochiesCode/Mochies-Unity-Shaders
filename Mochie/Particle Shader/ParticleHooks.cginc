#ifndef PARTICLE_HOOKS_INCLUDED
#define PARTICLE_HOOKS_INCLUDED

// Where Mochie Pro plugs into the particle shader. In the free shader every hook is empty.
#if defined(PARTICLES_PRO)
    #include "Assets/Mochie Pro/Particle Shader/ParticleProHooks.cginc"
#else
    #define PARTICLES_PRO_WORLDPOS 0
    #define PARTICLES_PRO_NORMAL 0
    #define PARTICLES_PRO_V2F
    #define PARTICLES_PRO_UV
    #define PARTICLES_PRO_INSTANCE_CUSTOM_DATA(o, data)
    #define PARTICLES_PRO_CUSTOM_DATA(o, v)
    #define PARTICLES_PRO_FRAG_START(i)
    #define PARTICLES_PRO_FRAG_EFFECTS(i, id, ld, col)
    #define PARTICLES_PRO_LIGHT_REACTIVITY(ld, emission)
#endif

#endif
