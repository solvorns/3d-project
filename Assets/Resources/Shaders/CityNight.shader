Shader "Arena/CityNight"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct Varyings { float4 pos : SV_POSITION; float3 ray : TEXCOORD0; };
            Varyings vert(float4 vertex : POSITION)
            {
                Varyings o;
                o.pos=UnityObjectToClipPos(vertex);
                o.ray=vertex.xyz;
                return o;
            }

            float hash(float2 p)
            {
                float3 n=frac(p.xyx*float3(.1031,.1030,.0973));
                n+=dot(n,n.yzx+33.33);
                return frac((n.x+n.y)*n.z);
            }

            // Wrap the lots around the horizon. Each tower has a narrower crown.
            float3 city(float3 sky,float2 uv,float lots,float height,float haze)
            {
                float x=uv.x*lots;
                float lot=floor(x);
                float seed=hash(float2(lot,lots));
                float h=height*(.26+.74*seed*seed);
                float dx=abs(frac(x)-.5);
                float top=h-height*.07*step(.24,dx);
                if(dx>.34+seed*.14 || uv.y>top) return sky;
                float face=step(.64,frac(x));
                float3 wall=lerp(float3(.006,.004,.036),float3(.038,.013,.105),haze);
                wall+=float3(.016,.006,.035)*face;
                float2 grid=float2(x*8,uv.y*lots*1.25);
                float2 cell=abs(frac(grid)-.5);
                float lit=step(.91,hash(floor(grid)))*step(cell.x,.18)*step(cell.y,.21);
                float3 light=lerp(float3(.65,.009,.64),float3(.025,.34,.92),step(.71,seed));
                return wall+light*lit*(1-haze*.75);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 d=normalize(i.ray);
                float2 uv=float2(atan2(d.x,d.z)/6.2831853+.5,d.y);
                float3 sky=lerp(float3(.09,.009,.28),float3(.004,.012,.066),smoothstep(.0,.56,d.y));
                float moon=distance(d,normalize(float3(1,.48,.56)));
                sky+=float3(.025,.15,.55)*exp(-moon*12);
                sky+=float3(1.3,3,4)*(1-smoothstep(.031,.033,moon));
                sky=city(sky,uv,119,.29,.85);
                sky=city(sky,uv,76,.38,.15);
                sky=lerp(float3(.018,.014,.078),sky,smoothstep(-.075,.12,d.y));
                sky+=float3(.14,.004,.29)*exp(-abs(d.y-.055)*14);
                return half4(sky,1);
            }
            ENDCG
        }
    }
}
