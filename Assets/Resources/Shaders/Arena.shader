Shader "Turfquake/Grandstand"
{
    Properties
    {
        _MainTex ("Supporters",2D)="white"{}
        _Print ("Signage",2D)="white"{}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            sampler2D _MainTex,_Print;
            float4 _ThemeA,_ThemeB,_Horizon,_Club;
            struct input {float4 p:POSITION;float2 uv:TEXCOORD0;float2 type:TEXCOORD1;half4 color:COLOR;};
            struct vary {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 color:COLOR;float2 type:TEXCOORD1;float3 world:TEXCOORD2;};
            vary vert(input v)
            {
                vary o;
                o.pos=UnityObjectToClipPos(v.p);
                o.world=v.p.xyz;o.type=v.type;o.uv=v.uv;o.color=v.color;
                return o;
            }
            half4 frag(vary i):SV_Target
            {
                half3 col=i.color.rgb;
                half3 team=i.type.y<.5?_ThemeA.rgb:_ThemeB.rgb;
                float2 uv=i.uv;
                int t=(int)(i.type.x+.5);
                if (t==1)
                {
                    uv.y+=sin(_Time.y*4.5+uv.x*47)*.005;
                    half3 people=tex2D(_MainTex,uv).rgb;
                    half tint=saturate((people.r-people.b-.19)*3.2);
                    col*=lerp(people,team*people.r*1.16,tint)*.49+half3(.022,.031,.070);
                    col*=(1-.37*uv.y);
                    float glint=sin(uv.x*35+54*floor(uv.y*16.0)+_Time.y*3.5);
                    col+=pow(saturate(glint),46)*.055;
                }
                if (t==2)
                {
                    float tick=frac(uv.x+_Time.y*.042);
                    float2 label=float2(saturate(tick*1.3-.15),uv.y);
                    half4 art=tex2D(_Print,float2((label.x*1000)/2048,1-(588+(1-label.y)*166)/2048));
                    col=lerp(team*.35+half3(.026,.03,.088),art.rgb*.87,art.a*step(.118,tick)*step(tick,.88));
                    col+=team*step(.59,frac(uv.x*22-uv.y*.17))*step(.399,abs(tick-.5))*.45;
                    col+=half3(.05,.09,.13)*sin(uv.y*46);
                }
                if(t==3) col*=team;
                if(t==4 || t==5)
                {
                    float id=i.type.y<.5?_Club.x:_Club.y;
                    float2 tc=(float2(4+uv.x*248,4+(1-uv.y)*248)+float2(fmod(id,4)*256+1024,floor(id/4)*256))/2048;
                    tc.y=1-tc.y;
                    half4 badge=tex2D(_Print,tc);
                    col=lerp(col*team*.5,badge.rgb,badge.a);
                }
                if(t==6)
                {
                    float2 grid=frac(uv*float2(10,4));
                    col*=.37+.91*(1-smoothstep(.32,.52,length(grid-.5)));
                }
                float fog=saturate((distance(i.world,_WorldSpaceCameraPos)-22)*.006);
                return half4(lerp(col,lerp(_Horizon.rgb,half3(.12,.205,.395),.72),fog*(t==6?.11:.63)),1);
            }
            ENDCG
        }
    }
}
