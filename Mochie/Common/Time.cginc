#ifndef MOCHIE_TIME_INCLUDED
#define MOCHIE_TIME_INCLUDED

#if defined(_TIME_VRCHAT_ON) || defined(_TIME_AUDIOLINK_ON)

    uint _VRChatTimeNetworkMs;

    #if defined(_TIME_AUDIOLINK_ON)
        #include "AudioLink.cginc"
    #endif

    uint GetNetworkMs(){
        uint ms = _VRChatTimeNetworkMs;
        #if defined(_TIME_AUDIOLINK_ON)
            if (AudioLinkIsAvailable())
                ms = AudioLinkDecodeDataAsUInt(ALPASS_GENERALVU_NETWORK_TIME);
        #endif
        return ms;
    }

    float GetNetworkSeconds(){
        uint ms = GetNetworkMs();
        return ms != 0 ? (ms % 3600000u) * 0.001 : _Time.y;
    }

    #if defined(NETWORK_TIME_INTERPOLATED) && defined(SHADER_STAGE_FRAGMENT)
        static float networkSeconds;
    #else
        static float networkSeconds = GetNetworkSeconds();
    #endif

    void SetNetworkTime(float t){
        networkSeconds = t;
    }

    float4 GetTime(){
        float t = networkSeconds;
        return float4(t * 0.05, t, t * 2, t * 3);
    }

    // The time starts over every hour. These don't jump when it does
    static uint networkHours = GetNetworkMs() / 3600000u;

    // Between two times that are near each other
    float GetSecondsBetween(float from, float to){
        return to - from < -1800 ? to - from + 3600 : to - from;
    }

    // How far something has turned without its whole turns, now or just before. Rate is in turns a second
    float3 GetTurns(float3 rate, float time){
        uint hours = networkHours - (time > networkSeconds + 1800 ? 1u : 0u);
        // Whole numbers drop the whole turns when they overflow
        uint3 before = (uint3)(frac(rate * 3600) * 4294967296.0) * hours;
        return frac(before / 4294967296.0 + rate * time);
    }

    // For noise, which can run backwards
    float GetFoldedTime(){
        return abs(networkSeconds - 1800);
    }

#else

    float4 GetTime(){
        return _Time;
    }

    float GetSecondsBetween(float from, float to){
        return to - from;
    }

    float3 GetTurns(float3 rate, float time){
        return frac(rate * time);
    }

    float GetFoldedTime(){
        return _Time.y;
    }

#endif

#endif
