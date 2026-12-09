using UnityEngine;
using UnityEngine.Events;

namespace RagDoll.Hideables
{
    /// <summary>
    /// Pila de algodon. Funciona como la oveja (da hilo y relleno gastando su lana, y Mino sale si se agota),
    /// pero no se mueve ni se regenera. Se ve completa hasta el 20% de lana; de ahi se desvanece, al 10%
    /// parpadea rapido y al llegar a 0 desaparece.
    ///
    /// Para efectos con Feel: conecta un MMF_Player a "On Depleted" (PlayFeedbacks) y deja un
    /// "Disable Delay" igual a lo que dure el efecto, para que se vea antes de que el objeto se desactive.
    ///
    /// Requisitos: un Collider2D en la capa "Hideable" (puede ser Trigger).
    /// </summary>
    public class CottonPileHideable : WoolHideable
    {
        [Header("Desvanecido")]
        [SerializeField, Range(0f, 1f)] private float fadeBelow = 0.2f;     // por debajo de este % de lana empieza a desvanecerse
        [SerializeField, Range(0f, 1f)] private float minAlpha = 0.35f;     // opacidad con la lana casi agotada
        [SerializeField, Range(0f, 1f)] private float blinkBelow = 0.1f;    // por debajo de este % de lana empieza a parpadear
        [SerializeField] private float blinkSpeed = 10f;                     // parpadeos por segundo
        [SerializeField, Range(0f, 1f)] private float blinkLowAlpha = 0.05f; // opacidad en la parte "apagada" del parpadeo
        [SerializeField] private float disableDelay = 0.5f;                  // segundos hasta desactivarse al agotarse (-1 = nunca)

        [Header("Eventos (ej. Feel)")]
        [SerializeField] private UnityEvent onDepleted;                      // al agotarse: conecta aqui un MMF_Player

        private SpriteRenderer[] sprites;

        protected override void Awake()
        {
            base.Awake();
            sprites = GetComponentsInChildren<SpriteRenderer>();
        }

        private void Update()
        {
            ConsumeForOccupant();
            ApplyLook();
        }

        private void ApplyLook()
        {
            if (IsDepleted)
            {
                SetAlpha(0f);
                return;
            }

            float t = Wool01;
            // Opaca hasta fadeBelow; de ahi se desvanece hasta minAlpha al llegar a blinkBelow.
            float alpha = Mathf.Lerp(minAlpha, 1f, Mathf.InverseLerp(blinkBelow, fadeBelow, t));

            // Solo parpadea mientras Mino esta dentro: si sale antes de que se acabe, se queda fija (sin parpadear).
            if (t <= blinkBelow && IsOccupied)
            {
                bool on = Mathf.Repeat(Time.time * blinkSpeed, 1f) < 0.5f;
                alpha = on ? minAlpha : blinkLowAlpha;
            }

            SetAlpha(alpha);
        }

        private void SetAlpha(float alpha)
        {
            foreach (SpriteRenderer sprite in sprites)
            {
                Color c = sprite.color;
                c.a = alpha;
                sprite.color = c;
            }
        }

        protected override void OnDepletedChanged(bool depleted)
        {
            if (!depleted) return;

            onDepleted?.Invoke();
            if (disableDelay >= 0f) Invoke(nameof(Disappear), disableDelay);
        }

        private void Disappear()
        {
            gameObject.SetActive(false);
        }
    }
}