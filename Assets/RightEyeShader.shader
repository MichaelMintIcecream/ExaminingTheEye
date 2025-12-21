Shader "Custom/RightEyeShader" {
    Properties {
        _Color ("Color", Color) = (1, 1, 1, 1)
        _MainTex ("Texture", 2D) = "white" {}
        _Contrast ("Contrast", Range(0.0, 5.0)) = 1.0
        _Brightness ("Brightness", Range(-1.0, 1.0)) = 0.0
        _Sharpness ("Sharpness", Range(0.0, 2.0)) = 0.0
    }
    SubShader {
        Tags {
            "RenderType"="Transparent"
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "UnitySinglePassStereoEyeIndex" = "1"
        } // Only for right eye

        LOD 100
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha

        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            struct appdata_t {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f {
                float2 uv : TEXCOORD0;
                float4 pos : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;  // Texture tiling (xy) and offset (zw)
            float4 _MainTex_TexelSize;  // Texel size for sharpness
            float4 _Color;
            float _Contrast;
            float _Brightness;
            float _Sharpness;

            v2f vert (appdata_t v) {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

                o.pos = UnityObjectToClipPos(v.vertex);
                // Apply texture tiling and offset using TRANSFORM_TEX macro
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag (v2f i) : SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

                half4 texColor = tex2D(_MainTex, i.uv);

                // Apply sharpness if enabled
                if (_Sharpness > 0.0)
                {
                    float2 texelSize = _MainTex_TexelSize.xy;

                    // Simple 3x3 sharpening kernel
                    half3 sharp = texColor.rgb * (1.0 + 4.0 * _Sharpness);
                    sharp -= tex2D(_MainTex, i.uv + float2(0, texelSize.y)).rgb * _Sharpness;
                    sharp -= tex2D(_MainTex, i.uv - float2(0, texelSize.y)).rgb * _Sharpness;
                    sharp -= tex2D(_MainTex, i.uv + float2(texelSize.x, 0)).rgb * _Sharpness;
                    sharp -= tex2D(_MainTex, i.uv - float2(texelSize.x, 0)).rgb * _Sharpness;

                    texColor.rgb = sharp;
                }

                // Apply contrast and brightness
                // Contrast formula: (color - 0.5) * contrast + 0.5
                // This pivots around middle gray, so brightness stays constant
                half3 contrasted = ((texColor.rgb - 0.5) * _Contrast) + 0.5 + _Brightness;

                // Apply color tint
                contrasted *= _Color.rgb;

                return half4(contrasted, texColor.a * _Color.a);
            }
            ENDCG
        }
    }
}
