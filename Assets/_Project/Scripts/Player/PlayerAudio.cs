using UnityEngine;
using RagDoll.Core;

namespace RagDoll.Player
{
    /// <summary>
    /// Sonidos de Mino. Va en el objeto raiz de Mino. Igual que PlayerAnimator, solo LEE el estado
    /// (suelo, planeo, balanceo, eventos) y reproduce el clip que toca; no cambia nada del gameplay.
    /// Crea solo los AudioSource que necesita (uno para sonidos sueltos y otro para los que van en bucle).
    /// Los clips que no asignes simplemente no suenan.
    /// </summary>
    public class PlayerAudio : MonoBehaviour
    {
        [Header("Sonidos sueltos")]
        [SerializeField] private AudioClip pasos;
        [SerializeField] private AudioClip salto;
        [SerializeField] private AudioClip caida;                 // al aterrizar
        [SerializeField] private AudioClip agujaEnganchada;       // al engancharse del hilo
        [SerializeField] private AudioClip esconderse;            // al entrar y al salir
        [SerializeField] private AudioClip muerte;
        [SerializeField] private AudioClip agarrarPickup;         // lo llaman los pickups
        [SerializeField] private AudioClip pickupEspecial;

        [Header("En bucle (mientras dura)")]
        [SerializeField] private AudioClip planeo;
        [SerializeField] private AudioClip balanceo;

        [Header("Ajustes")]
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField, Range(0f, 1f)] private float stepsVolume = 0.5f; // volumen solo de los pasos
        [SerializeField, Range(0f, 1f)] private float landVolume = 0.5f;  // volumen solo de la caida
        [SerializeField] private float stepInterval = 0.35f;      // segundos entre pasos
        [SerializeField] private float minStepSpeed = 0.5f;       // velocidad minima para que suenen
        [SerializeField] private float minLandSpeed = 4f;         // velocidad de caida minima para que suene "caida"
        [SerializeField] private float pitchVariation = 0.05f;    // variacion al azar en pasos y saltos

        private AudioSource sfx;
        private AudioSource loop;
        private Rigidbody2D body;
        private GroundSensor ground;
        private CrouchAbility crouch;
        private GlideAbility glide;
        private SwingAbility swing;
        private PlayerBounce bounce;

        private bool wasGrounded;
        private bool wasSwinging;
        private bool isDead;
        private float stepTimer;
        private float lastVerticalSpeed;
        private float muteJumpLandUntil; // tras un rebote de la cama no suenan "salto" ni "caida"

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            ground = GetComponent<GroundSensor>();
            crouch = GetComponent<CrouchAbility>();
            glide = GetComponent<GlideAbility>();
            swing = GetComponent<SwingAbility>();
            bounce = GetComponent<PlayerBounce>();

            sfx = CreateSource(false);
            loop = CreateSource(true);
        }

        private AudioSource CreateSource(bool looping)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = looping;
            source.spatialBlend = 0f; // 2D
            return source;
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerDied += HandleDied;
            GameEvents.OnPlayerHidden += HandleHidden;
            if (bounce != null) bounce.Bounced += HandleBounced;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerDied -= HandleDied;
            GameEvents.OnPlayerHidden -= HandleHidden;
            if (bounce != null) bounce.Bounced -= HandleBounced;
        }

        private void Update()
        {
            if (isDead) return;

            bool grounded = ground != null && ground.IsGrounded;
            bool swinging = swing != null && swing.IsSwinging;
            bool gliding = glide != null && glide.IsActive;
            float vy = body.linearVelocity.y;

            // Salto: deja el suelo yendo hacia arriba.
            bool muted = Time.time < muteJumpLandUntil;
            if (wasGrounded && !grounded && vy > 1f && !muted) PlayVaried(salto);

            // Aterrizaje: toca el suelo despues de caer rapido.
            if (!wasGrounded && grounded && lastVerticalSpeed < -minLandSpeed && !muted) PlayVaried(caida, landVolume);

            // Enganche: empieza a colgar del hilo.
            if (swinging && !wasSwinging) Play(agujaEnganchada);

            // Pasos: caminando por el suelo, sin estar agachado.
            bool walking = grounded && !swinging
                           && Mathf.Abs(body.linearVelocity.x) > minStepSpeed
                           && (crouch == null || !crouch.IsActive);
            // El temporizador corre siempre (incluso parado): asi, si se toca A y D muchas veces,
            // nunca suena un paso antes de que pase stepInterval desde el ultimo.
            stepTimer -= Time.deltaTime;
            if (walking && stepTimer <= 0f)
            {
                PlayVaried(pasos, stepsVolume);
                stepTimer = stepInterval;
            }

            // Bucles: balanceo o planeo (el balanceo manda si coinciden).
            SetLoop(swinging ? balanceo : (gliding ? planeo : null));

            wasGrounded = grounded;
            wasSwinging = swinging;
            lastVerticalSpeed = vy;
        }

        // ---------- Eventos ----------
        private void HandleDied()
        {
            isDead = true;
            SetLoop(null);
            Play(muerte);
        }

        private void HandleHidden(bool hidden) => Play(esconderse);

        private void HandleBounced() => muteJumpLandUntil = Time.time + 0.3f;

        // ---------- Publicos: los pickups pueden llamarlos (UnityEvent) ----------
        public void PlayPickup() => Play(agarrarPickup);
        public void PlaySpecialPickup() => Play(pickupEspecial);

        // ---------- Utilidades ----------
        private void Play(AudioClip clip)
        {
            if (clip != null) sfx.PlayOneShot(clip, volume);
        }

        private void PlayVaried(AudioClip clip, float scale = 1f)
        {
            if (clip == null) return;
            sfx.pitch = 1f + Random.Range(-pitchVariation, pitchVariation);
            sfx.PlayOneShot(clip, volume * scale);
        }

        private void SetLoop(AudioClip clip)
        {
            if (clip == null)
            {
                if (loop.isPlaying) loop.Stop();
                loop.clip = null;
                return;
            }
            if (loop.clip == clip && loop.isPlaying) return;
            loop.clip = clip;
            loop.volume = volume;
            loop.Play();
        }
    }
}