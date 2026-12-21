Shader "Turfquake/Turf"
{
    Properties
    {
        _MainTex ("Field markings",2D)="black"{}
        _Noise ("Fiber",2D)="gray"{}
        _Badge ("Brand",2D)="white"{}
        _Home ("Home",Color)=(1,.1,.02,1)
        _Away ("Away",Color)=(0,.2,1,1)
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
            sampler2D _MainTex,_Noise,_Badge;
            half3 _Home, _Away;
            float4 _Lines, _Light;
            float4 _Spots[14];
            struct vary { float4 vertex:SV_POSITION; float2 p:TEXCOORD0; };
            vary vert(float4 position:POSITION)
            {
                vary o;
                o.vertex=UnityObjectToClipPos(position);
                o.p=position.xz;
                return o;
            }
            half4 frag(vary i):SV_Target
            {
                float2 p=i.p;
                float x=abs(p.x);
                float z=abs(p.y-50);
                float2 st=(p+float2(24,10))/float2(48,120);
                half paint=tex2D(_MainTex,st).r;
                half3 tufts=tex2D(_Noise,p*float2(.142,.097)).rgb;
                half grime=tex2D(_Noise,p*.017).b;
                half patch=tex2D(_Noise,p*.003).g;
                half strip=step(.5,frac(p.y*.1));
                half3 turf=lerp(half3(.062,.394,.228),half3(.095,.477,.259),strip*.77);
                turf+=half3(.12,.09,.047)*saturate(1-length((p-float2(0,50))*float2(.037,.013)));
                turf+=half3(.03,.029,.015)*patch;
                half3 team=p.y>50?_Away:_Home;
                if (z>50) turf=lerp(team*half3(.72,.77,.86),half3(.09,.115,.22),.18)*(1+.07*step(.5,frac((p.x-p.y)*.25)));
                if(x>19.29 || z>59.9)
                {
                    turf=half3(.025,.25,.224)+team*.072;
                    if(x>21.3 || z>61.3) turf=half3(.085,.123,.183)+team*.06;
                    if(x>20.75 && x<21 && z<50) turf+=.48*step(.5,frac(p.y*.65));
                }
                if(z<6.2 && x<7.6)
                {
                    float2 uv=(p-float2(0,50))/float2(14,9.2)+.5;
                    half4 logo=tex2D(_Badge,uv);
                    if (all(uv>0)&&all(uv<1)) turf=lerp(turf,logo.rgb,.93*logo.a);
                }
                if (z<60 && x<23.8) turf=lerp(turf,half3(.93,.993,.927),paint*.956);
                half light=.895+.145*cos(p.x*.135)*cos(p.y*.159);
                light+=.12*saturate(1-abs(p.x)*.038);
                turf*=light;
                turf+=((tufts.b-.55)*.215+(tufts.g-.5)*.072+(grime-.55)*.192)*half3(.78,1,.84);
                if(x<18.48 && _Lines.z>.01)
                {
                    float scrim=abs(p.y-_Lines.x),goal=abs(p.y-_Lines.y);
                    float aa=max(.02,fwidth(p.y)*.67);
                    turf=lerp(turf,half3(.014,.53,1),.94*_Lines.z*(1-smoothstep(.072,.088+aa,scrim)));
                    turf=lerp(turf,half3(1,.85,.05),.96*_Lines.z*(1-smoothstep(.093,.111+aa,goal)));
                }
                // Ground contact and a cool pool of shadow under each set of cleats.
                half shade=0;
                [unroll] for(int k=0;k<14;k++)
                {
                    float2 q=(p-_Spots[k].xy)*float2(.91,1.43);
                    float shadow=saturate(1-dot(q,q));
                    shade=max(shade,shadow*shadow*_Spots[k].z);
                }
                turf*=lerp(half3(1,1,1),half3(.32,.36,.51),shade);
                float fog=saturate((distance(p,_WorldSpaceCameraPos.xz)-40)*.009);
                turf=turf*_Light.rgb;
                return half4(lerp(turf,half3(.32,.46,.61),fog*.7),1);
            }
            ENDCG
        }
    }
}
