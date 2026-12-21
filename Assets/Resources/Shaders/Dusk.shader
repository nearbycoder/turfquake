Shader "Turfquake/Sky"
{
    SubShader
    {
        Tags {"Queue"="Background"}
        Pass
        {
            Cull Off ZWrite Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half4 _Horizon, _Sky;
            struct vary {float4 pos:SV_POSITION;float3 ray:TEXCOORD0;};
            vary vert(float4 p:POSITION)
            {
                vary o;
                o.pos=UnityObjectToClipPos(p);
                o.ray=mul(unity_ObjectToWorld,p).xyz-_WorldSpaceCameraPos;
                return o;
            }
            half4 frag(vary i):SV_Target
            {
                float3 ray=normalize(i.ray);
                float sunset=pow(saturate(dot(normalize(float3(-.26,.075,1)),ray)),15);
                half3 color=lerp(_Horizon.rgb,_Sky.rgb,smoothstep(.01,.42,ray.y));
                color+=half3(.94,.45,.16)*sunset*_Horizon.r;
                return half4(color,1);
            }
            ENDCG
        }
    }
}
