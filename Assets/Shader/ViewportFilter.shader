Shader "Unlit/ViewportFilter"
{
    Properties
    {
        _MainTex ("Overlay Texture (叠加纹理)", 2D) = "white" {}
        _Intensity ("Intensity (强度)", Range(0, 1)) = 1.0
    }
    SubShader
    {
        // 设置为透明队列，并在所有物体之后渲染
        Tags { "RenderType"="Transparent" "Queue"="Transparent+100" "IgnoreProjector"="True" }
        
        // 正片叠底混合模式 (Result = SourceColor * DestColor)
        Blend DstColor Zero
        
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            fixed _Intensity;

            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                // 采样叠加纹理
                fixed4 tex = tex2D(_MainTex, i.uv);
                
                // 强度插值：白色(1,1,1,1)乘以场景颜色不会产生变化
                return lerp(fixed4(1, 1, 1, 1), tex, _Intensity);
            }
            ENDCG
        }
    }
}
