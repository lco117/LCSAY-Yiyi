// 两段式卡通 + 反向外扩描边。内置渲染管线，支持 VR 单通道实例化。
// 描边沿 tangent.xyz 里存的平滑法线外扩（导入时由 YiyiPostprocessor 写入）。
Shader "Yiyi/Toon"
{
    Properties
    {
        _Color ("Color", Color) = (0.302, 0.639, 1, 1)
        _ShadeColor ("Shade Color", Color) = (0.22, 0.49, 0.86, 1)
        _GlossColor ("Gloss Color", Color) = (0.43, 0.70, 1, 1)
        _ShadeStep ("Shade Step", Range(-1, 1)) = 0.12
        _GlossStep ("Gloss Step", Range(0, 1)) = 0.93
        _LightDir ("Light Dir (view space)", Vector) = (-0.40, 0.65, 0.65, 0)
        _OutlineColor ("Outline Color", Color) = (0.09, 0.129, 0.169, 1)
        _OutlineWidth ("Outline Width (m)", Range(0, 0.02)) = 0.007
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" "VRCFallback" = "Toon" }

        Pass
        {
            Name "OUTLINE"
            Cull Front
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            float4 _OutlineColor;
            float _OutlineWidth;

            struct appdata
            {
                float4 vertex : POSITION;
                float4 tangent : TANGENT;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                UNITY_FOG_COORDS(0)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 wn = normalize(UnityObjectToWorldDir(v.tangent.xyz));
                // 跟着模型缩放走，缩小/放大后描边比例不变
                float scale = length(unity_ObjectToWorld._m00_m10_m20);
                wp += wn * _OutlineWidth * scale;
                o.pos = UnityWorldToClipPos(wp);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 c = _OutlineColor;
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }

        Pass
        {
            Name "TOON"
            Tags { "LightMode" = "ForwardBase" }
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            float4 _Color, _ShadeColor, _GlossColor, _LightDir;
            float _ShadeStep, _GlossStep;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 viewN : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                // 打光跟着视角走：从哪边看都是表情包里那种明暗
                o.viewN = mul((float3x3)UNITY_MATRIX_V, UnityObjectToWorldNormal(v.normal));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float d = dot(normalize(i.viewN), normalize(_LightDir.xyz));
                float w = fwidth(d) + 0.015;
                fixed4 c = lerp(_ShadeColor, _Color, smoothstep(_ShadeStep - w, _ShadeStep + w, d));
                c = lerp(c, _GlossColor, smoothstep(_GlossStep - w, _GlossStep + w, d));
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }

        // 投影
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
}
