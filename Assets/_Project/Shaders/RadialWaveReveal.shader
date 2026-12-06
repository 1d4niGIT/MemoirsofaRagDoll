Shader "RagDoll/UI/RadialWaveReveal"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Progress  ("Progreso (0 = todo negro, 1 = todo revelado)", Range(0,1)) = 0
        _Waves     ("Cantidad de ondas", Float) = 8
        _WaveAmp   ("Altura de las ondas", Float) = 0.04
        _WaveSpeed ("Velocidad de las ondas", Float) = 3
        _Softness  ("Suavidad del borde", Float) = 0.08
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

            float _Progress, _Waves, _WaveAmp, _WaveSpeed, _Softness;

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
                // Coordenadas desde el centro, corregidas por la proporcion de la pantalla.
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 p = i.uv - 0.5;
                p.x *= aspect;

                float r = length(p);
                float angle = atan2(p.y, p.x);
                float maxR = length(float2(0.5 * aspect, 0.5));

                // El borde se mueve de "dentro del centro" a "fuera de la pantalla" y ondula.
                float margin = _WaveAmp + _Softness;
                float radius = lerp(-margin, maxR + margin, _Progress);
                float wave = sin(angle * _Waves + _Time.y * _WaveSpeed) * _WaveAmp;
                float edge = radius + wave;

                // Dentro del borde (r < edge) es transparente; fuera sigue negro.
                float alpha = smoothstep(edge - _Softness, edge + _Softness, r);
                return fixed4(i.color.rgb, alpha * i.color.a);
            }
            ENDCG
        }
    }
}