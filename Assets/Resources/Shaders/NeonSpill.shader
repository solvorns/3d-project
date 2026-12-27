Shader "Arena/NeonSpill"
{
    SubShader
    {
        Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            Offset -1, -1
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Varyings
            {
                float4 pos : SV_POSITION;
                float2 offset : TEXCOORD0;
                float3 view : TEXCOORD1;
                half3 tint : COLOR;
            };
            Varyings vert(float4 vertex:POSITION,float2 uv:TEXCOORD0,half4 color:COLOR)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(vertex);
                o.offset=uv;
                o.view=WorldSpaceViewDir(vertex);
                o.tint=color.rgb;
                return o;
            }
            half4 frag(Varyings i):SV_Target
            {
                // Approximate a broad patch of light and a narrower view-dependent glint.
                float3 v=normalize(i.view);
                float r=dot(i.offset,i.offset);
                float along=dot(i.offset,v.xz);
                float side=r-along*along;
                float glow=saturate(1-r);
                float glint=exp2(-40*side)*smoothstep(-.18,.19,along);
                return half4(i.tint*glow*glow*(.36+2.25*glint),0);
            }
            ENDCG
        }
    }
}
