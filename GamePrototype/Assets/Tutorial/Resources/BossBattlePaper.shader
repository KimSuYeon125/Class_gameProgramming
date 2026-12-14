Shader "GamePrototype/Boss Battle Paper"
{
    Properties
    {
        [PerRendererData] _MainTex ("Watercolor paper", 2D) = "white" {}
        _Chaos ("Chaos palette", Float) = 0
    }

    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Chaos;

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(appdata_img input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                return output;
            }

            fixed4 frag(Varyings input) : SV_Target
            {
                float4 paper = tex2D(_MainTex, input.uv);
                #ifndef UNITY_COLORSPACE_GAMMA
                    paper.rgb = LinearToGammaSpace(paper.rgb);
                #endif

                // Preserve the original washes: blue bands become violet, pink bands become plum.
                float warmth = smoothstep(-0.24, 0.04, paper.r - paper.b);
                float brightness = dot(paper.rgb, float3(0.299, 0.587, 0.114));
                float3 erven = lerp(float3(0.47, 0.34, 0.72), float3(0.69, 0.32, 0.59), warmth);
                float3 chaos = lerp(float3(0.30, 0.12, 0.22), float3(0.65, 0.23, 0.30), warmth);
                float3 color = saturate(lerp(erven, chaos, _Chaos) + (brightness - 0.91) * 0.67);

                #ifndef UNITY_COLORSPACE_GAMMA
                    color = GammaToLinearSpace(color);
                #endif
                return fixed4(color, paper.a);
            }
            ENDCG
        }
    }
}
