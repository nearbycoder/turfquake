Shader "Turfquake/Ink"
{
    Properties { _MainTex("Print",2D)="white"{} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay" "IgnoreProjector"="True" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            struct input { float4 vertex:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            struct vary { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; };
            vary vert(input v)
            {
                vary o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=v.uv;o.color=v.color;
                return o;
            }
            half4 frag(vary i):SV_Target {return tex2D(_MainTex,i.uv)*i.color;}
            ENDCG
        }
    }
}
