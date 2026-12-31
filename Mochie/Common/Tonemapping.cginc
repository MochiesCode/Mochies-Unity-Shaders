#ifndef TONEMAPPING_INCLUDED
#define TONEMAPPING_INCLUDED

// ---------------------------
// ACES
// ---------------------------

// Fit by Stephen Hill
float3 TonemapACES(float3 col){
    col = mul(float3x3(0.59719, 0.35458, 0.04823, 0.07600, 0.90834, 0.01566, 0.02840, 0.13383, 0.83777), col);
    col = (col * (col + 0.0245786) - 0.000090537) / (col * (0.983729 * col + 0.4329510) + 0.238081);
    return saturate(mul(float3x3(1.60475, -0.53108, -0.07367, -0.10208, 1.10813, -0.00605, -0.00327, -0.07276, 1.07602), col));
}

// ---------------------------
// AgX
// ---------------------------

// AgX by Troy Sobotka, fit by Benjamin Wrensch (MIT)
float3 TonemapAgX(float3 col){
    col = mul(float3x3(
        0.842479062253094, 0.0784335999999992, 0.0792237451477643,
        0.0423282422610123, 0.878468636469772, 0.0791661274605434,
        0.0423756549057051, 0.0784336, 0.879142973793104
    ), max(col, 0));
    col = saturate((log2(max(col, 1e-10)) + 12.47393) / 16.5);
    float3 x2 = col * col;
    float3 x4 = x2 * x2;
    col = 15.5 * x4 * x2 - 40.14 * x4 * col + 31.96 * x4 - 6.868 * x2 * col + 0.4298 * x2 + 0.1191 * col - 0.00232;
    col = pow(max(col, 0), 1.2);
    col = max(lerp(dot(col, float3(0.2126, 0.7152, 0.0722)), col, 1.35), 0);
    col = mul(float3x3(
        1.19687900512017, -0.0980208811401368, -0.0990297440797205,
        -0.0528968517574562, 1.15190312990417, -0.0989611768448433,
        -0.0529716355144438, -0.0980434501171241, 1.15107367264116
    ), col);
    return pow(max(col, 0), 2.2);
}

// ---------------------------
// Khronos PBR Neutral
// ---------------------------

float3 TonemapNeutral(float3 col){
    float x = min(col.r, min(col.g, col.b));
    col -= x < 0.08 ? x - 6.25 * x * x : 0.04;
    float peak = max(col.r, max(col.g, col.b));
    float newPeak = 1 - 0.0576 / (peak - 0.52);
    float3 compressed = col * newPeak / peak;
    compressed = lerp(newPeak, compressed, 1 / (0.15 * (peak - newPeak) + 1));
    return peak < 0.76 ? col : compressed;
}

// ---------------------------
// GT7
// ---------------------------

// GT7 Tone Mapping, ported from Polyphony Digital's sample implementation (gt7_tone_mapping.cpp 1.0), SDR mode with ICtCp
//
// MIT License
//
// Copyright (c) 2025 Polyphony Digital Inc.
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

// 1.0 is 100 nits, and SDR's 1.0 is GT's paper white of 250 nits
#define GT7_PEAK 2.5
// The curve's shoulder constants for that peak, and the peak's ICtCp intensity
#define GT7_KA 2.963333
#define GT7_KB -3.373351
#define GT7_KC -0.5395683
#define GT7_PEAK_I 0.6025592

float3 GT7Curve(float3 x){
    float3 toe = 0.538 * pow(max(x, 0) / 0.538, 1.28);
    float3 low = lerp(toe, x, smoothstep(0, 0.538, x));
    float3 shoulder = GT7_KA + GT7_KB * exp(x * GT7_KC);
    return x < 0 ? 0 : (x < 0.444 * GT7_PEAK ? low : shoulder);
}

// Frame buffer values to and from ST 2084 (PQ)
float3 GT7ToPQ(float3 v){
    float3 ym = pow(max(v, 0) * 0.01, 0.1593017578125);
    return pow((0.8359375 + 18.8515625 * ym) / (1 + 18.6875 * ym), 78.84375);
}

float3 GT7FromPQ(float3 n){
    float3 np = pow(saturate(n), 1 / 78.84375);
    float3 l = max(np - 0.8359375, 0) / (18.8515625 - 18.6875 * np);
    return pow(l, 1 / 0.1593017578125) * 100;
}

// Linear Rec.2020
float3 GT7ToICtCp(float3 rgb){
    float3 lms = GT7ToPQ(mul(float3x3(1688, 2146, 262, 683, 2951, 462, 99, 309, 3688), rgb) / 4096);
    return mul(float3x3(2048, 2048, 0, 6610, -13613, 7003, 17933, -17390, -543), lms) / 4096;
}

float3 GT7FromICtCp(float3 ictcp){
    float3 lms = GT7FromPQ(mul(float3x3(1, 0.00860904, 0.11103, 1, -0.00860904, -0.11103, 1, 0.560031, -0.320627), ictcp));
    return max(mul(float3x3(3.43661, -2.50645, 0.0698454, -0.79133, 1.9836, -0.192271, -0.0259499, -0.0989137, 1.12486), lms), 0);
}

// Rec.2020 frame buffer values in, SDR out
float3 ApplyGT7(float3 rgb){
    float3 ucs = GT7ToICtCp(rgb);
    float3 skewed = GT7Curve(rgb);
    float chroma = 1 - smoothstep(0.98, 1.16, ucs.x / GT7_PEAK_I);
    float3 scaled = GT7FromICtCp(float3(GT7ToICtCp(skewed).x, ucs.yz * chroma));
    return min(lerp(skewed, scaled, 0.6), GT7_PEAK) / GT7_PEAK;
}

// Linear Rec.709 in and out, with 1.0 at the paper white
float3 TonemapGT7(float3 col){
    float3 rgb = mul(float3x3(0.6274040, 0.3292820, 0.0433136, 0.0690970, 0.9195400, 0.0113612, 0.0163916, 0.0880132, 0.8955950), max(col, 0)) * GT7_PEAK;
    return max(mul(float3x3(1.6604910, -0.5876411, -0.0728499, -0.1245505, 1.1328999, -0.0083494, -0.0181508, -0.1005789, 1.1187297), ApplyGT7(rgb)), 0);
}

// ---------------------------
// Tonemapping dropdown: None, ACES, AgX, Neutral, GT7
// ---------------------------

float3 Tonemap(float3 col, uint mode){
    [branch]
    if (mode == 1)
        col = TonemapACES(col);
    else if (mode == 2)
        col = TonemapAgX(col);
    else if (mode == 3)
        col = TonemapNeutral(col);
    else if (mode == 4)
        col = TonemapGT7(col);
    return col;
}

#endif
