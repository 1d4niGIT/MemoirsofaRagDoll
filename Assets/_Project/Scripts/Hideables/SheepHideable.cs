using UnityEngine;
using RagDoll.Core;

namespace RagDoll.Hideables
{
    /// <summary>
    /// Oveja de lana. Patrulla entre dos limites (A a la izquierda, B a la derecha) apoyada en el suelo
    /// (capa Ground), y no camina como robot: a ratos se detiene a respirar o a pastar, y a veces cambia de sentido.
    /// En los extremos siempre se detiene antes de dar la vuelta.
    ///
    /// Lleva a quien se esconde en ella (HideAbility pone al jugador como hijo del HidePoint).
    /// Lana: tiene un stock (25). Si Mino entra y le falta hilo, la oveja le da hilo gastando su lana
    /// (el relleno de Mino espera a que el hilo llegue a 100). Si la lana llega a 0 la oveja queda
    /// esquilada: cambia de visual, no se puede entrar (Mino sale si estaba dentro) y la lana crece
    /// sola hasta el maximo en "regrowSeconds" segundos; entonces vuelve a la normalidad.
    ///
    /// Animator (los dos controladores deben tener estos parametros):
    ///   IsMoving (bool)   caminando
    ///   IsGrazing (bool)  al detenerse: false = respirar o levantando la cabeza, true = pastar
    ///
    /// Requisitos: Rigidbody2D Dynamic (Freeze Rotation Z) y un Collider2D que NO sea Trigger,
    /// en la capa "Hideable". En Physics 2D, la capa Hideable debe chocar con Ground y NO con Player.
    /// Deja la escala de la oveja y de su HidePoint en (1, 1, 1).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public class SheepHideable : HideableBase
    {
        [Header("Patrulla")]
        [SerializeField] private float distanceLeft = 3f;    // limite A: distancia a la izquierda del punto inicial
        [SerializeField] private float distanceRight = 3f;   // limite B: distancia a la derecha
        [SerializeField] private float speed = 1f;
        [SerializeField] private LayerMask groundLayers;     // capa "Ground": pared y borde de plataforma
        [SerializeField] private bool spriteFacesRight = true;

        [Header("Comportamiento")]
        [SerializeField] private Vector2 walkTime = new Vector2(2f, 5f);   // cuanto camina antes de decidir si para
        [SerializeField, Range(0f, 1f)] private float pauseChance = 0.6f;  // probabilidad de parar a mitad de camino
        [SerializeField, Range(0f, 1f)] private float reverseChance = 0.3f; // probabilidad de volver por donde vino
        [SerializeField] private Vector2 idleTime = new Vector2(2f, 4f);  // cuanto se queda quieta
        [SerializeField, Range(0f, 1f)] private float grazeChance = 0.4f;  // probabilidad de pastar (si no, respira)
        [SerializeField] private float headUpTime = 0.5f;  // al terminar de pastar, espera quieta mientras levanta la cabeza (duracion de esa animacion)

        [Header("Lana")]
        [SerializeField] private float maxWool = 25f;
        [SerializeField] private float woolDrainPerSecond = 2.5f; // lana que pierde por segundo al recargar a Mino
        [SerializeField] private float threadPerWool = 4f;        // hilo que recibe Mino por cada punto de lana (25 x 4 = 100)
        [SerializeField] private float regrowSeconds = 20f;       // tiempo en recuperar toda la lana

        [Header("Visual")]
        [SerializeField] private Animator animator;               // si esta vacio, lo busca en los hijos
        [SerializeField] private SpriteRenderer visual;           // si esta vacio, lo busca en los hijos
        [SerializeField] private RuntimeAnimatorController woolController;  // oveja con lana
        [SerializeField] private RuntimeAnimatorController shornController; // oveja sin lana (Animator Override Controller)

        private static readonly int IsMovingHash = Animator.StringToHash("IsMoving");
        private static readonly int IsGrazingHash = Animator.StringToHash("IsGrazing");

        private enum State { Walking, Idle }

        private Rigidbody2D body;
        private Collider2D col;
        private IThreadRechargeable occupantThread;

        private State state;
        private float stateTimer;
        private float startX;
        private int direction = 1;
        private bool grazing;
        private bool turnAfterIdle;
        private bool raisingHead;
        private Transform hideTransform;
        private float hideBaseX;

        private float wool;
        private bool isShorn;

        /// <summary>Sin lana no se puede entrar; si Mino estaba dentro, HideAbility lo hace salir.</summary>
        public override bool IsOpen => !isShorn;

        public override bool CanHide(GameObject hider) => IsOpen && base.CanHide(hider);

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            col = GetComponent<Collider2D>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        }

        private void Start()
        {
            startX = transform.position.x;
            hideTransform = HidePoint;
            hideBaseX = hideTransform.localPosition.x;   // posicion con el arte sin voltear
            wool = maxWool;
            direction = Random.value < 0.5f ? -1 : 1;
            ApplyController();
            StartWalking();
        }

        protected override void OnEntered(GameObject hider)
        {
            occupantThread = hider.GetComponent<IThreadRechargeable>();
        }

        protected override void OnExited(GameObject hider)
        {
            if (occupantThread != null) occupantThread.PriorityRecharge = false;
            occupantThread = null;
        }

        private void Update()
        {
            UpdateWool();
            UpdateBehavior();
            UpdateVisual();
        }

        private void FixedUpdate()
        {
            float vx = state == State.Walking ? direction * speed : 0f;
            body.linearVelocity = new Vector2(vx, body.linearVelocity.y);
        }

        // ---------------- Lana ----------------

        private void UpdateWool()
        {
            bool draining = false;

            if (occupantThread != null)
            {
                bool needsThread = !isShorn && wool > 0f && occupantThread.Current < occupantThread.Max;
                occupantThread.PriorityRecharge = needsThread;

                if (needsThread)
                {
                    draining = true;

                    float woolUsed = Mathf.Min(woolDrainPerSecond * Time.deltaTime, wool);
                    float threadGiven = woolUsed * threadPerWool;

                    float space = occupantThread.Max - occupantThread.Current;
                    if (threadGiven > space)
                    {
                        threadGiven = space;
                        woolUsed = space / threadPerWool;
                    }

                    occupantThread.Add(threadGiven);
                    wool -= woolUsed;

                    if (wool <= 0.0001f)
                    {
                        wool = 0f;
                        SetShorn(true);
                        occupantThread.PriorityRecharge = false;
                    }
                }
            }

            // La lana crece sola cuando no se la estan quitando.
            if (!draining && wool < maxWool)
            {
                wool = Mathf.Min(maxWool, wool + maxWool / regrowSeconds * Time.deltaTime);
                if (isShorn && wool >= maxWool) SetShorn(false);
            }
        }

        private void SetShorn(bool shorn)
        {
            if (isShorn == shorn) return;
            isShorn = shorn;
            ApplyController();
        }

        private void ApplyController()
        {
            if (animator == null) return;

            RuntimeAnimatorController controller = isShorn ? shornController : woolController;
            if (controller != null && animator.runtimeAnimatorController != controller)
                animator.runtimeAnimatorController = controller;
        }

        // ---------------- Comportamiento ----------------

        private void UpdateBehavior()
        {
            stateTimer -= Time.deltaTime;

            if (state == State.Walking)
            {
                if (HitLimit())
                {
                    StartIdle(true);   // en los extremos siempre para y luego da la vuelta
                }
                else if (stateTimer <= 0f)
                {
                    if (Random.value < pauseChance) StartIdle(Random.value < reverseChance);
                    else stateTimer = Random.Range(walkTime.x, walkTime.y);
                }
            }
            else if (stateTimer <= 0f)
            {
                // Si estaba pastando, primero levanta la cabeza (IsGrazing = false) y recien despues camina.
                if (grazing && !raisingHead && headUpTime > 0f)
                {
                    grazing = false;
                    raisingHead = true;
                    stateTimer = headUpTime;
                    return;
                }

                raisingHead = false;
                if (turnAfterIdle) direction = -direction;
                StartWalking();
            }
        }

        private void StartWalking()
        {
            state = State.Walking;
            stateTimer = Random.Range(walkTime.x, walkTime.y);
        }

        private void StartIdle(bool turnAfter)
        {
            state = State.Idle;
            stateTimer = Random.Range(idleTime.x, idleTime.y);
            grazing = Random.value < grazeChance;
            raisingHead = false;
            turnAfterIdle = turnAfter;
        }

        private bool HitLimit()
        {
            float x = transform.position.x;
            if (direction > 0 && x >= startX + distanceRight) return true;
            if (direction < 0 && x <= startX - distanceLeft) return true;
            return WallAhead() || LedgeAhead();
        }

        private bool WallAhead()
        {
            Bounds b = col.bounds;
            Vector2 origin = new Vector2(b.center.x, b.min.y + 0.1f);
            return Physics2D.Raycast(origin, Vector2.right * direction, b.extents.x + 0.1f, groundLayers).collider != null;
        }

        private bool LedgeAhead()
        {
            Bounds b = col.bounds;
            Vector2 origin = new Vector2(b.center.x + direction * (b.extents.x + 0.05f), b.min.y + 0.1f);
            return Physics2D.Raycast(origin, Vector2.down, 0.6f, groundLayers).collider == null;
        }

        // ---------------- Visual ----------------

        private void UpdateVisual()
        {
            if (visual != null)
            {
                visual.flipX = spriteFacesRight ? direction < 0 : direction > 0;

                // El HidePoint se refleja junto con el sprite para que Mino quede siempre sobre el lomo.
                if (hideTransform != null && hideTransform != transform)
                {
                    Vector3 p = hideTransform.localPosition;
                    p.x = visual.flipX ? -hideBaseX : hideBaseX;
                    hideTransform.localPosition = p;
                }
            }

            if (animator != null && animator.runtimeAnimatorController != null)
            {
                animator.SetBool(IsMovingHash, state == State.Walking);
                animator.SetBool(IsGrazingHash, grazing);
            }
        }

        private void OnDrawGizmosSelected()
        {
            float x0 = Application.isPlaying ? startX : transform.position.x;
            float y = transform.position.y;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(new Vector3(x0 - distanceLeft, y - 0.5f), new Vector3(x0 - distanceLeft, y + 0.5f));
            Gizmos.DrawLine(new Vector3(x0 + distanceRight, y - 0.5f), new Vector3(x0 + distanceRight, y + 0.5f));
            Gizmos.DrawLine(new Vector3(x0 - distanceLeft, y), new Vector3(x0 + distanceRight, y));
        }
    }
}