#ifndef SAMPLING_INCLUDED
#define SAMPLING_INCLUDED

#include "Time.cginc"

// Replacement sampling macros to ensure everything always stays in dx11 territory
// Default unity macros will translate some things to dx9 syntax
#define MOCHIE_DECLARE_TEX2D(tex)														Texture2D tex; SamplerState sampler##tex
#define MOCHIE_DECLARE_TEX2D_NOSAMPLER(tex)												Texture2D tex
#define MOCHIE_DECLARE_TEX2DARRAY(tex)													Texture2DArray tex; SamplerState sampler##tex
#define MOCHIE_DECLARE_TEX2DARRAY_NOSAMPLER(tex)										Texture2DArray tex

#define MOCHIE_SAMPLE_TEX2D(tex,coord)													tex.Sample(sampler##tex,coord)
#define MOCHIE_SAMPLE_TEX2D_LOD(tex,coord,lod)											tex.SampleLevel(sampler##tex,coord,lod)
#define MOCHIE_SAMPLE_TEX2D_BIAS(tex,coord,bias)										tex.SampleBias(sampler##tex,coord,bias)
#define MOCHIE_SAMPLE_TEX2D_BIAS_OFFS(tex,coord,bias,offset)							tex.SampleBias(sampler##tex,coord,bias,offset.xy)
#define MOCHIE_SAMPLE_TEX2D_GRAD(tex,coord,dx,dy)										tex.SampleGrad(sampler##tex,coord,dx,dy)

#define MOCHIE_SAMPLE_TEX2D_SAMPLER(tex,texSampler,coord)								tex.Sample(texSampler,coord)
#define MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(tex,texSampler,coord,lod)						tex.SampleLevel(texSampler,coord,lod)
#define MOCHIE_SAMPLE_TEX2D_SAMPLER_BIAS(tex,texSampler,coord,bias)						tex.SampleBias(texSampler,coord,bias)
#define MOCHIE_SAMPLE_TEX2D_SAMPLER_BIAS_OFFS(tex,texSampler,coord,bias,offset)			tex.SampleBias(texSampler,coord,bias,offset.xy)
#define MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex,texSampler,coord,dx,dy)					tex.SampleGrad(texSampler,coord,dx,dy)

#define MOCHIE_SAMPLE_TEX2DARRAY(tex,coord)												tex.Sample(sampler##tex,coord)
#define MOCHIE_SAMPLE_TEX2DARRAY_LOD(tex,coord,lod)										tex.SampleLevel(sampler##tex,coord,lod)
#define MOCHIE_SAMPLE_TEX2DARRAY_BIAS(tex,coord,bias)									tex.SampleBias(sampler##tex,coord,bias)
#define MOCHIE_SAMPLE_TEX2DARRAY_BIAS_OFFS(tex,coord,bias,offset)						tex.SampleBias(sampler##tex,coord,bias,offset.xy)
#define MOCHIE_SAMPLE_TEX2DARRAY_GRAD(tex,coord,dx,dy)									tex.SampleGrad(sampler##tex,coord,dx,dy)

#define MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER(tex,texSampler,coord)							tex.Sample(texSampler,coord)
#define MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_LOD(tex,texSampler,coord,lod)					tex.SampleLevel(texSampler,coord,lod)
#define MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_BIAS(tex,texSampler,coord,bias)				tex.SampleBias(texSampler,coord,bias)
#define MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_BIAS_OFFS(tex,texSampler,coord,bias,offset)	tex.SampleBias(texSampler,coord,bias,offset.xy)
#define MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_GRAD(tex,texSampler,coord,dx,dy)				tex.SampleGrad(texSampler,coord,dx,dy)
#define MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_GRAD_LOD(tex,texSampler,coord,dx,dy,lod)		tex.SampleLevel(texSampler,coord,lod)

#if UNITY_SINGLE_PASS_STEREO

// Not unity_StereoScaleOffset, VRChat's fragment shaders can read the left eye's in the right eye
float4 GetEyeScaleOffset(){
    return float4(0.5, 1, 0.5 * unity_StereoEyeIndex, 0);
}

float2 ScreenUVToEyeUV(float2 uv){
    float4 scaleOffset = GetEyeScaleOffset();
    return (uv - scaleOffset.zw) / scaleOffset.xy;
}

float2 EyeUVToScreenUV(float2 uv){
    float4 scaleOffset = GetEyeScaleOffset();
    return uv * scaleOffset.xy + scaleOffset.zw;
}

float2 EyeUVOffsetToScreenUV(float2 offset){
    return offset * GetEyeScaleOffset().xy;
}

float2 ClampScreenUVToEye(float2 uv){
    float4 scaleOffset = GetEyeScaleOffset();
    float halfTexel = 0.5 * scaleOffset.x / _ScreenParams.x;
    uv.x = clamp(uv.x, scaleOffset.z + halfTexel, scaleOffset.z + scaleOffset.x - halfTexel);
    return uv;
}

// ComputeGrabScreenPos for fragment shaders
float4 EyeGrabScreenPos(float4 pos){
    float4 o = pos * 0.5;
    #if UNITY_UV_STARTS_AT_TOP
        o.y = -o.y;
    #endif
    o.xy += o.w;
    float4 scaleOffset = GetEyeScaleOffset();
    o.xy = o.xy * scaleOffset.xy + scaleOffset.zw * pos.w;
    o.zw = pos.zw;
    return o;
}

#define MOCHIE_GRAB_SCREEN_POS(pos) EyeGrabScreenPos(pos)

#else

float2 ScreenUVToEyeUV(float2 uv){ return uv; }
float2 EyeUVToScreenUV(float2 uv){ return uv; }
float2 EyeUVOffsetToScreenUV(float2 offset){ return offset; }
float2 ClampScreenUVToEye(float2 uv){ return uv; }

#define MOCHIE_GRAB_SCREEN_POS(pos) ComputeGrabScreenPos(pos)

#endif // UNITY_SINGLE_PASS_STEREO

#if defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)

#define MOCHIE_TEX2D_SCREENSPACE														Texture2DArray
#define MOCHIE_DECLARE_TEX2D_SCREENSPACE(tex)											MOCHIE_DECLARE_TEX2DARRAY(tex)
#define MOCHIE_DECLARE_TEX2D_SCREENSPACE_NOSAMPLER(tex)									MOCHIE_DECLARE_TEX2DARRAY_NOSAMPLER(tex)
#define MOCHIE_SAMPLE_TEX2D_SCREENSPACE(tex,coord)										MOCHIE_SAMPLE_TEX2DARRAY_LOD(tex,float3(coord,(float)unity_StereoEyeIndex),0)
#define MOCHIE_SAMPLE_TEX2D_SCREENSPACE_SAMPLER(tex,texSampler,coord)					MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_LOD(tex,texSampler,float3(coord,(float)unity_StereoEyeIndex),0)

#else

#define MOCHIE_TEX2D_SCREENSPACE														Texture2D
#define MOCHIE_DECLARE_TEX2D_SCREENSPACE(tex)											MOCHIE_DECLARE_TEX2D(tex)
#define MOCHIE_DECLARE_TEX2D_SCREENSPACE_NOSAMPLER(tex)									MOCHIE_DECLARE_TEX2D_NOSAMPLER(tex)
#define MOCHIE_SAMPLE_TEX2D_SCREENSPACE(tex,coord)										MOCHIE_SAMPLE_TEX2D_LOD(tex,ClampScreenUVToEye(coord),0)
#define MOCHIE_SAMPLE_TEX2D_SCREENSPACE_SAMPLER(tex,texSampler,coord)					MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(tex,texSampler,ClampScreenUVToEye(coord),0)

#endif // defined(UNITY_STEREO_INSTANCING_ENABLED) || defined(UNITY_STEREO_MULTIVIEW_ENABLED)

// From shadergraph
float3 tex2Dnormal(sampler2D tex, float2 uv, float offset, float strength){
    offset = pow(offset, 3) * 0.1;
    float2 offsetU = float2(uv.x + offset, uv.y);
    float2 offsetV = float2(uv.x, uv.y + offset);
    float normalSample = tex2D(tex, uv);
    float uSample = tex2D(tex, offsetU);
    float vSample = tex2D(tex, offsetV);
    float3 va = float3(1, 0, (uSample - normalSample) * strength);
    float3 vb = float3(0, 1, (vSample - normalSample) * strength);
    return normalize(cross(va, vb));
}

float3 tex2Dnormal(sampler2D tex, float2 uv, float strength){
    float offset = 0.15;
    offset = pow(offset, 3) * 0.1;
    float2 offsetU = float2(uv.x + offset, uv.y);
    float2 offsetV = float2(uv.x, uv.y + offset);
    float normalSample = tex2D(tex, uv);
    float uSample = tex2D(tex, offsetU);
    float vSample = tex2D(tex, offsetV);
    float3 va = float3(1, 0, (uSample - normalSample) * strength);
    float3 vb = float3(0, 1, (vSample - normalSample) * strength);
    return normalize(cross(va, vb));
}

// From https://www.willpodpechan.com/blog/2020/10/16/de-tiled-triplanar-mapping-in-unity
float4 tex2DstochGrad(Texture2D tex, SamplerState ss, float2 uv, float2 dx, float2 dy){
    //skew the uv to create triangular grid
    float2 skewUV = mul(float2x2 (1.0, 0.0, -0.57735027, 1.15470054), uv * 3.464);

    //vertices on the triangular grid
    int2 vertID = int2(floor(skewUV));

    //barycentric coordinates of uv position
    float3 temp = float3(frac(skewUV), 0);
    temp.z = 1.0 - temp.x - temp.y;
    
    //each vertex on the grid gets an according weight value
    int2 vertA, vertB, vertC;
    float weightA, weightB, weightC;

    //determine which triangle we're in
    if (temp.z > 0.0){
        weightA = temp.z;
        weightB = temp.y;
        weightC = temp.x;
        vertA = vertID;
        vertB = vertID + int2(0, 1);
        vertC = vertID + int2(1, 0);
    }
    else {
        weightA = -temp.z;
        weightB = 1.0 - temp.y;
        weightC = 1.0 - temp.x;
        vertA = vertID + int2(1, 1);
        vertB = vertID + int2(1, 0);
        vertC = vertID + int2(0, 1);
    }

    //offset uvs using magic numbers
    float2 randomA = uv + frac(sin(fmod(float2(dot(vertA, float2(127.1, 311.7)), dot(vertA, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    float2 randomB = uv + frac(sin(fmod(float2(dot(vertB, float2(127.1, 311.7)), dot(vertB, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    float2 randomC = uv + frac(sin(fmod(float2(dot(vertC, float2(127.1, 311.7)), dot(vertC, float2(269.5, 183.3))), 3.14159)) * 43758.5453);

    //get texture samples
    float4 sampleA = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, ss, randomA, dx, dy);
    float4 sampleB = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, ss, randomB, dx, dy);
    float4 sampleC = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, ss, randomC, dx, dy);

    //blend samples with weights
    return sampleA * weightA + sampleB * weightB + sampleC * weightC;
}

float4 tex2Dstoch(Texture2D tex, SamplerState ss, float2 uv){
    //get derivatives to avoid triangular artifacts
    return tex2DstochGrad(tex, ss, uv, ddx(uv), ddy(uv));
}

float4 tex2DstochLOD(Texture2DArray tex, SamplerState ss, float3 uv, float lod){
    //skew the uv to create triangular grid
    float2 skewUV = mul(float2x2 (1.0, 0.0, -0.57735027, 1.15470054), uv * 3.464);

    //vertices on the triangular grid
    int2 vertID = int2(floor(skewUV));

    //barycentric coordinates of uv position
    float3 temp = float3(frac(skewUV), 0);
    temp.z = 1.0 - temp.x - temp.y;
    
    //each vertex on the grid gets an according weight value
    int2 vertA, vertB, vertC;
    float weightA, weightB, weightC;

    //determine which triangle we're in
    if (temp.z > 0.0){
        weightA = temp.z;
        weightB = temp.y;
        weightC = temp.x;
        vertA = vertID;
        vertB = vertID + int2(0, 1);
        vertC = vertID + int2(1, 0);
    }
    else {
        weightA = -temp.z;
        weightB = 1.0 - temp.y;
        weightC = 1.0 - temp.x;
        vertA = vertID + int2(1, 1);
        vertB = vertID + int2(1, 0);
        vertC = vertID + int2(0, 1);
    }	

    //get derivatives to avoid triangular artifacts
    float2 dx = ddx(uv.xy);
    float2 dy = ddy(uv.xy);

    //offset uvs using magic numbers
    float2 randomA = uv + frac(sin(fmod(float2(dot(vertA, float2(127.1, 311.7)), dot(vertA, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    float2 randomB = uv + frac(sin(fmod(float2(dot(vertB, float2(127.1, 311.7)), dot(vertB, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    float2 randomC = uv + frac(sin(fmod(float2(dot(vertC, float2(127.1, 311.7)), dot(vertC, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    
    //get texture samples
    float4 sampleA = MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_GRAD_LOD(tex, ss, float3(randomA, uv.z), dx, dy, lod);
    float4 sampleB = MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_GRAD_LOD(tex, ss, float3(randomB, uv.z), dx, dy, lod);
    float4 sampleC = MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_GRAD_LOD(tex, ss, float3(randomC, uv.z), dx, dy, lod);
    
    //blend samples with weights	
    return sampleA * weightA + sampleB * weightB + sampleC * weightC;
}

float4 tex2Dstoch(Texture2DArray tex, SamplerState ss, float3 uv){
    //skew the uv to create triangular grid
    float2 skewUV = mul(float2x2 (1.0, 0.0, -0.57735027, 1.15470054), uv * 3.464);

    //vertices on the triangular grid
    int2 vertID = int2(floor(skewUV));

    //barycentric coordinates of uv position
    float3 temp = float3(frac(skewUV), 0);
    temp.z = 1.0 - temp.x - temp.y;
    
    //each vertex on the grid gets an according weight value
    int2 vertA, vertB, vertC;
    float weightA, weightB, weightC;

    //determine which triangle we're in
    if (temp.z > 0.0){
        weightA = temp.z;
        weightB = temp.y;
        weightC = temp.x;
        vertA = vertID;
        vertB = vertID + int2(0, 1);
        vertC = vertID + int2(1, 0);
    }
    else {
        weightA = -temp.z;
        weightB = 1.0 - temp.y;
        weightC = 1.0 - temp.x;
        vertA = vertID + int2(1, 1);
        vertB = vertID + int2(1, 0);
        vertC = vertID + int2(0, 1);
    }	

    //get derivatives to avoid triangular artifacts
    float2 dx = ddx(uv.xy);
    float2 dy = ddy(uv.xy);

    //offset uvs using magic numbers
    float2 randomA = uv + frac(sin(fmod(float2(dot(vertA, float2(127.1, 311.7)), dot(vertA, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    float2 randomB = uv + frac(sin(fmod(float2(dot(vertB, float2(127.1, 311.7)), dot(vertB, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    float2 randomC = uv + frac(sin(fmod(float2(dot(vertC, float2(127.1, 311.7)), dot(vertC, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    
    //get texture samples
    float4 sampleA = MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_GRAD(tex, ss, float3(randomA, uv.z), dx, dy);
    float4 sampleB = MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_GRAD(tex, ss, float3(randomB, uv.z), dx, dy);
    float4 sampleC = MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_GRAD(tex, ss, float3(randomC, uv.z), dx, dy);
    
    //blend samples with weights	
    return sampleA * weightA + sampleB * weightB + sampleC * weightC;
}

float4 tex2Dstoch(sampler2D tex, float2 uv){
    //skew the uv to create triangular grid
    float2 skewUV = mul(float2x2 (1.0, 0.0, -0.57735027, 1.15470054), uv * 3.464);

    //vertices on the triangular grid
    int2 vertID = int2(floor(skewUV));

    //barycentric coordinates of uv position
    float3 temp = float3(frac(skewUV), 0);
    temp.z = 1.0 - temp.x - temp.y;
    
    //each vertex on the grid gets an according weight value
    int2 vertA, vertB, vertC;
    float weightA, weightB, weightC;

    //determine which triangle we're in
    if (temp.z > 0.0){
        weightA = temp.z;
        weightB = temp.y;
        weightC = temp.x;
        vertA = vertID;
        vertB = vertID + int2(0, 1);
        vertC = vertID + int2(1, 0);
    }
    else {
        weightA = -temp.z;
        weightB = 1.0 - temp.y;
        weightC = 1.0 - temp.x;
        vertA = vertID + int2(1, 1);
        vertB = vertID + int2(1, 0);
        vertC = vertID + int2(0, 1);
    }	

    //get derivatives to avoid triangular artifacts
    float2 dx = ddx(uv);
    float2 dy = ddy(uv);

    //offset uvs using magic numbers
    float2 randomA = uv + frac(sin(fmod(float2(dot(vertA, float2(127.1, 311.7)), dot(vertA, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    float2 randomB = uv + frac(sin(fmod(float2(dot(vertB, float2(127.1, 311.7)), dot(vertB, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    float2 randomC = uv + frac(sin(fmod(float2(dot(vertC, float2(127.1, 311.7)), dot(vertC, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    
    //get texture samples
    float4 sampleA = tex2Dgrad(tex, randomA, dx, dy);
    float4 sampleB = tex2Dgrad(tex, randomB, dx, dy);
    float4 sampleC = tex2Dgrad(tex, randomC, dx, dy);

    //blend samples with weights
    return sampleA * weightA + sampleB * weightB + sampleC * weightC;
}

void GetStochasticSharpUVs(float2 uv, float sharpness, out float2 uvA, out float2 uvB, out float2 uvC, out float3 weights){
    //skew the uv to create triangular grid
    float2 skewUV = mul(float2x2 (1.0, 0.0, -0.57735027, 1.15470054), uv * 3.464);

    //vertices on the triangular grid
    int2 vertID = int2(floor(skewUV));

    //barycentric coordinates of uv position
    float3 temp = float3(frac(skewUV), 0);
    temp.z = 1.0 - temp.x - temp.y;

    // determine which triangle we're in
    int2 vertA, vertB, vertC;
    if (temp.z > 0.0){
        weights = temp.zyx;
        vertA = vertID;
        vertB = vertID + int2(0, 1);
        vertC = vertID + int2(1, 0);
    }
    else {
        weights = float3(-temp.z, 1.0 - temp.y, 1.0 - temp.x);
        vertA = vertID + int2(1, 1);
        vertB = vertID + int2(1, 0);
        vertC = vertID + int2(0, 1);
    }

    //offset uvs using magic numbers
    uvA = uv + frac(sin(fmod(float2(dot(vertA, float2(127.1, 311.7)), dot(vertA, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    uvB = uv + frac(sin(fmod(float2(dot(vertB, float2(127.1, 311.7)), dot(vertB, float2(269.5, 183.3))), 3.14159)) * 43758.5453);
    uvC = uv + frac(sin(fmod(float2(dot(vertC, float2(127.1, 311.7)), dot(vertC, float2(269.5, 183.3))), 3.14159)) * 43758.5453);

    weights = pow(abs(weights), 1 + 5 * sharpness);
    weights = max(0, weights - 0.02 * sharpness * dot(weights, 1));
    weights /= dot(weights, 1);
}

struct StochasticSharpData {
    float2 uvA;
    float2 uvB;
    float2 uvC;
    float3 weights;
    float2 dx;
    float2 dy;
};

StochasticSharpData GetStochasticSharpData(float2 uv, float2 dx, float2 dy, float sharpness){
    StochasticSharpData sd;
    GetStochasticSharpUVs(uv, sharpness, sd.uvA, sd.uvB, sd.uvC, sd.weights);
    sd.dx = dx;
    sd.dy = dy;
    return sd;
}

StochasticSharpData GetStochasticSharpData(float2 uv, float sharpness){
    //get derivatives to avoid triangular artifacts
    return GetStochasticSharpData(uv, ddx(uv), ddy(uv), sharpness);
}

float4 tex2DstochSharp(Texture2D tex, SamplerState ss, StochasticSharpData sd){
    float4 sampleA = 0;
    float4 sampleB = 0;
    float4 sampleC = 0;
    [branch]
    if (sd.weights.x > 0)
        sampleA = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, ss, sd.uvA, sd.dx, sd.dy);
    [branch]
    if (sd.weights.y > 0)
        sampleB = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, ss, sd.uvB, sd.dx, sd.dy);
    [branch]
    if (sd.weights.z > 0)
        sampleC = MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, ss, sd.uvC, sd.dx, sd.dy);
    return sampleA * sd.weights.x + sampleB * sd.weights.y + sampleC * sd.weights.z;
}

float4 tex2DstochSharp(sampler2D tex, StochasticSharpData sd){
    float4 sampleA = 0;
    float4 sampleB = 0;
    float4 sampleC = 0;
    [branch]
    if (sd.weights.x > 0)
        sampleA = tex2Dgrad(tex, sd.uvA, sd.dx, sd.dy);
    [branch]
    if (sd.weights.y > 0)
        sampleB = tex2Dgrad(tex, sd.uvB, sd.dx, sd.dy);
    [branch]
    if (sd.weights.z > 0)
        sampleC = tex2Dgrad(tex, sd.uvC, sd.dx, sd.dy);
    return sampleA * sd.weights.x + sampleB * sd.weights.y + sampleC * sd.weights.z;
}

float4 tex2DstochSharpGrad(Texture2D tex, SamplerState ss, float2 uv, float2 dx, float2 dy, float sharpness){
    return tex2DstochSharp(tex, ss, GetStochasticSharpData(uv, dx, dy, sharpness));
}

float4 tex2DstochSharp(Texture2D tex, SamplerState ss, float2 uv, float sharpness){
    return tex2DstochSharp(tex, ss, GetStochasticSharpData(uv, sharpness));
}

float4 tex2DstochSharpLOD(Texture2D tex, SamplerState ss, float2 uv, float lod, float sharpness){
    float2 uvA, uvB, uvC;
    float3 weights;
    GetStochasticSharpUVs(uv, sharpness, uvA, uvB, uvC, weights);
    float4 sampleA = 0;
    float4 sampleB = 0;
    float4 sampleC = 0;
    [branch]
    if (weights.x > 0)
        sampleA = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(tex, ss, uvA, lod);
    [branch]
    if (weights.y > 0)
        sampleB = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(tex, ss, uvB, lod);
    [branch]
    if (weights.z > 0)
        sampleC = MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(tex, ss, uvC, lod);
    return sampleA * weights.x + sampleB * weights.y + sampleC * weights.z;
}

float4 tex2DstochSharp(sampler2D tex, float2 uv, float sharpness){
    return tex2DstochSharp(tex, GetStochasticSharpData(uv, sharpness));
}

// From https://bgolus.medium.com/sharper-mipmapping-using-shader-based-supersampling-ed7aadb47bec
float4 tex2Dsuper(Texture2D tex, SamplerState ss, float2 uv){
    float2 dx = ddx(uv);
    float2 dy = ddy(uv);
    float2 uvOffsets = float2(0.125,0.375);
    float4 offsetUV = float4(0,0,0,-0.25);
    
    half4 col = 0;
    offsetUV.xy = uv + uvOffsets.x * dx + uvOffsets.y * dy;
    col += MOCHIE_SAMPLE_TEX2D_SAMPLER_BIAS(tex, ss, offsetUV.xy, offsetUV.w);
    offsetUV.xy = uv - uvOffsets.x * dx - uvOffsets.y * dy;
    col += MOCHIE_SAMPLE_TEX2D_SAMPLER_BIAS(tex, ss, offsetUV.xy, offsetUV.w);
    offsetUV.xy = uv + uvOffsets.y * dx - uvOffsets.x * dy;
    col += MOCHIE_SAMPLE_TEX2D_SAMPLER_BIAS(tex, ss, offsetUV.xy, offsetUV.w);
    offsetUV.xy = uv - uvOffsets.y * dx + uvOffsets.x * dy;
    col += MOCHIE_SAMPLE_TEX2D_SAMPLER_BIAS(tex, ss, offsetUV.xy, offsetUV.w);
    col *= 0.25;

    return col;
}

float4 tex2Dsuper(Texture2D tex, SamplerState ss, float2 uv, float2 dx, float2 dy){
    float2 uvOffsets = float2(0.125,0.375);
    float2 gx = dx * 0.8409;
    float2 gy = dy * 0.8409;

    half4 col = 0;
    col += MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, ss, uv + uvOffsets.x * dx + uvOffsets.y * dy, gx, gy);
    col += MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, ss, uv - uvOffsets.x * dx - uvOffsets.y * dy, gx, gy);
    col += MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, ss, uv + uvOffsets.y * dx - uvOffsets.x * dy, gx, gy);
    col += MOCHIE_SAMPLE_TEX2D_SAMPLER_GRAD(tex, ss, uv - uvOffsets.y * dx + uvOffsets.x * dy, gx, gy);
    col *= 0.25;

    return col;
}

float4 cubic(float v)
{
    float4 n = float4(1.0, 2.0, 3.0, 4.0) - v;
    float4 s = n * n * n;
    float x = s.x;
    float y = s.y - 4.0 * s.x;
    float z = s.z - 4.0 * s.y + 6.0 * s.x;
    float w = 6.0 - x - y - z;
    return float4(x, y, z, w);
}

float4 tex2Dbicubic(Texture2D tex, SamplerState ss, float2 coord, float4 texSize)
{
    coord = coord * texSize.xy - 0.5;
    float fx = frac(coord.x);
    float fy = frac(coord.y);
    coord.x -= fx;
    coord.y -= fy;

    float4 xcubic = cubic(fx);
    float4 ycubic = cubic(fy);

    float4 c = float4(coord.x - 0.5, coord.x + 1.5, coord.y - 0.5, coord.y + 1.5);
    float4 s = float4(xcubic.x + xcubic.y, xcubic.z + xcubic.w, ycubic.x + ycubic.y, ycubic.z + ycubic.w);
    float4 offset = c + float4(xcubic.y, xcubic.w, ycubic.y, ycubic.w) / s;

    float4 sample0 = MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, float2(offset.x, offset.z) * texSize.zw);
    float4 sample1 = MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, float2(offset.y, offset.z) * texSize.zw);
    float4 sample2 = MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, float2(offset.x, offset.w) * texSize.zw);
    float4 sample3 = MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, float2(offset.y, offset.w) * texSize.zw);

    float sx = s.x / (s.x + s.y);
    float sy = s.z / (s.z + s.w);

    return lerp(
        lerp(sample3, sample2, sx),
        lerp(sample1, sample0, sx), sy);
}

float4 tex2DLUT(Texture2D tex, SamplerState ss, float4 texelSize, float2 uv){
    #if defined(SHADER_API_GLES3)
        return MOCHIE_SAMPLE_TEX2D_SAMPLER_LOD(tex, ss, uv, 0);
    #else
        float2 pos = uv * texelSize.zw - 0.5;
        float2 f = frac(pos);
        int2 maxTexel = int2(texelSize.zw) - 1;
        int2 p0 = clamp(int2(floor(pos)), 0, maxTexel);
        int2 p1 = clamp(int2(floor(pos)) + 1, 0, maxTexel);
        float4 row0 = lerp(tex.Load(int3(p0.x, p0.y, 0)), tex.Load(int3(p1.x, p0.y, 0)), f.x);
        float4 row1 = lerp(tex.Load(int3(p0.x, p1.y, 0)), tex.Load(int3(p1.x, p1.y, 0)), f.x);
        return lerp(row0, row1, f.y);
    #endif
}

float4 tex2Dflipbook(Texture2DArray flipbook, SamplerState ss, float2 uv, float speed){
    float width, height;
    uint elements;
    flipbook.GetDimensions(width, height, elements);
    uint index = frac(GetTime().y*speed*(1.0/elements))*elements;
    float3 flipbookUV = float3(uv, index);
    return MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER(flipbook, ss, flipbookUV);
}

float4 tex2DflipbookLOD(Texture2DArray flipbook, SamplerState ss, float2 uv, float speed, float lod){
    float width, height;
    uint elements;
    flipbook.GetDimensions(width, height, elements);
    uint index = frac(GetTime().y*speed*(1.0/elements))*elements;
    float3 flipbookUV = float3(uv, index);
    return MOCHIE_SAMPLE_TEX2DARRAY_SAMPLER_LOD(flipbook, ss, flipbookUV, lod);
}

// Smooth versions based on https://github.com/Error-mdl/ErrorWater/blob/master/shaders/cginc/water_samplers.cginc
float4 tex2DflipbookSmooth(Texture2DArray flipbook, sampler ss, float2 uv, float speed){
    float width, height;
    uint elements;
    flipbook.GetDimensions(width, height, elements);
    uint frame = ((uint)floor(GetTime().y * speed)) % elements;
    uint frame2 = frame == elements - 1 ? 0 : frame + 1;
    float4 sample1 = flipbook.Sample(ss, float3(uv, frame));
    float4 sample2 = flipbook.Sample(ss, float3(uv, frame2));
    return lerp(sample1, sample2, frac(GetTime().y * speed));
}

float4 tex2DflipbookSmoothOffset(Texture2DArray flipbook, sampler ss, float2 uv, float speed, float offset){
    float width, height;
    float elements;
    flipbook.GetDimensions(width, height, elements);
    float frame = fmod(GetTime().y * speed  + offset, elements);
    float frame2 = fmod(ceil(frame), elements);
    float4 sample1 = flipbook.Sample(ss, float3(uv, floor(frame) ));
    float4 sample2 = flipbook.Sample(ss, float3(uv, frame2));
    return lerp(sample1, sample2, frac(frame));
}

float4 tex2DflipbookSmoothStoch(Texture2DArray flipbook, sampler ss, float2 uv, float speed){
    float width, height;
    uint elements;
    flipbook.GetDimensions(width, height, elements);
    uint frame = ((uint)floor(GetTime().y * speed)) % elements;
    uint frame2 = frame == elements - 1 ? 0 : frame + 1;
    float4 sample1 = tex2Dstoch(flipbook, ss, float3(uv, frame));
    float4 sample2 = tex2Dstoch(flipbook, ss, float3(uv, frame2));
    return lerp(sample1, sample2, frac(GetTime().y * speed));
}

float4 tex2DflipbookSmoothLOD(Texture2DArray flipbook, sampler ss, float2 uv, float speed, float lod){
    float width, height;
    uint elements;
    flipbook.GetDimensions(width, height, elements);
    uint frame = ((uint)floor(GetTime().y * speed)) % elements;
    uint frame2 = frame == elements - 1 ? 0 : frame + 1;
    float4 sample1 = flipbook.SampleLevel(ss, float3(uv, frame), lod);
    float4 sample2 = flipbook.SampleLevel(ss, float3(uv, frame2), lod);
    return lerp(sample1, sample2, frac(GetTime().y * speed));
}

float4 tex2DflipbookSmoothStochLOD(Texture2DArray flipbook, sampler ss, float2 uv, float speed, float lod){
    float width, height;
    uint elements;
    flipbook.GetDimensions(width, height, elements);
    uint frame = ((uint)floor(GetTime().y * speed)) % elements;
    uint frame2 = frame == elements - 1 ? 0 : frame + 1;
    float4 sample1 = tex2DstochLOD(flipbook, ss, float3(uv, frame), lod);
    float4 sample2 = tex2DstochLOD(flipbook, ss, float3(uv, frame2), lod);
    return lerp(sample1, sample2, frac(GetTime().y * speed));
}

// edgeRadius is 0-1 property range (default 0.5)
float tex2Dsobel(Texture2D tex, SamplerState ss, float2 uv, float edgeRadius) {
    edgeRadius = lerp(0.0001, 0.005, edgeRadius);
    float2 delta = edgeRadius.xx;
    
    float4 hr = 0;
    float4 vt = 0;
    
    hr += MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, (uv + float2(-1.0, -1.0) * delta));
    hr += MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, (uv + float2( 1.0, -1.0) * delta)) * -1.0;
    hr += MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, (uv + float2(-1.0,  0.0) * delta)) *  2.0;
    hr += MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, (uv + float2( 1.0,  0.0) * delta)) * -2.0;
    hr += MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, (uv + float2(-1.0,  1.0) * delta));
    hr += MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, (uv + float2( 1.0,  1.0) * delta)) * -1.0;
    
    vt += MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, (uv + float2(-1.0, -1.0) * delta));
    vt += MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, (uv + float2( 0.0, -1.0) * delta)) *  2.0;
    vt += MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, (uv + float2( 1.0, -1.0) * delta));
    vt += MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, (uv + float2(-1.0,  1.0) * delta)) * -1.0;
    vt += MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, (uv + float2( 0.0,  1.0) * delta)) * -2.0;
    vt += MOCHIE_SAMPLE_TEX2D_SAMPLER(tex, ss, (uv + float2( 1.0,  1.0) * delta)) * -1.0;
    
    return sqrt(hr * hr + vt * vt);
}

#endif // SAMPLING_INCLUDED