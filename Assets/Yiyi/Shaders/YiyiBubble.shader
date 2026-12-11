// 头顶气泡：始终竖直地朝向观看者。图集竖排 8 行，_Row 选第几行（从上往下数，0 起）。
Shader "Yiyi/Bubble"
{
    Properties
    {
        _MainTex ("Bubbles (1x8)", 2D) = "black" {}
        _Row ("Row", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "IgnoreProjector" = "True" "DisableBatching" = "True" "VRCFallback" = "Hidden" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Row;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 center = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
                // VR 里两只眼用同一个朝向，不然文字会重影
                #if defined(USING_STEREO_MATRICES)
                float3 cam = (unity_StereoWorldSpaceCameraPos[0] + unity_StereoWorldSpaceCameraPos[1]) * 0.5;
                #else
                float3 cam = _WorldSpaceCameraPos;
                #endif
                float3 forward = center - cam;
                forward.y = 0;
                forward = normalize(forward + float3(0, 0, 1e-5));
                float3 right = normalize(cross(float3(0, 1, 0), forward));
                float width = length(unity_ObjectToWorld._m00_m10_m20);
                float height = length(unity_ObjectToWorld._m01_m11_m21);
                float3 wp = center + right * v.vertex.x * width + float3(0, v.vertex.y * height, 0);
                o.pos = UnityWorldToClipPos(wp);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float row = floor(_Row + 0.5);
                float2 uv = float2(i.uv.x, (7 - row + i.uv.y) / 8);
                return tex2D(_MainTex, uv);
            }
            ENDCG
        }
    }
}
