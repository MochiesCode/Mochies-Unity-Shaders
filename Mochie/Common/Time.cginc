#ifndef MOCHIE_TIME_INCLUDED
#define MOCHIE_TIME_INCLUDED

#if defined(_TIME_VRCHAT_ON) || defined(_TIME_AUDIOLINK_ON)

    uint _VRChatTimeNetworkMs;

    #if defined(_TIME_AUDIOLINK_ON)
        #include "AudioLink.cginc"
    #endif

    float GetNetworkSeconds(){
        uint ms = _VRChatTimeNetworkMs;
        #if defined(_TIME_AUDIOLINK_ON)
            if (AudioLinkIsAvailable())
                ms = AudioLinkDecodeDataAsUInt(ALPASS_GENERALVU_NETWORK_TIME);
        #endif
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

#else

    float4 GetTime(){
        return _Time;
    }

#endif

#endif
