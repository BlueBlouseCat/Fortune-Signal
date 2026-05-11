Shader "Unlit/SectorMaskSprite"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        
        [Header(Sector Settings)]
        _AngleStart ("Start Angle", Float) = 0
        _AngleEnd ("End Angle", Float) = 90
        _Smoothness ("Edge Smoothness", Range(0, 20)) = 1
        
        [Header(Stencil)]
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255

        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest LEqual
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex   : POSITION;
                float4 color    : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex   : SV_POSITION;
                fixed4 color    : COLOR;
                float2 uv       : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _AngleStart;
            float _AngleEnd;
            float _Smoothness;

            v2f vert(appdata_t v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                o.color = v.color * _Color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * i.color;

                // 1. 将 UV 映射到中心
                float2 uv = i.uv - 0.5;

                // 2. 计算当前 UV 的角度 (0 度在正上方，顺时针增加)
                float angleRad = atan2(uv.x, uv.y);
                float degree = angleRad * 57.29578; // 180 / PI
                if (degree < 0) degree += 360;

                // 3. 对输入的 Start 和 End 进行预处理，确保在 [0, 360) 范围内
                float start = _AngleStart % 360.0;
                if (start < 0) start += 360.0;
                
                float end = _AngleEnd % 360.0;
                if (end < 0) end += 360.0;

                // 4. 计算相对起始角度的距离
                float d = degree - start;
                if (d < 0) d += 360;

                // 5. 计算总跨度
                float totalRange = end - start;
                if (totalRange <= 0) totalRange += 360;

                // 特殊处理：如果输入的原始值差值 >= 360，强制全圆
                if (abs(_AngleEnd - _AngleStart) >= 360.0) totalRange = 360.0;

                // 6. 使用 smoothstep 进行双边缘平滑
                float maskStart = smoothstep(0, _Smoothness, d);
                float maskEnd = smoothstep(totalRange, totalRange - _Smoothness, d);
                
                float mask = maskStart * maskEnd;

                // 7. 处理全圆情况 (避免接缝)
                if (totalRange >= 360.0 - 0.01) mask = 1.0;

                col.a *= mask;
                return col;
            }
            ENDCG
        }
    }
}