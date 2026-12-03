// By Mochie

Shader "Hidden/Mochie/Water Map Resolve" {
    SubShader {
        Pass {
            ZTest Always
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            Texture2D<float> _AboveDepth, _BelowDepth;
            float _BelowRange;

            float4 vert(float4 vertex : POSITION) : SV_POSITION {
                return UnityObjectToClipPos(vertex);
            }

            float2 frag(float4 pos : SV_POSITION) : SV_Target {
                int3 c = int3((int2)pos.xy, 0);
                float above = _AboveDepth.Load(c);
                float below = _BelowDepth.Load(c);
                #if defined(UNITY_REVERSED_Z)
                    above = 1 - above;
                    below = 1 - below;
                #endif
                return float2(above < 1, below < 1 ? below * _BelowRange : 65504);
            }
            ENDCG
        }

        // One of the sky's directions: its share where nothing above the surface is in the way
        Pass {
            ZTest Always
            ZWrite Off
            Cull Off
            Blend One One
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            Texture2D<float> _AboveDepth;
            float _SkyWeight;

            float4 vert(float4 vertex : POSITION) : SV_POSITION {
                return UnityObjectToClipPos(vertex);
            }

            float frag(float4 pos : SV_POSITION) : SV_Target {
                float above = _AboveDepth.Load(int3((int2)pos.xy, 0));
                #if defined(UNITY_REVERSED_Z)
                    above = 1 - above;
                #endif
                return above < 1 ? 0 : _SkyWeight;
            }
            ENDCG
        }

        // Inside a caster: straight up from the surface, the lowest face there faces up (a top), before any face facing down
        Pass {
            ZTest Always
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            Texture2D<float> _UpFacing, _DownFacing;

            float4 vert(float4 vertex : POSITION) : SV_POSITION {
                return UnityObjectToClipPos(vertex);
            }

            float frag(float4 pos : SV_POSITION) : SV_Target {
                int3 c = int3((int2)pos.xy, 0);
                float up = _UpFacing.Load(c);
                float down = _DownFacing.Load(c);
                #if defined(UNITY_REVERSED_Z)
                    up = 1 - up;
                    down = 1 - down;
                #endif
                return up < down;
            }
            ENDCG
        }
    }
}
