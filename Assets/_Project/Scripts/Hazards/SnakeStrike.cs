using UnityEngine;
using RagDoll.Core;
using RagDoll.VFX;

namespace RagDoll.Hazards
{
    /// <summary>
    /// Controla a la serpiente: cada cierto tiempo sale en el punto de ataque que esta ADELANTE de Mino
    /// (en la direccion del recorrido), hace su animacion completa (sale, recorre la parabola y vuelve)
    /// y, SOLO cuando termino, descansa y puede volver a salir, ya en el punto adelante de donde este
    /// Mino en ese momento. Hay una sola serpiente: nunca dos strikes a la vez.
    ///
    /// - Funciona solo mientras Mino esta dentro de la zona (el Collider2D trigger de este objeto).
    ///   Detecta a Mino por IKillable, sin conocer al jugador.
    /// - Elige el punto mas cercano que este al menos "minAheadDistance" por delante de Mino.
    ///   Si ya no queda ninguno, usa el ultimo (el mas lejano en la direccion del recorrido).
    /// - Cada punto puede tener sus propios cuadros y/o espejo horizontal; si no, usa los cuadros por defecto.
    /// - Solo es peligrosa entre "dangerFrameStart" y "dangerFrameEnd" (los primeros cuadros avisan).
    ///   La muerte la da el DeadlyNeedleHazard que va en el objeto de la serpiente.
    ///
    /// Objeto de la serpiente: SpriteRenderer + SpriteFlipbook + PolygonCollider2D (Is Trigger) +
    /// SpriteColliderSync + DeadlyNeedleHazard (+ Rigidbody2D Kinematic recomendado).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class SnakeStrike : MonoBehaviour
    {
        [System.Serializable]
        public class StrikeSpot
        {
            public Transform point;          // donde se coloca el origen del dibujo
            public Sprite[] frames;           // vacio = usa los cuadros por defecto
            public bool flipX;                // espejo horizontal
        }

        [Header("Serpiente")]
        [SerializeField] private Transform snake;
        [SerializeField] private Sprite[] defaultFrames;                 // los 24 cuadros

        public enum SpotChoice
        {
            AheadOfTarget,     // el punto mas cercano POR DELANTE de Mino (nunca lo alcanza si el avanza)
            NearestToTarget,   // el punto mas cercano a Mino, este delante o detras (mas dificil)
            Random             // cualquiera de los puntos, al azar (ver Min Distance From Target y Avoid Repeat)
        }

        [Header("Puntos de ataque")]
        [SerializeField] private StrikeSpot[] spots;
        [SerializeField] private SpotChoice choice = SpotChoice.NearestToTarget;
        [SerializeField] private float leadSeconds = 0.4f;               // adelanto: apunta a donde estara Mino en este tiempo (0 = donde esta ahora)
        [SerializeField] private Vector2 routeDirection = Vector2.left;  // hacia donde avanza Mino en el recorrido
        [SerializeField] private float minAheadDistance = 1f;            // el punto debe estar al menos asi de adelante
        [SerializeField] private bool useLastSpotIfNoneAhead = true;

        [Header("Solo para Random")]
        [Tooltip("No sale en puntos que esten a menos de esta distancia (a lo largo del recorrido) de Mino. Evita que aparezca justo encima de el. 0 = sin limite.")]
        [SerializeField] private float minDistanceFromTarget = 2f;
        [Tooltip("No repite el punto del ataque anterior (si hay mas de uno disponible).")]
        [SerializeField] private bool avoidRepeat = true;

        [Header("Origen y destino del dibujo")]
        [Tooltip("Hijo de Snake colocado donde NACE la serpiente en el dibujo (inicio de la parabola). Con esto, cada punto de ataque marca donde sale de verdad, no el centro del dibujo.")]
        [SerializeField] private Transform originMarker;
        [Tooltip("Hijo de Snake colocado donde TERMINA la parabola en el dibujo (extremo lejano).")]
        [SerializeField] private Transform endMarker;
        [Tooltip("Objeto de la escena donde deben terminar todos los ataques (ej. la penca de la izquierda). Vacio = no se escala.")]
        [SerializeField] private Transform landingPoint;
        [SerializeField] private float minScale = 0.3f;
        [SerializeField] private float maxScale = 1.2f;
        [Tooltip("Multiplica el tamano final. Con Landing Point, el tamano lo decide la distancia al destino; con este valor lo agrandas o achicas sin cambiar eso (la parabola terminara mas alla o mas aca del destino).")]
        [SerializeField] private float sizeMultiplier = 1f;

        [Header("Tiempos")]
        [SerializeField] private float initialDelay = 1f;                // espera antes del primer ataque al entrar
        [SerializeField] private Vector2 cooldownRange = new Vector2(1.5f, 3f);   // descanso entre ataques

        [Header("Peligro (indices de cuadro, empiezan en 0)")]
        [SerializeField] private int dangerFrameStart = 4;
        [SerializeField] private int dangerFrameEnd = 20;

        [Header("Depuracion")]
        [SerializeField] private bool debugLog = false;

        private Collider2D zone;
        private SpriteFlipbook flipbook;
        private Collider2D snakeCollider;

        private IKillable target;
        private Transform targetTransform;
        private Rigidbody2D targetBody;

        // Medidas del dibujo tal como lo dejaste en la escena (se guardan al inicio).
        private Vector3 baseScale = Vector3.one;
        private Vector2 originOffset;
        private float baseSpan;
        private bool striking;
        private float nextStrikeTime;
        private StrikeSpot lastSpot;
        private readonly System.Collections.Generic.List<StrikeSpot> candidates = new System.Collections.Generic.List<StrikeSpot>();

        private void Awake()
        {
            zone = GetComponent<Collider2D>();
            if (!zone.isTrigger)
                Debug.LogWarning(name + ": el Collider2D de la zona debe estar en Is Trigger.", this);

            if (snake == null)
            {
                Debug.LogError(name + " necesita el objeto de la serpiente asignado.", this);
                enabled = false;
                return;
            }

            // Busca en el objeto y en sus hijos: funciona tanto si arrastras el padre como el hijo "Visual".
            flipbook = snake.GetComponentInChildren<SpriteFlipbook>();
            snakeCollider = snake.GetComponentInChildren<Collider2D>();

            if (flipbook == null || snakeCollider == null)
            {
                Debug.LogError(name + ": la serpiente necesita SpriteFlipbook y un Collider2D.", this);
                enabled = false;
                return;
            }

            snakeCollider.enabled = false;

            baseScale = snake.localScale;

            if (originMarker != null)
            {
                originOffset = originMarker.position - snake.position;

                if (endMarker != null)
                    baseSpan = Mathf.Abs(endMarker.position.x - originMarker.position.x);
            }
        }

        private void OnEnable()
        {
            if (flipbook == null) return;
            flipbook.FrameChanged += HandleFrameChanged;
            flipbook.Finished += HandleFinished;
        }

        private void OnDisable()
        {
            if (flipbook == null) return;
            flipbook.FrameChanged -= HandleFrameChanged;
            flipbook.Finished -= HandleFinished;
        }

        // Stay (y no Enter): si Mino tiene varios colliders, se recupera solo aunque uno salga.
        private void OnTriggerStay2D(Collider2D other)
        {
            if (target != null) return;

            IKillable killable = other.GetComponentInParent<IKillable>();
            if (killable == null) return;

            target = killable;
            targetBody = other.attachedRigidbody;
            targetTransform = targetBody != null ? targetBody.transform : other.transform;

            if (!striking) nextStrikeTime = Time.time + initialDelay;

            if (debugLog) Debug.Log(name + ": Mino entro a la zona de la serpiente.", this);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (target == null) return;

            Transform t = other.attachedRigidbody != null ? other.attachedRigidbody.transform : other.transform;
            if (t == targetTransform)
            {
                target = null;
                targetTransform = null;
                targetBody = null;
            }
        }

        private void Update()
        {
            if (target == null) return;
            if (targetTransform == null) { target = null; return; }

            if (striking || Time.time < nextStrikeTime) return;

            StrikeSpot spot = ChooseSpot();
            if (spot == null) return;

            Begin(spot);
        }

        /// <summary>Punto mas cercano que este por delante de Mino (en la direccion del recorrido).</summary>
        private StrikeSpot ChooseSpot()
        {
            if (spots == null || spots.Length == 0) return null;

            if (choice == SpotChoice.Random) return ChooseRandomSpot();

            Vector2 dir = routeDirection.sqrMagnitude > 0.0001f ? routeDirection.normalized : Vector2.right;

            // Donde estara Mino cuando la serpiente llegue a su zona peligrosa.
            Vector2 predicted = targetTransform.position;
            if (targetBody != null) predicted += targetBody.linearVelocity * leadSeconds;
            float targetProgress = Vector2.Dot(predicted, dir);

            StrikeSpot best = null;
            float bestProgress = float.MaxValue;
            float bestDistance = float.MaxValue;
            StrikeSpot furthest = null;
            float furthestProgress = float.MinValue;

            foreach (StrikeSpot spot in spots)
            {
                if (spot == null || spot.point == null) continue;

                float p = Vector2.Dot(spot.point.position, dir);

                if (p > furthestProgress)
                {
                    furthest = spot;
                    furthestProgress = p;
                }

                if (choice == SpotChoice.NearestToTarget)
                {
                    float d = Mathf.Abs(p - targetProgress);
                    if (d < bestDistance)
                    {
                        best = spot;
                        bestDistance = d;
                    }
                }
                else if (p >= targetProgress + minAheadDistance && p < bestProgress)
                {
                    best = spot;
                    bestProgress = p;
                }
            }

            return best != null ? best : (useLastSpotIfNoneAhead ? furthest : null);
        }

        /// <summary>
        /// Al azar entre los puntos validos: lejos de Mino (minDistanceFromTarget) y, si se pide,
        /// distinto del anterior. Si el filtro deja la lista vacia, se relaja para que siempre salga alguno.
        /// </summary>
        private StrikeSpot ChooseRandomSpot()
        {
            Vector2 dir = routeDirection.sqrMagnitude > 0.0001f ? routeDirection.normalized : Vector2.right;
            Vector2 predicted = targetTransform.position;
            if (targetBody != null) predicted += targetBody.linearVelocity * leadSeconds;
            float targetProgress = Vector2.Dot(predicted, dir);

            candidates.Clear();
            foreach (StrikeSpot spot in spots)
            {
                if (spot == null || spot.point == null) continue;
                if (avoidRepeat && spot == lastSpot && spots.Length > 1) continue;
                if (minDistanceFromTarget > 0f &&
                    Mathf.Abs(Vector2.Dot(spot.point.position, dir) - targetProgress) < minDistanceFromTarget) continue;
                candidates.Add(spot);
            }

            // Si nada cumple, se ignoran los filtros: mejor un ataque cercano que ninguno.
            if (candidates.Count == 0)
            {
                foreach (StrikeSpot spot in spots)
                    if (spot != null && spot.point != null && !(avoidRepeat && spot == lastSpot && spots.Length > 1))
                        candidates.Add(spot);
            }

            return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
        }

        private void Begin(StrikeSpot spot)
        {
            lastSpot = spot;
            Sprite[] frames = spot.frames != null && spot.frames.Length > 0 ? spot.frames : defaultFrames;
            if (frames == null || frames.Length == 0) return;

            striking = true;
            snakeCollider.enabled = false;
            PlaceSnake(spot);
            flipbook.Play(frames, spot.flipX);

            if (debugLog) Debug.Log(name + ": ataque en " + spot.point.name, this);
        }

        /// <summary>
        /// Coloca la serpiente para que su ORIGEN (donde nace) quede exactamente en el punto de ataque.
        /// Si hay un punto de destino, la escala para que la parabola termine alli.
        /// </summary>
        private void PlaceSnake(StrikeSpot spot)
        {
            // Sin marcador de origen: se centra el dibujo en el punto (comportamiento simple).
            if (originMarker == null)
            {
                snake.SetPositionAndRotation(spot.point.position, spot.point.rotation);
                return;
            }

            float scale = 1f;
            if (landingPoint != null && baseSpan > 0.01f)
            {
                float span = Mathf.Abs(landingPoint.position.x - spot.point.position.x);
                scale = Mathf.Clamp(span / baseSpan, minScale, maxScale);
            }

            scale *= sizeMultiplier;
            snake.localScale = baseScale * scale;

            Vector2 offset = originOffset * scale;
            if (spot.flipX) offset.x = -offset.x;

            Vector3 position = spot.point.position;
            position.x -= offset.x;
            position.y -= offset.y;
            snake.SetPositionAndRotation(position, Quaternion.identity);
        }

        // El collider solo esta activo en los cuadros peligrosos.
        private void HandleFrameChanged(int frame)
        {
            snakeCollider.enabled = frame >= dangerFrameStart && frame <= dangerFrameEnd;
        }

        private void HandleFinished()
        {
            striking = false;
            snakeCollider.enabled = false;
            nextStrikeTime = Time.time + Random.Range(cooldownRange.x, cooldownRange.y);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            if (spots != null)
                foreach (StrikeSpot spot in spots)
                    if (spot != null && spot.point != null)
                        Gizmos.DrawWireSphere(spot.point.position, 0.3f);

            Vector2 dir = routeDirection.sqrMagnitude > 0.0001f ? routeDirection.normalized : Vector2.right;
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position, dir * 2f);
        }
    }
}