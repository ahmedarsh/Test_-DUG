Shader "Custom/SnakeLine3D_Triplanar"
{
    Properties
    {
        _MainTex ("Albedo (RGB) Alpha (A)", 2D) = "white" {}
        _BumpMap ("Normal Map", 2D) = "bump" {}
        _Color ("Texture Tint", Color) = (1,1,1,1)
        _SnakeColor ("Snake Base Color", Color) = (1,0,0,1)
        _FinalColor ("Final Color Multiplier", Color) = (1,1,1,1)

        _LightColor ("Light Color", Color) = (1,1,1,1)
        _Gloss ("Gloss", Range(1,128)) = 64
        _Shine ("Shine Intensity", Range(0,3)) = 1
        _RimPower ("Rim Power", Range(1,8)) = 3
        _RimIntensity ("Rim Intensity", Range(0,3)) = 1.5
        _FresnelPower ("Fresnel Power", Range(1,10)) = 4
        _Roundness ("Roundness", Range(0,1)) = 0.8

        _TriplanarScale ("Triplanar Tiling", Range(0.05, 10)) = 1
        _BlendSharpness ("Blend Sharpness", Range(1,16)) = 8
        _NormalScale ("Normal Strength", Range(0,3)) = 2
    }

    SubShader
    {
        Tags
        {
            "Queue"="Geometry"
            "RenderType"="Opaque"
        }

        ZWrite On
        Blend Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0

            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _BumpMap;

            fixed4 _Color;
            fixed4 _SnakeColor;
            fixed4 _FinalColor;
            fixed4 _LightColor;
            float _Gloss;
            float _Shine;
            float _RimPower;
            float _RimIntensity;
            float _FresnelPower;
            float _Roundness;
            float _TriplanarScale;
            float _BlendSharpness;
            float _NormalScale;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
                float3 viewDir : TEXCOORD2;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);

                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = normalize(_WorldSpaceCameraPos - o.worldPos);
                return o;
            }

            float3 SampleTriplanarAlbedo(float3 worldPos, float3 weights)
            {
                float2 uvX = worldPos.zy * _TriplanarScale; // project onto YZ
                float2 uvY = worldPos.xz * _TriplanarScale; // project onto XZ
                float2 uvZ = worldPos.xy * _TriplanarScale; // project onto XY

                float3 cX = tex2D(_MainTex, uvX).rgb;
                float3 cY = tex2D(_MainTex, uvY).rgb;
                float3 cZ = tex2D(_MainTex, uvZ).rgb;

                return cX * weights.x + cY * weights.y + cZ * weights.z;
            }

            float SampleTriplanarAlpha(float3 worldPos, float3 weights)
            {
                float2 uvX = worldPos.zy * _TriplanarScale;
                float2 uvY = worldPos.xz * _TriplanarScale;
                float2 uvZ = worldPos.xy * _TriplanarScale;

                float aX = tex2D(_MainTex, uvX).a;
                float aY = tex2D(_MainTex, uvY).a;
                float aZ = tex2D(_MainTex, uvZ).a;

                return aX * weights.x + aY * weights.y + aZ * weights.z;
            }

            float3x3 MakeTBN(float3 tangent, float3 bitangent, float3 normal)
            {
                return float3x3(tangent, bitangent, normal);
            }

            float3 ApplyNormalMap(float2 uv, float3 tangent, float3 bitangent, float3 normal, float facingSign)
            {
                float3 n = UnpackNormal(tex2D(_BumpMap, uv));
                n.xy *= _NormalScale;
                n.z = sqrt(saturate(1.0 - dot(n.xy, n.xy)));

                float3x3 tbn = MakeTBN(
                    tangent * facingSign,
                    bitangent * facingSign,
                    normal * facingSign
                );
                return normalize(mul(n, tbn));
            }

            float3 SampleTriplanarNormal(float3 worldPos, float3 worldNormal, float3 weights)
            {
                float2 uvX = worldPos.zy * _TriplanarScale;
                float2 uvY = worldPos.xz * _TriplanarScale;
                float2 uvZ = worldPos.xy * _TriplanarScale;

                float signX = worldNormal.x >= 0 ? 1.0 : -1.0;
                float signY = worldNormal.y >= 0 ? 1.0 : -1.0;
                float signZ = worldNormal.z >= 0 ? 1.0 : -1.0;

                float3 nX = ApplyNormalMap(uvX, float3(0,0,1), float3(0,1,0), float3(1,0,0), signX);
                float3 nY = ApplyNormalMap(uvY, float3(1,0,0), float3(0,0,1), float3(0,1,0), signY);
                float3 nZ = ApplyNormalMap(uvZ, float3(1,0,0), float3(0,1,0), float3(0,0,1), signZ);

                float3 blended = nX * weights.x + nY * weights.y + nZ * weights.z;
                return normalize(blended);
            }

            float3 SampleReflection(float3 normal, float3 viewDir)
            {
                float3 refl = reflect(-viewDir, normal);

                float4 encoded0 = UNITY_SAMPLE_TEXCUBE(unity_SpecCube0, refl);
                float3 env0 = DecodeHDR(encoded0, unity_SpecCube0_HDR);

                #ifdef UNITY_SPECCUBE_BLENDING
                    float4 encoded1 = UNITY_SAMPLE_TEXCUBE(unity_SpecCube1, refl);
                    float3 env1 = DecodeHDR(encoded1, unity_SpecCube1_HDR);
                    env0 = lerp(env0, env1, unity_SpecCubeBlending);
                #endif

                return env0;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 absN = abs(i.worldNormal) + 1e-4;
                float3 weights = pow(absN, _BlendSharpness);
                weights /= (weights.x + weights.y + weights.z);

                float3 albedo = SampleTriplanarAlbedo(i.worldPos, weights);
                float alpha = SampleTriplanarAlpha(i.worldPos, weights);
                float3 normal = SampleTriplanarNormal(i.worldPos, i.worldNormal, weights);

                // Lighting
                float3 lightDir = normalize(float3(0.3, 0.8, 0.6));
                float diff = saturate(dot(normal, lightDir));

                // Roundness: intensify rim and specular for 3D bulbous effect
                float roundnessBoost = lerp(1.0, 2.5, _Roundness);
                float adjustedRimPower = _RimPower * (1.0 + _Roundness);
                float adjustedGloss = _Gloss * (1.0 + _Roundness * 0.5);

                // High-gloss specular (sharp white hits)
                float3 halfDir = normalize(lightDir + i.viewDir);
                float spec = pow(saturate(dot(normal, halfDir)), adjustedGloss) * _Shine * roundnessBoost;
                float3 env = SampleReflection(normal, i.viewDir) * _Shine;

                // Rim / Fresnel (intensified by roundness)
                float fresnelTerm = pow(1.0 - saturate(dot(i.viewDir, normal)), _FresnelPower);
                float rim = pow(1.0 - saturate(dot(i.viewDir, normal)), adjustedRimPower) * _RimIntensity * roundnessBoost;

                // Base color: SnakeColor as primary, Color tints the texture
                float3 baseColor = _SnakeColor.rgb * albedo * _Color.rgb;

                // Mix lighting with Fresnel-weighted reflections
                float3 lit = baseColor * diff;
                float3 envMix = lerp(baseColor, env, 0.6 * fresnelTerm);
                float3 finalColor = lerp(lit, envMix, 0.4) + _LightColor.rgb * spec + rim * 0.5;

                finalColor *= _FinalColor.rgb;
                return fixed4(finalColor, alpha * _Color.a);
            }
            ENDCG
        }
    }
}

