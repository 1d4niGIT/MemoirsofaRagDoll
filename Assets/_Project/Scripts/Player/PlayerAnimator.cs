using System.Collections.Generic;
using UnityEngine;
using RagDoll.Core;

namespace RagDoll.Player
{
    /// <summary>
    /// Traduce el estado del jugador a parametros del Animator. Va en el objeto raiz de Mino
    /// (el Animator puede estar en el hijo "Visual"). No decide nada del gameplay: solo LEE
    /// el estado y lo muestra. Por eso las animaciones se pueden cambiar o ampliar
    /// sin tocar fisicas, vida ni habilidades.
    ///
    /// Es tolerante: si un parametro todavia no existe en el Animator Controller, lo ignora.
    /// Se puede ir creando parametros y estados poco a poco.
    ///
    /// Parametros que reconoce (nombre exacto, distingue mayusculas):
    ///   Speed (float)         velocidad horizontal, siempre positiva
    ///   VerticalSpeed (float) positiva al subir, negativa al caer
    ///   IsGrounded (bool)     tocando el suelo
    ///   IsCrouching (bool)    agachado
    ///   IsGliding (bool)      planeando
    ///   IsAiming (bool)       apuntando con el clic apretado
    ///   IsSwinging (bool)     colgado del hilo, balanceandose
    ///   IsHidden (bool)       escondido
    ///   Hurt (trigger)        recibio daño
    ///   Died (trigger)        murio
    ///   Launch (trigger)      salio un alfiler
    /// </summary>
    public class PlayerAnimator : MonoBehaviour
    {
        [SerializeField] private Animator animator; // si esta vacio, lo busca en los hijos
        [SerializeField] private Vector2 glideColliderOffset = new Vector2(0.04f, 1.41f); // collider al planear y colgar del hilo
        [SerializeField] private Vector2 glideColliderSize = new Vector2(1.11f, 0.9f);
        [SerializeField] private Transform groundCheck;   // si esta vacio, busca el hijo "GroundCheck"
        [SerializeField] private Vector2 swingGroundCheckPos; // posicion local del GroundCheck al balancearse (en los pies)

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int VerticalSpeedHash = Animator.StringToHash("VerticalSpeed");
        private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
        private static readonly int IsCrouchingHash = Animator.StringToHash("IsCrouching");
        private static readonly int IsGlidingHash = Animator.StringToHash("IsGliding");
        private static readonly int IsAimingHash = Animator.StringToHash("IsAiming");
        private static readonly int IsSwingingHash = Animator.StringToHash("IsSwinging");
        private static readonly int IsHiddenHash = Animator.StringToHash("IsHidden");
        private static readonly int HurtHash = Animator.StringToHash("Hurt");
        private static readonly int DiedHash = Animator.StringToHash("Died");
        private static readonly int LaunchHash = Animator.StringToHash("Launch");

        private readonly HashSet<int> availableParameters = new HashSet<int>();

        private Rigidbody2D body;
        private GroundSensor ground;
        private CrouchAbility crouch; // pueden ser null si el jugador no las tiene
        private GlideAbility glide;
        private SwingAbility swing;
        private CapsuleCollider2D bodyCollider;
        private Vector2 baseColliderOffset;
        private Vector2 baseColliderSize;
        private Vector2 baseGroundCheckPos;
        private bool isDead;
        private bool wasAiming;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            ground = GetComponent<GroundSensor>();
            crouch = GetComponent<CrouchAbility>();
            glide = GetComponent<GlideAbility>();
            swing = GetComponent<SwingAbility>();
            bodyCollider = GetComponent<CapsuleCollider2D>();
            if (bodyCollider != null)
            {
                baseColliderOffset = bodyCollider.offset;
                baseColliderSize = bodyCollider.size;
            }

            if (animator == null)
                animator = GetComponentInChildren<Animator>();

            if (groundCheck == null) groundCheck = transform.Find("GroundCheck");
            if (groundCheck != null) baseGroundCheckPos = groundCheck.localPosition;

            CacheParameters();
        }

        private void OnEnable()
        {
            GameEvents.OnPlayerDamaged += HandlePlayerDamaged;
            GameEvents.OnPlayerDied += HandlePlayerDied;
            GameEvents.OnPlayerHidden += HandlePlayerHidden;
            if (swing != null) swing.Launched += HandleLaunched;
        }

        private void OnDisable()
        {
            GameEvents.OnPlayerDamaged -= HandlePlayerDamaged;
            GameEvents.OnPlayerDied -= HandlePlayerDied;
            GameEvents.OnPlayerHidden -= HandlePlayerHidden;
            if (swing != null) swing.Launched -= HandleLaunched;
        }

        private void Update()
        {
            if (animator == null || isDead) return;

            Vector2 velocity = body.linearVelocity;

            SetFloat(SpeedHash, Mathf.Abs(velocity.x));
            SetFloat(VerticalSpeedHash, velocity.y);
            SetBool(IsGroundedHash, ground != null && ground.IsGrounded);
            SetBool(IsCrouchingHash, crouch != null && crouch.IsActive);
            bool gliding = glide != null && glide.IsActive;
            SetBool(IsGlidingHash, gliding);
            bool airCollider = gliding || (swing != null && swing.IsSwinging);
            if (bodyCollider != null)
            {
                bodyCollider.offset = airCollider ? glideColliderOffset : baseColliderOffset;
                bodyCollider.size = airCollider ? glideColliderSize : baseColliderSize;
            }
            if (groundCheck != null)
                groundCheck.localPosition = swing != null && swing.IsSwinging ? swingGroundCheckPos : baseGroundCheckPos;
            // Un trigger queda guardado hasta que alguien lo usa: al empezar a apuntar se limpia
            // para que un "Launch" viejo no salte directo a la animacion de lanzar.
            bool aiming = swing != null && swing.IsAiming;
            if (aiming && !wasAiming) ResetTrigger(LaunchHash);
            wasAiming = aiming;
            SetBool(IsAimingHash, aiming);
            SetBool(IsSwingingHash, swing != null && swing.IsSwinging);
        }

        // ---------- Eventos ----------
        private void HandlePlayerDamaged(int amount)
        {
            if (isDead) return;
            SetTrigger(HurtHash);
        }

        private void HandlePlayerDied()
        {
            isDead = true;
            ResetTrigger(HurtHash); // el daño letal publica "daño" y luego "muerte": se queda solo la muerte
            SetTrigger(DiedHash);
        }

        private void HandleLaunched() => SetTrigger(LaunchHash);

        private void HandlePlayerHidden(bool isHidden)
        {
            SetBool(IsHiddenHash, isHidden);
        }

        // ---------- Acceso seguro al Animator ----------
        private void CacheParameters()
        {
            availableParameters.Clear();

            if (animator == null || animator.runtimeAnimatorController == null) return;

            foreach (AnimatorControllerParameter parameter in animator.parameters)
                availableParameters.Add(parameter.nameHash);
        }

        private void SetFloat(int hash, float value)
        {
            if (availableParameters.Contains(hash)) animator.SetFloat(hash, value);
        }

        private void SetBool(int hash, bool value)
        {
            if (availableParameters.Contains(hash)) animator.SetBool(hash, value);
        }

        private void SetTrigger(int hash)
        {
            if (availableParameters.Contains(hash)) animator.SetTrigger(hash);
        }

        private void ResetTrigger(int hash)
        {
            if (availableParameters.Contains(hash)) animator.ResetTrigger(hash);
        }
    }
}