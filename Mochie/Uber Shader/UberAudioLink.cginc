#include "../Common/AudioLink.cginc"

float RemapAudioLinkBand(float level, float remapMin, float remapMax){
    return Remap(level, _AudioLinkRemapMin, _AudioLinkRemapMax, remapMin, remapMax);
}

float GetAudioLinkBand(audioLinkData al, int band, float remapMin, float remapMax){
    float4 bands = float4(al.bass, al.lowMid, al.upperMid, al.treble);
    return RemapAudioLinkBand(bands[band], remapMin, remapMax);
}

void InitializeAudioLink(inout audioLinkData al){
    al.textureExists = AudioLinkIsAvailable();
    if (al.textureExists){
        al.bass = AudioLinkData(ALPASS_AUDIOBASS).r;
        al.lowMid = AudioLinkData(ALPASS_AUDIOLOWMIDS).r;
        al.upperMid = AudioLinkData(ALPASS_AUDIOHIGHMIDS).r;
        al.treble = AudioLinkData(ALPASS_AUDIOTREBLE).r;
    }
}

float GetAudioLinkBandHistory(int band, float time, float remapMin, float remapMax){
    float level = 0;
    [branch]
    if (AudioLinkIsAvailable())
        level = AudioLinkLerp(float2(saturate(time) * 127, band)).r;
    return RemapAudioLinkBand(level, remapMin, remapMax);
}

void ApplyVisualizers(float2 uv, inout float3 col){
    if (_OscilloscopeStrength > 0){
        bool marginL = uv.x > _OscilloscopeMarginLR.x;
        bool marginR = uv.x < _OscilloscopeMarginLR.y;
        bool marginT = uv.y < _OscilloscopeMarginTB.x;
        bool marginB = uv.y > _OscilloscopeMarginTB.y;

        if (marginL && marginR && marginT && marginB){
            float2 ouv = ScaleOffsetRotateUV(uv, _OscilloscopeScale, _OscilloscopeOffset, _OscilloscopeRot);
            float texSample = AudioLinkLerpMultiline(ALPASS_WAVEFORM + float2(200. * ouv.x, 0)).r;
            float3 oscilloscope = clamp(1 - 50 * abs(texSample - ouv.y* 2. + 1), 0, 1);
            oscilloscope *= _OscilloscopeCol.rgb * _OscilloscopeCol.a * _OscilloscopeStrength * _AudioLinkStrength;
            col += oscilloscope;
        }
    }
}
