// 眼睛表情：4 列 8 行图集，改 _Expression 换表情（序号同 YiyiMood 说明里的表情表）。
Shader "Yiyi/Eyes"
{
    Properties
    {
        _MainTex ("Expression Atlas (4x8)", 2D) = "black" {}
        _Expression ("Expression", Float) = 0
        _Look ("Look (animation)", Vector) = (0, 0, 0, 0)
        _Gaze ("Gaze (script)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" "VRCFallback" = "UnlitTransparent" }
        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Expression;
            float4 _Look, _Gaze;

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
                // 换成格内 0..1 坐标，片元里再映射到图集
                o.uv = (v.uv - float2(0, 0.875)) * float2(4, 8);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // _Look 的单位是模型米：+x 向观众右边看，+y 向上看
                float2 p = i.uv - clamp(_Look.xy + _Gaze.xy, -0.02, 0.02) * float2(1 / 0.256, 1 / 0.128);
                float e = floor(_Expression + 0.5);
                float2 cell = float2(fmod(e, 4.0), 7.0 - floor(e / 4.0));
                fixed4 c = tex2D(_MainTex, (saturate(p) + cell) * float2(0.25, 0.125),
                                 ddx(i.uv) * float2(0.25, 0.125), ddy(i.uv) * float2(0.25, 0.125));
                c.a *= step(0, p.x) * step(p.x, 1) * step(0, p.y) * step(p.y, 1);
                UNITY_APPLY_FOG(i.fogCoord, c);
                return c;
            }
            ENDCG
        }
    }
}
