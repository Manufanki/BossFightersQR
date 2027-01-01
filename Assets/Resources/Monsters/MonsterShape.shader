// Plain coloured triangles, and a second pass that makes a picture of them with a transparent background.
Shader "Hidden/MonsterShape"
{
    Properties { _MainTex ("Picture", 2D) = "black" {} }
    SubShader
    {
        Cull Off
        ZTest Always
        ZWrite Off

        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Point { float4 position : POSITION; float4 color : COLOR; };
            struct Pixel { float4 position : SV_POSITION; float4 color : COLOR; };

            Pixel vert(Point input)
            {
                Pixel output;
                output.position = UnityObjectToClipPos(input.position);
                output.color = input.color;
                #ifndef UNITY_COLORSPACE_GAMMA
                output.color.rgb = GammaToLinearSpace(input.color.rgb);
                #endif
                return output;
            }

            float4 frag(Pixel input) : SV_Target { return input.color; }
            ENDHLSL
        }

        // Blending has multiplied the colours with their opacity. Pictures want them as they were.
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;

            float4 frag(v2f_img input) : SV_Target
            {
                float4 color = tex2D(_MainTex, input.uv);
                return float4(color.rgb / max(color.a, 0.001), color.a);
            }
            ENDHLSL
        }
    }
}
