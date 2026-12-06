#ifndef MOCHIE_BICUBIC_INCLUDED
#define MOCHIE_BICUBIC_INCLUDED

#ifndef TEXTURE2D_ARGS
#define TEXTURE2D_ARGS(textureName, samplerName) Texture2D textureName, SamplerState samplerName
#define TEXTURE2D_PARAM(textureName, samplerName) textureName, samplerName
#define SAMPLE_TEXTURE2D(textureName, samplerName, coord2) textureName.Sample(samplerName, coord2)
#endif

float4 SampleTexture2DBicubicFilter(TEXTURE2D_ARGS(tex, smp), float2 coord, float4 texSize){
    float2 dx = ddx(coord);
    float2 dy = ddy(coord);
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

    float4 sample0 = tex.SampleGrad(smp, float2(offset.x, offset.z) * texSize.zw, dx, dy);
    float4 sample1 = tex.SampleGrad(smp, float2(offset.y, offset.z) * texSize.zw, dx, dy);
    float4 sample2 = tex.SampleGrad(smp, float2(offset.x, offset.w) * texSize.zw, dx, dy);
    float4 sample3 = tex.SampleGrad(smp, float2(offset.y, offset.w) * texSize.zw, dx, dy);

    float sx = s.x / (s.x + s.y);
    float sy = s.z / (s.z + s.w);

    return lerp(
        lerp(sample3, sample2, sx),
        lerp(sample1, sample0, sx), sy);
}

bool LightmapBicubicMagnified(float2 size, float2 dx, float2 dy){
    float2 dxTexels = dx * size;
    float2 dyTexels = dy * size;
    return max(dot(dxTexels, dxTexels), dot(dyTexels, dyTexels)) < 1;
}

float4 LightmapBicubicOffsets(float2 uv, float2 size, out float2 weights){
    float2 coord = uv * size - 0.5;
    float2 f = frac(coord);
    coord -= f;

    float4 xcubic = cubic(f.x);
    float4 ycubic = cubic(f.y);

    float4 c = float4(coord.x - 0.5, coord.x + 1.5, coord.y - 0.5, coord.y + 1.5);
    float4 s = float4(xcubic.x + xcubic.y, xcubic.z + xcubic.w, ycubic.x + ycubic.y, ycubic.z + ycubic.w);
    weights = float2(s.x / (s.x + s.y), s.z / (s.z + s.w));
    return (c + float4(xcubic.y, xcubic.w, ycubic.y, ycubic.w) / s) / size.xxyy;
}

float4 SampleLightmapTexBicubic(TEXTURE2D_ARGS(tex, smp), float2 uv){
    float width, height;
    tex.GetDimensions(width, height);
    float2 size = float2(width, height);
    float2 dx = ddx(uv);
    float2 dy = ddy(uv);

    float4 col;
    [branch]
    if (LightmapBicubicMagnified(size, dx, dy)){
        float2 w;
        float4 offset = LightmapBicubicOffsets(uv, size, w);
        float4 sample0 = tex.SampleLevel(smp, offset.xz, 0);
        float4 sample1 = tex.SampleLevel(smp, offset.yz, 0);
        float4 sample2 = tex.SampleLevel(smp, offset.xw, 0);
        float4 sample3 = tex.SampleLevel(smp, offset.yw, 0);
        col = lerp(lerp(sample3, sample2, w.x), lerp(sample1, sample0, w.x), w.y);
    }
    else {
        col = tex.SampleGrad(smp, uv, dx, dy);
    }
    return col;
}

// Unity's half lightmaps (unity_Lightmap, unity_LightmapInd) can be Texture2D<min16float4> on mobile
#if defined(UNITY_COMPILER_HLSLCC) && !defined(SHADER_API_GLCORE)
float4 SampleLightmapTexBicubic(Texture2D<min16float4> tex, SamplerState smp, float2 uv){
    float width, height;
    tex.GetDimensions(width, height);
    float2 size = float2(width, height);
    float2 dx = ddx(uv);
    float2 dy = ddy(uv);

    float4 col;
    [branch]
    if (LightmapBicubicMagnified(size, dx, dy)){
        float2 w;
        float4 offset = LightmapBicubicOffsets(uv, size, w);
        float4 sample0 = tex.SampleLevel(smp, offset.xz, 0);
        float4 sample1 = tex.SampleLevel(smp, offset.yz, 0);
        float4 sample2 = tex.SampleLevel(smp, offset.xw, 0);
        float4 sample3 = tex.SampleLevel(smp, offset.yw, 0);
        col = lerp(lerp(sample3, sample2, w.x), lerp(sample1, sample0, w.x), w.y);
    }
    else {
        col = tex.SampleGrad(smp, uv, dx, dy);
    }
    return col;
}
#endif

#endif
