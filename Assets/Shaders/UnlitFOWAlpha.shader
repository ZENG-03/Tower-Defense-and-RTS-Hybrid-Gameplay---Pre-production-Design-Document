Shader "Custom/UnlitFOWAlpha"
{
    Properties
    {
        _MainTex ("FOW Texture", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _VisibleAlpha ("Visible Alpha", Range(0,1)) = 0.0
        _ExploredAlpha ("Explored Alpha", Range(0,1)) = 0.5
        _HiddenAlpha ("Hidden Alpha", Range(0,1)) = 1.0
        _Smooth ("Edge Smooth", Range(0,0.5)) = 0.05
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 100
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex; float4 _MainTex_ST;
            fixed4 _Tint; float _VisibleAlpha; float _ExploredAlpha; float _HiddenAlpha; float _Smooth;

            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; };
            v2f vert(appdata v){ v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = TRANSFORM_TEX(v.uv,_MainTex); return o; }

            fixed4 frag(v2f i):SV_Target
            {
                fixed g = tex2D(_MainTex,i.uv).r; // 0,0.5,1
                // 插值平滑边缘：假设 0.25~0.75 做平滑
                float a;
                if(g >= 0.99) a = _VisibleAlpha; // 当前可见
                else if(g >= 0.49 && g < 0.99) // explored band
                {
                    // 在 0.5 附近做一点平滑
                    float t = saturate(abs(g - 0.5)/_Smooth);
                    a = lerp(_ExploredAlpha, _VisibleAlpha, 1-t);
                }
                else // hidden
                {
                    // 在 0 附近对隐藏与探索边缘平滑
                    float t2 = saturate(g/_Smooth);
                    float mid = lerp(_HiddenAlpha,_ExploredAlpha,t2);
                    a = mid;
                }
                return fixed4(_Tint.rgb, a);
            }
            ENDCG
        }
    }
}

