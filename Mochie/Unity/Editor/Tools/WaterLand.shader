Shader "Hidden/Mochie/WaterLand"
{
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            Blend One One

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            v2f vert (appdata v){
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            float4 frag (v2f i) : SV_Target {
                float3 face = cross(ddx(i.worldPos), ddy(i.worldPos));
                face *= dot(face, i.normal) < 0 ? -1 : 1;
                return face.y > 0 ? 1 : -1;
            }
            ENDCG
        }

        Pass
        {
            Cull Off
            ZWrite Off
            ZTest Always
            BlendOp Max, Min
            Blend One One, One One

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float _WaterLevel;

            struct v2f {
                float4 pos : SV_POSITION;
                float height : TEXCOORD0;
            };

            v2f vert (float4 vertex : POSITION){
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.height = mul(unity_ObjectToWorld, vertex).y;
                return o;
            }

            float4 frag (v2f i) : SV_Target {
                return i.height < _WaterLevel ? float4(i.height, 0, 0, 1e6) : float4(-1e6, 0, 0, i.height);
            }
            ENDCG
        }
    }
}
