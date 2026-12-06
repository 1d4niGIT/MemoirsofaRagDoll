Shader "RagDoll/UI/MaskReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Mask      ("Mascara (blanco = se revela)", 2D) = "black" {}
        _Progress  ("Progreso (0 = todo negro, 1 = todo revelado)", Range(0,1)) = 0
        _MinScale  ("Tamano inicial de la forma", Float) = 0.05
        _MaxScale  ("Tamano final de la forma", Float) = 10
        _Center    ("Centro de la forma en la imagen (UV)", Vector) = (0.55, 0.49, 0, 0)
        _Cutoff    ("Umbral", Range(0,1)) = 0.5
        _Softness  ("Suavidad del borde", Range(0.001,0.5)) = 0.15
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent"
               "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f     { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            sampler2D _Mask;
            float _Progress, _MinScale, _MaxScale, _Cutoff, _Softness;
            float4 _Center;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;   // color de la Image (negro)
                o.uv = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // La forma crece desde su centro hasta cubrir toda la pantalla.
                float scale = _MinScale * pow(_MaxScale / _MinScale, _Progress);
                float2 muv = (i.uv - 0.5) / scale + _Center.xy;

                float m = tex2D(_Mask, muv).r;
                float reveal = smoothstep(_Cutoff - _Softness, _Cutoff + _Softness, m);

                // Al final todo queda revelado, sin importar huecos de la forma.
                reveal = max(reveal, smoothstep(0.95, 1.0, _Progress));

                return fixed4(i.color.rgb, (1.0 - reveal) * i.color.a);
            }
            ENDCG
        }
    }
}