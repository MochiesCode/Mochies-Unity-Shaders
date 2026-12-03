#ifndef RGB_SUBPIXEL_INCLUDED
#define RGB_SUBPIXEL_INCLUDED

float2 GetImageUV(float2 uvMesh){
    float2 uv = uvMesh * _MainTex_ST.xy + _MainTex_ST.zw;
    #if !defined(SHADER_API_MOBILE) && !defined(_FLIPBOOK_MODE)
        if (_IsAVProInput == 1){
            uv.y = 1-uv.y;
        }
    #endif
    return uv + frac(GetTime().y * _UVScroll * 0.1);
}

float2 GetPatternUV(float2 uvMesh){
    return (uvMesh * _texcoord2_ST.xy + _texcoord2_ST.zw) * _RGBSubPixelTex_ST.xy + _RGBSubPixelTex_ST.zw;
}

void GetLEDVertex(float2 uvMesh, out float4 uv, out float4 led){
    uv.xy = uvMesh;
    float2 pattern = _RGBSubPixelTex_ST.xy * _texcoord2_ST.xy;
    led.xy = _MainTex_ST.xy / (abs(pattern) > 0.0001 ? pattern : 0.0001);
    #if !defined(SHADER_API_MOBILE) && !defined(_FLIPBOOK_MODE)
        if (_IsAVProInput == 1){
            led.y = -led.y;
        }
    #endif
    uv.zw = GetImageUV(uvMesh) + 0.5 * led.xy;

    #if defined(_FLIPBOOK_MODE)
        float width, height, elements;
        _Flipbook.GetDimensions(width, height, elements);
        float2 texSize = float2(width, height);
        led.w = floor(frac(GetTime().y*_FPS*(1/elements))*elements);
    #else
        float2 texSize = _MainTex_TexelSize.zw;
        led.w = 0;
    #endif
    float2 texels = abs(led.xy) * texSize;
    led.z = max(texels.x * texels.x, texels.y * texels.y);
}

float3 SampleLEDImage(float4 uv, float4 led){
    float2 center = uv.zw - frac(GetPatternUV(uv.xy)) * led.xy;
    #if defined(_FLIPBOOK_MODE)
        float2 texSize = _Flipbook_TexelSize.zw;
    #else
        float2 texSize = _MainTex_TexelSize.zw;
    #endif
    float2 dx = ddx(uv.zw) * texSize;
    float2 dy = ddy(uv.zw) * texSize;
    float lod = 0.5 * log2(max(led.z, max(dot(dx, dx), dot(dy, dy))));

    #if defined(_FLIPBOOK_MODE)
        float4 e = UNITY_SAMPLE_TEX2DARRAY_LOD(_Flipbook, float3(center, led.w), lod);
    #else
        float4 e = tex2Dlod(_MainTex, float4(center, 0, lod));
        [branch]
        if (_IsAVProInput > 0)
            e.rgb = pow(max(e.rgb, 0), 2.2);
    #endif

    [branch]
    if (_BoostAmount != 1){
        float boost = smoothstep(min(_BoostThreshold, 0.999), 1, max(e.r, max(e.g, e.b)));
        e.rgb *= lerp(1, _BoostAmount, boost);
    }
    return e.rgb;
}

float3 GetLEDEmissionScale(){
    float3 coverage = tex2Dlod(_RGBSubPixelTex, float4(0, 0, 0, 16)).rgb;
    float maxCoverage = max(coverage.r, max(coverage.g, coverage.b));
    float3 balance = coverage > maxCoverage * 0.25 ? maxCoverage / max(coverage, 1e-5) : 1;
    return balance * _EmissionIntensity * _Color;
}

float3 GetLEDEmission(float3 image, float2 uvMesh, float3 scale, float3 viewDir, float3 worldNormal, out float alpha){
    float4 rgbTexSample = tex2D(_RGBSubPixelTex, GetPatternUV(uvMesh));
    float3 rgbpixel = rgbTexSample.rgb;
    alpha = rgbTexSample.a;

    float backlight = dot(rgbpixel, 0.5) * 0.005 * _Backlight;
    float3 pixelValue = (2 * image + backlight) * rgbpixel * scale;

    float VdotN = dot(viewDir, worldNormal);
    return pixelValue * saturate(VdotN * 1.2);
}

#endif
