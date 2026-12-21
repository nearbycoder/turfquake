Shader "Turfquake/Uniform"
{
    Properties
    {
        _MainTex ("Kit", 2D) = "white" {}
        _Primary ("Team", Color) = (1,.2,.04,1)
        _Trim ("Accent", Color) = (1,.65,.04,1)
        _Panel ("Pants", Color) = (.07,.08,.16,1)
        _Skin ("Skin", Color) = (.65,.32,.2,1)
        _Ids ("Club, Role, Defense, Light kit", Vector) = (0,0,0,0)
        _FX ("Hit, Surge, Flash, Chrome", Vector) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half4 _Primary, _Trim, _Panel, _Skin, _Ids, _FX;
            struct input { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float2 key:TEXCOORD1; };
            struct vary {
                float4 position:SV_POSITION;
                half3 normal:TEXCOORD0;
                half3 eye:TEXCOORD1;
                half3 cloth:TEXCOORD2;
                float3 tex:TEXCOORD3;
                half4 material:TEXCOORD4;
                float3 world:TEXCOORD5;
            };
            vary vert(input v)
            {
                vary o;
                float3 world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.position=UnityObjectToClipPos(v.vertex);
                o.world=world;
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.eye=normalize(_WorldSpaceCameraPos-world);
                int id=(int)(v.key.x+.5);
                half3 white=half3(1,.976,.87), black=half3(.08,.087,.145);
                half3 panel=_Panel.rgb, primary=_Primary.rgb;
                half3 cloth=lerp(primary,white,_Ids.w);
                half3 helmet=lerp(primary,half3(.75,.85,1),_FX.w);
                half gloss=.055, mirror=0, glass=0;
                if(id==1) cloth=panel;
                if(id==2) cloth=_Trim.rgb;
                if(id==3) cloth=lerp(white,primary,_Ids.w);
                if(id==4) cloth=black;
                if(id==5) { cloth=_Skin.rgb; gloss=.145; }
                if(id==6 || id==19) { cloth=id==19?white:helmet; gloss=.95; mirror=.34+_FX.w*.48; }
                if(id==7) {cloth=half3(1,.53,.018); gloss=1; mirror=1; glass=1;}
                if(id==8) {cloth=half3(.54,.61,.69);gloss=.84;mirror=.38;}
                if(id==9) {cloth=half3(.085,.125,.18);gloss=.42;mirror=.15;}
                if(id==10) cloth=half3(.11,.127,.23);
                if(id==13) {cloth=half3(.68,.26,.075);gloss=.19;}
                if(id==14) {cloth=primary;gloss=.27;}
                if(id==15) cloth=half3(.03,.04,.095);
                if(id==16) cloth=lerp(panel,primary,_Ids.w);
                if(id==17 || id==18) cloth=white;
                o.tex=float3(0,0,0);
                float2 uv=v.uv;
                if (id==11 || id==20)
                {
                    float row= id==20 ? 598 : (256+256+366*_Ids.z);
                    float height=id==20 ? 86 : 256;
                    o.tex.xy=float2((_Ids.y+1-uv.x)*.125,1-(row-uv.y*height)/1024);
                    o.tex.z=1;
                }
                if(id==12)
                {
                    o.tex.xy=float2((_Ids.x+uv.x)*.125, .75+uv.y*.25);
                    o.tex.z=1;
                    mirror=.15;
                }
                o.cloth=cloth;
                o.material=half4(gloss,mirror,glass,v.key.y);
                return o;
            }
            half4 frag(vary i):SV_Target
            {
                half3 n=normalize(i.normal),v=normalize(i.eye);
                half3 light=normalize(half3(-.59,.82,-.26));
                half3 rimLight=normalize(half3(.47,.74,.63));
                half lit=dot(n,light);
                half rim=saturate(1-dot(n,v));
                half3 base=i.cloth;
                if(i.tex.z>.5)
                {
                    half4 label=tex2D(_MainTex,i.tex.xy);
                    clip(label.a-.37);
                    base=label.rgb;
                }
                // Hard-edged painted shadows with two banks of cool stadium lights.
                half sky=n.y*.5+.5;
                half shade=smoothstep(-.17,-.06,lit);
                half3 ambient=lerp(half3(.51,.45,.53),half3(.84,.87,1.03),sky);
                half3 color=base*(ambient+half3(.27,.236,.15)*shade+.24*max(lit,0));
                color+=base*.235*saturate(dot(n,rimLight));
                half3 h=normalize(v+light);
                half shine=saturate(dot(h,n));
                half spec=pow(shine,24)*.32+smoothstep(.973,.988,shine)*.84;
                spec+=pow(saturate(dot(n,normalize(v+rimLight))),45)*.91;
                color+=i.material.x*spec*half3(1,.983,.89);
                if(i.material.y>.01)
                {
                    half3 refl=reflect(-v,n);
                    half level=refl.y;
                    half stripe=(1-smoothstep(.015,.055,abs(level-.34)));
                    half lamps=step(.36,frac((refl.x+refl.z)*14))*stripe;
                    half3 arena=lerp(half3(.04,.082,.16),half3(.41,.69,1),saturate(level+.11));
                    arena+=lamps+smoothstep(.25,.58,level)*.24;
                    half3 gold=lerp(half3(.20,.048,.012),half3(1,.49,.025),smoothstep(-.45,.28,level));
                    gold+=half3(.86,.7,.34)*(stripe*.53+lamps+smoothstep(.25,.61,level)*.96);
                    gold*=1-.67*(1-smoothstep(.03,.13,abs(level+.06)));
                    color=lerp(color,lerp(arena*.73+base*.51,gold,i.material.z),i.material.y);
                }
                half fresnel=pow(rim,3.0);
                color+=half3(.5,.76,1)*fresnel*saturate(n.y+.66)*.76;
                color+=half3(1,.85,.5)*pow(saturate(dot(n,rimLight)),5)*.29;
                color*=1-.3*smoothstep(.78,.96,rim);
                color*=i.material.w;
                color+=_FX.y*half3(1,.61,.055)*(.14+1.5*fresnel);
                color+=half3(1,.31,.1)*_FX.x*.34;
                color=lerp(color,half3(1,1,.9),_FX.z);
                return half4(saturate(color),1);
            }
            ENDCG
        }
        Pass
        {
            Name "Projected shade"
            Tags { "LightMode"="Always" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Stencil { Ref 1 Comp NotEqual Pass Replace }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 vert(float4 v:POSITION):SV_POSITION
            {
                float3 w=mul(unity_ObjectToWorld,v).xyz;
                w.xz+=float2(.54,.37)*w.y;
                w.y=.022;
                return mul(UNITY_MATRIX_VP,float4(w,1));
            }
            half4 frag():SV_Target {return half4(.012,.043,.116,.43);}
            ENDCG
        }
    }
}
