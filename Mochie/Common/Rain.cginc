#ifndef MOCHIE_RAIN_INCLUDED
#define MOCHIE_RAIN_INCLUDED

#include "Utilities.cginc"

float3 tex2DnormalSmooth(sampler2D tex, float2 uv, float4 uvdd, float strength){
    float offset = 0.15;
    offset = pow(offset, 3) * 0.1;
    float2 offsetU = float2(uv.x + offset, uv.y);
    float2 offsetV = float2(uv.x, uv.y + offset);

    float normalSample = smoothstep(0.15, 1, tex2Dgrad(tex, uv, uvdd.xy, uvdd.zw));
    float uSample = smoothstep(0.15, 1, tex2Dgrad(tex, offsetU, uvdd.xy, uvdd.zw));
    float vSample = smoothstep(0.15, 1, tex2Dgrad(tex, offsetV, uvdd.xy, uvdd.zw));

    float3 va = float3(1, 0, (uSample - normalSample) * strength);
    float3 vb = float3(0, 1, (vSample - normalSample) * strength);
    return normalize(cross(va, vb));
}

float2 GetDropletFlipbookUV(float2 uv, float columns, float rows, float speed){
    float tile = fmod(trunc(GetTime().y * speed), columns * rows);
    float2 tileCount = float2(1.0, 1.0) / float2(columns, rows);
    float row = floor(tile * tileCount.x);
    float2 frame = abs(float2(tile - columns * row, rows - (row + 1)));
    return (uv + frame) * tileCount;
}

float3 GetDropletFlipbookNormal(sampler2D sheet, float2 uv, float4 uvGrad, float columns, float rows, float speed, float strength, float mask, out float flipbookBase){
    float2 flipUV = GetDropletFlipbookUV(frac(uv), columns, rows, speed);
    float4 uvdd = uvGrad / float2(columns, rows).xyxy;
    flipbookBase = tex2Dgrad(sheet, flipUV, uvdd.xy, uvdd.zw).g * mask;
    return tex2DnormalSmooth(sheet, flipUV, uvdd, strength * mask);
}

// Based on https://www.toadstorm.com/blog/?p=742
void ApplyDynamicDroplets(sampler2D dropletTex, float2 uv, float4 uvGrad, float amount, float strength, float speed, float mask, inout float3 rainNormal, inout float flipbookBase){
    if (amount > 0){
        float4 dropletMask = tex2Dgrad(dropletTex, uv, uvGrad.xy * 0.5, uvGrad.zw * 0.5);
        float3 dropletMaskNormal = UnpackScaleNormal(float4(dropletMask.rg,1,1), strength*2*mask);
        float droplets = Remap(dropletMask.b, 0, 1, -1, 1);
        droplets += (GetTime().y*(speed/200.0));
        droplets = frac(droplets);
        droplets = dropletMask.a - droplets;
        droplets = Remap(droplets, 1-amount, 1, 0, 1);
        float dropletRough = smoothstep(0, 0.1, droplets);
        droplets = smoothstep(0, 0.4, droplets);
        // flipbookBase = smoothstep(0, 0.1, flipbookBase);
        flipbookBase = saturate(flipbookBase + dropletRough);
        rainNormal = lerp(rainNormal, dropletMaskNormal, droplets);
    }
}

float3 Get1RippleNormal(float2 uv, float2 center, float time, float scale, float strength, float size, float density){
    float2 ray = normalize(uv - center);
    float x = scale * length(uv - center) / (0.5*UNITY_PI);
    float dx = 0.01;
    float fx = min(x, size);
    float falloff = (0.5 * cos(UNITY_PI * fx / size) + 0.5);

    x -= time;
    float s, c;
    sincos(x, s, c);
    float c2 = c * c;
    float cos5x = c * (16.0 * c2 * c2 - 20.0 * c2 + 5.0);
    float sin5x = s * (16.0 * c2 * c2 - 12.0 * c2 + 1.0);
    float slope = -(5.0 * sin5x * c + cos5x * s);
    float dy = falloff * slope * dx * (abs(x) < density);
    float3 normal = float3(ray*(-dy), dx/strength);
    //normal = 0.5 + 0.5 * normal;
    normal = normalize(normal);
    return normal;
}

float2 N22(float2 p){
    float3 a = frac(p.xyx * float3(123.34, 234.34, 345.65));
    a += dot(a, a + 34.34);
    return frac(float2(a.x * a.y, a.y * a.z));
}

float2 N11(float2 p){
    float3 a = frac(p.xxx * float3(123.34, 234.34, 345.65));
    a += dot(a, a + 34.34);
    return frac((a.x * a.y * a.z));
}

float3 GetCellRippleNormal(float2 uv, float2 cell, float strength, float speed, float size, float density){
    float noise = N11(dot(cell, float2(0.713323, 5.139274)));
    float time = 13 * frac(speed * (GetTime().x + 2*noise)) - 4.0;
    float3 normal = float3(0, 0, strength > 0 ? 1 : -1);
    [branch]
    if (abs(time - 0.5 * size) < 0.5 * size + density){
        float2 center = cell + N22(cell);
        float x = 10.0 * length(uv - center) / (0.5*UNITY_PI);
        [branch]
        if (abs(x - time) < density && x < size)
            normal = Get1RippleNormal(uv, center, time, 10.0, strength, size, density);
    }
    return normal;
}

float3 GetRipplesNormal(float2 uv, float4 uvGrad, float scale, float strength, float speed, float size, float density){
    float footprint = max(length(uvGrad.xy), length(uvGrad.zw)) * scale;
    strength *= 1 - smoothstep(0.04, 0.08, footprint);
    float3 normals = float3(0,0,1);
    if (strength != 0){
        float2 uv_scaled = uv * scale;
        float2 cell0 = floor(uv_scaled);
        float2 upperHalf = step(0.5, uv_scaled - cell0);
        float2 nearCell = cell0 + upperHalf - 1;
        float2 farCell = cell0 + 1 - 2 * upperHalf;
        [unroll]
        for (int y = 0; y <= 1; y++){
            [unroll]
            for (int x = 0; x <= 1; x++)
                normals += GetCellRippleNormal(uv_scaled, nearCell + float2(x, y), strength, speed, size, density);
        }
        [branch]
        if (size > 10.0 / UNITY_PI){
            normals += GetCellRippleNormal(uv_scaled, float2(farCell.x, nearCell.y), strength, speed, size, density);
            normals += GetCellRippleNormal(uv_scaled, float2(farCell.x, nearCell.y + 1), strength, speed, size, density);
            normals += GetCellRippleNormal(uv_scaled, farCell, strength, speed, size, density);
            normals += GetCellRippleNormal(uv_scaled, float2(nearCell.x, farCell.y), strength, speed, size, density);
            normals += GetCellRippleNormal(uv_scaled, float2(nearCell.x + 1, farCell.y), strength, speed, size, density);
        }
        else {
            normals.z += strength > 0 ? 5 : -5;
        }
    }
    return normalize(normals);
}

#endif