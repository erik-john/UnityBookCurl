Shader "BookCurlSample/Paper"
{
    Properties
    {
        _MainTex ("Paper Texture", 2D) = "white" {}
        _Tint ("Tint", Color) = (1,1,1,1)
        _ShowGrid ("Show Mesh Grid", Float) = 0
        _GridSize ("Mesh Columns / Rows", Vector) = (36,44,0,0)
        _ShadeStrength ("Directional Shading", Range(0,1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Cull Back
            ZWrite On
            ZTest LEqual
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST, _Tint, _GridSize;
            float _ShowGrid, _ShadeStrength;
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 normal : TEXCOORD1; };
            v2f vert(appdata v)
            {
                v2f o; o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                fixed4 col = tex2D(_MainTex, i.uv) * _Tint;
                float facing = abs(dot(normalize(i.normal), normalize(float3(-0.33, 0.94, -0.16))));
                col.rgb *= 1.0 - _ShadeStrength * (1.0 - facing);
                // UV grid follows actual mesh subdivision and is hidden by default.
                float2 cell = abs(frac(i.uv * _GridSize.xy + 0.5) - 0.5);
                float line = 1.0 - smoothstep(0.018, 0.05, min(cell.x, cell.y));
                col.rgb = lerp(col.rgb, col.rgb * float3(0.64,0.59,0.50), line * saturate(_ShowGrid) * 0.65);
                col.a = 1;
                return col;
            }
            ENDCG
        }
    }
    Fallback "Unlit/Texture"
}
