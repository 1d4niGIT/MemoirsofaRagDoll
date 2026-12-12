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
    ///   El contacto lo detecta el SnakeGrabHazard que va en el objeto de la serpiente.
    ///
    /// - Si la cabeza toca a Mino (ICapturable) puede LLEVARSELO hasta donde termina el arco (las pencas de
    ///   la izquierda en la ida, el punto de llegada en el regreso). Ver "Agarre".
    ///
    /// Objeto de la serpiente: SpriteRenderer + SpriteFlipbook + PolygonCollider2D (Is Trigger) +
    /// SpriteColliderSync + SnakeGrabHazard (+ Rigidbody2D Kinematic recomendado).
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

            [Tooltip("Destino propio de este punto (ej. las pencas de arriba). Vacio = usa el Landing Point general.")]
            public Transform landingOverride;
            [Tooltip("Apunta la parabola al destino en 2D: la inclina y la escala para que TERMINE en el destino aunque este mas arriba. Requiere Origin Marker y End Marker.")]
            public bool aimAtLanding;

            [Tooltip("Opcional: donde se clava la serpiente al REGRESAR a este punto (el spot sigue sirviendo para la salida y el aviso). Colocalo mas lejos de una plataforma para que el arco de vuelta no pase pegado. Vacio = usa el propio punto.")]
            public Transform returnPoint;
            [Tooltip("Si la serpiente puede REGRESAR a este punto. Desmarcalo en los puntos cuyo arco de regreso pasa muy pegado a una plataforma.")]
            public bool canBeReturnTarget = true;

            [Tooltip("Aviso de este punto (hijo con SnakeSpotWarning): las pencas que se mueven justo antes de salir. Vacio = sin aviso.")]
            public GameObject warning;
            [System.NonSerialized] public IStrikeWarning warningImpl;

            [Tooltip("Aviso del REGRESO a este punto (ej. el relleno que cae justo antes de que la serpiente vuelva a salir aqui). Vacio = sin aviso.")]
            public GameObject returnWarning;
            [System.NonSerialized] public IStrikeWarning returnWarningImpl;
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
        [Tooltip("El primer ataque tras entrar a la zona siempre sale del primer punto de la lista (ensenia el peligro). Los siguientes usan Choice.")]
        [SerializeField] private bool firstStrikeAtFirstSpot = true;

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
        [Tooltip("Tamano maximo cuando la serpiente APUNTA a un destino (Aim At Landing y el regreso). Debe ser lo bastante grande para que siempre llegue; si es corto, el dibujo se queda antes del destino.")]
        [SerializeField] private float aimMaxScale = 3f;
        [Tooltip("Multiplica el tamano final. Con Landing Point, el tamano lo decide la distancia al destino; con este valor lo agrandas o achicas sin cambiar eso (la parabola terminara mas alla o mas aca del destino).")]
        [SerializeField] private float sizeMultiplier = 1f;

        [Header("Aviso previo (VFX de anticipacion)")]
        [Tooltip("Segundos que dura el aviso antes de que aparezca la serpiente. Solo cuenta si el punto elegido tiene un aviso asignado.")]
        [SerializeField] private float warningTime = 1f;

        [Header("Regreso (la serpiente vuelve a un punto al azar)")]
        [Tooltip("Al terminar el recorrido, la serpiente hace el camino de vuelta (el mismo dibujo al reves) y aparece en un punto al azar. Requiere Origin Marker y End Marker.")]
        [SerializeField] private bool returnTrip = true;
        [Tooltip("Segundos que espera escondida entre las pencas antes de volver.")]
        [SerializeField] private float returnPause = 0.4f;
        [Tooltip("Si el regreso tambien mata. Apagado = solo es visual.")]
        [SerializeField] private bool returnIsDangerous = true;
        [Tooltip("Si Mino esta DEBAJO del arco de regreso (entre la penca de la izquierda y el punto de llegada), ese regreso no lo mata. Asi nadie muere por quedarse en la plataforma por la que pasa el arco.")]
        [SerializeField] private bool spareTargetUnderReturnArc = true;
        [Tooltip("Margen extra (en unidades) a cada lado del arco para considerar que Mino esta debajo.")]
        [SerializeField] private float underArcMargin = 1.5f;
        [Tooltip("Zona de LLEGADA (radio en unidades alrededor del punto donde se clava la cabeza) donde el regreso SIEMPRE puede matar, aunque Mino este bajo el arco.")]
        [SerializeField] private float landingDangerRadius = 2.5f;
        [Tooltip("Cuadros peligrosos del REGRESO (en el dibujo espejado, los primeros cuadros son los de la penca). Sube el inicio para que el tramo cercano a la plataforma no mate.")]
        [SerializeField] private int returnDangerFrameStart = 4;
        [SerializeField] private int returnDangerFrameEnd = 20;

        [Header("Agarre")]
        [Tooltip("Largo de la zona de CABEZA, medido desde la punta hacia el cuerpo, con la serpiente a tamano normal (se escala solo con el tamano de cada ataque). Debe cubrir todo el bloque de la cabeza. Si Mino toca esa zona, se lo lleva; si toca el cuerpo, muere al instante.")]
        [SerializeField] private float headLength = 5f;

        [Header("Recorrido de Mino dentro de la serpiente")]
        [Tooltip("Altura (en unidades) a la que sube el recorrido por encima de la linea recta entre donde lo agarran y el destino. Hace que Mino y la camara viajen por el cielo en arco, como la serpiente. Sube o baja hasta que coincida con la altura de su arco.")]
        [SerializeField] private float carryArcHeight = 20f;

        [Header("Mino al llegar (efecto fantasma)")]
        [Range(0f, 1f)][SerializeField] private float ghostAlpha = 0.5f;
        [Tooltip("Opcional: material con contorno blanco. Vacio = solo transparencia.")]
        [SerializeField] private Material ghostMaterial;

        [Header("Tiempos")]
        [SerializeField] private float initialDelay = 1f;                // espera antes del primer ataque al entrar
        [SerializeField] private Vector2 cooldownRange = new Vector2(1.5f, 3f);   // descanso entre ataques

        [Header("Peligro (indices de cuadro, empiezan en 0)")]
        [SerializeField] private int dangerFrameStart = 4;
        [SerializeField] private int dangerFrameEnd = 20;

        [Header("Sonido")]
        [Tooltip("Suena durante el aviso, justo antes de que salga la serpiente.")]
        [SerializeField] private AudioClip anticipationSound;
        [Tooltip("Suena mientras la serpiente recorre su arco (ida y regreso). Se corta al terminar cada recorrido.")]
        [SerializeField] private AudioClip slitherSound;
        [SerializeField, Range(0f, 1f)] private float soundVolume = 1f;

        [Header("Depuracion")]
        [SerializeField] private bool debugLog = false;

        private Collider2D zone;
        private AudioSource slitherSource;
        private AudioSource anticipationSource;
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
        private bool introDone;
        private StrikeSpot pendingSpot;     // punto anunciado, esperando a que termine el aviso
        private StrikeSpot returnSpot;      // punto de regreso ya elegido (para avisar durante la pausa)
        private float pendingStrikeTime;
        private Vector2 baseVector;   // del origen al final del dibujo, tal como lo dejaste
        private Vector2 endOffset;    // del centro del dibujo a su final, tal como lo dejaste

        // Estado del recorrido actual (ida / regreso).
        private StrikeSpot currentSpot;
        private Sprite[] currentFrames;
        private bool currentFlip;
        private bool returning;
        private bool returnPending;
        private bool returnHarmless;   // este regreso no mata (Mino esta debajo del arco)
        private float returnAt;
        private Vector2 lastEnd;      // donde quedo el final del dibujo en la ida: de ahi parte el regreso
        private SnakeGrabHazard grab;
        private Vector2 carryFrom;         // donde lo agarro la cabeza
        private float carryStartTime;
        private float carryDuration;       // dura lo que le falta a la animacion
        private ICapturable carried;         // a quien lleva ahora (null = nadie)
        private Vector2 placedOrigin;      // donde nace el arco en este recorrido
        private readonly System.Collections.Generic.List<Collider2D> minoColliders = new System.Collections.Generic.List<Collider2D>();
        private readonly System.Collections.Generic.List<Vector2> headPoints = new System.Collections.Generic.List<Vector2>();
        private readonly System.Collections.Generic.List<Vector2> pathBuffer = new System.Collections.Generic.List<Vector2>();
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
            grab = snake.GetComponentInChildren<SnakeGrabHazard>();

            // El sonido del recorrido viaja con la serpiente; el del aviso sale del punto donde va a aparecer.
            slitherSource = WorldSfx.Create(snake.gameObject);
            anticipationSource = WorldSfx.Create(new GameObject("SnakeAnticipationAudio"));
            anticipationSource.transform.SetParent(transform, false);

            if (spots != null)
                foreach (StrikeSpot spot in spots)
                {
                    if (spot == null) continue;
                    if (spot.warning != null)
                        spot.warningImpl = spot.warning.GetComponentInChildren<IStrikeWarning>();
                    if (spot.returnWarning != null)
                        spot.returnWarningImpl = spot.returnWarning.GetComponentInChildren<IStrikeWarning>();
                }

            baseScale = snake.localScale;

            if (originMarker != null)
            {
                originOffset = originMarker.position - snake.position;

                if (endMarker != null)
                {
                    baseSpan = Mathf.Abs(endMarker.position.x - originMarker.position.x);
                    baseVector = endMarker.position - originMarker.position;
                    endOffset = endMarker.position - snake.position;
                }
            }
        }

        private void OnEnable()
        {
            if (flipbook == null) return;
            flipbook.FrameChanged += HandleFrameChanged;
            flipbook.Finished += HandleFinished;
            if (grab != null) grab.Touched += HandleTouched;
        }

        private void OnDisable()
        {
            if (flipbook == null) return;
            flipbook.FrameChanged -= HandleFrameChanged;
            flipbook.Finished -= HandleFinished;
            if (grab != null) grab.Touched -= HandleTouched;
            ReleaseCarried();   // seguridad: nunca dejar a Mino sin fisica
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
                introDone = false;   // al volver a entrar, repite el primer ataque de aviso
            }
        }

        private void Update()
        {
            // Mino va oculto "dentro" de la serpiente: su posicion se desliza al destino (la camara base lo sigue sola).
            if (carried != null)
            {
                float t = Mathf.Clamp01((Time.time - carryStartTime) / carryDuration);

                // Curva (Bezier cuadratica): sale de donde lo agarraron, sube y baja hasta el destino.
                float k = Mathf.SmoothStep(0f, 1f, t);
                // Arco por el cielo solo cuando la serpiente SALE (ida); al regresar (baja) va directo.
                float arc = returning ? 0f : 2f * carryArcHeight;
                Vector2 control = (carryFrom + lastEnd) * 0.5f + Vector2.up * arc;
                Vector2 position = (1f - k) * (1f - k) * carryFrom + 2f * (1f - k) * k * control + k * k * lastEnd;
                carried.MoveTo(position);
            }

            // Pausa entre la ida y el regreso (la serpiente esta escondida entre las pencas).
            if (returnPending)
            {
                if (Time.time >= returnAt) BeginReturn();
                return;
            }

            // Un ataque ya anunciado sigue su curso aunque Mino salga de la zona: el aviso ya se vio.
            if (pendingSpot != null)
            {
                if (Time.time >= pendingStrikeTime)
                {
                    StrikeSpot announced = pendingSpot;
                    pendingSpot = null;
                    Begin(announced);
                }
                return;
            }

            if (target == null) return;
            if (targetTransform == null) { target = null; return; }

            if (striking || Time.time < nextStrikeTime) return;

            StrikeSpot spot = firstStrikeAtFirstSpot && !introDone ? FirstSpot() : ChooseSpot();
            if (spot == null) return;

            Announce(spot);
        }

        /// <summary>Si el punto tiene aviso, lo reproduce y retrasa el ataque; si no, ataca ya.</summary>
        private void Announce(StrikeSpot spot)
        {
            if (spot.warningImpl == null || warningTime <= 0f)
            {
                Begin(spot);
                return;
            }

            striking = true;                       // nadie mas puede empezar mientras tanto
            pendingSpot = spot;
            pendingStrikeTime = Time.time + warningTime;
            spot.warningImpl.Play(warningTime);

            if (anticipationSound != null)
            {
                anticipationSource.transform.position = spot.point.position;
                anticipationSource.PlayOneShot(anticipationSound, soundVolume);
            }

            if (debugLog) Debug.Log(name + ": aviso en " + spot.point.name, this);
        }

        /// <summary>Punto mas cercano que este por delante de Mino (en la direccion del recorrido).</summary>
        private StrikeSpot ChooseSpot()
        {
            if (spots == null || spots.Length == 0) return null;

            if (choice == SpotChoice.Random) return ChooseRandomSpot(avoidRepeat);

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
        private StrikeSpot ChooseRandomSpot(bool avoidLast, bool forReturn = false)
        {
            Vector2 dir = routeDirection.sqrMagnitude > 0.0001f ? routeDirection.normalized : Vector2.right;

            bool hasTarget = targetTransform != null;
            float targetProgress = 0f;
            if (hasTarget)
            {
                Vector2 predicted = targetTransform.position;
                if (targetBody != null) predicted += targetBody.linearVelocity * leadSeconds;
                targetProgress = Vector2.Dot(predicted, dir);
            }

            candidates.Clear();
            foreach (StrikeSpot spot in spots)
            {
                if (spot == null || spot.point == null) continue;
                if (forReturn && !spot.canBeReturnTarget) continue;
                if (avoidLast && spot == lastSpot && spots.Length > 1) continue;
                if (hasTarget && minDistanceFromTarget > 0f &&
                    Mathf.Abs(Vector2.Dot(spot.point.position, dir) - targetProgress) < minDistanceFromTarget) continue;
                candidates.Add(spot);
            }

            // Si nada cumple, se ignoran los filtros: mejor un ataque cercano que ninguno.
            if (candidates.Count == 0)
            {
                foreach (StrikeSpot spot in spots)
                    if (spot != null && spot.point != null && !(forReturn && !spot.canBeReturnTarget)
                        && !(avoidLast && spot == lastSpot && spots.Length > 1))
                        candidates.Add(spot);
            }

            return candidates.Count > 0 ? candidates[Random.Range(0, candidates.Count)] : null;
        }

        private StrikeSpot FirstSpot()
        {
            if (spots == null) return null;
            foreach (StrikeSpot spot in spots)
                if (spot != null && spot.point != null) return spot;
            return null;
        }

        private void Begin(StrikeSpot spot)
        {
            lastSpot = spot;
            introDone = true;
            Sprite[] frames = spot.frames != null && spot.frames.Length > 0 ? spot.frames : defaultFrames;
            if (frames == null || frames.Length == 0) { striking = false; return; }

            striking = true;
            returning = false;
            returnHarmless = false;
            currentSpot = spot;
            currentFrames = frames;
            currentFlip = spot.flipX;

            snakeCollider.enabled = false;
            PlaceSnake(spot);
            flipbook.Play(frames, spot.flipX);
            PlaySlither();

            if (debugLog) Debug.Log(name + ": ataque en " + spot.point.name, this);
        }

        /// <summary>
        /// REGRESO: el mismo dibujo, ESPEJADO y en orden normal. La serpiente vuelve a nacer en la penca
        /// donde termino la ida y, con la cabeza por delante, dibuja el arco hasta un punto al azar.
        /// </summary>
        private void BeginReturn()
        {
            returnPending = false;

            StrikeSpot back = returnSpot != null ? returnSpot
                : spots != null && spots.Length > 0 ? ChooseRandomSpot(true, true) : null;
            returnSpot = null;
            if (back == null || currentFrames == null) { FinishRoute(); return; }

            returning = true;
            snakeCollider.enabled = false;

            Vector3 destination = back.returnPoint != null ? back.returnPoint.position : back.point.position;

            // Se decide ANTES de colocar la serpiente (lastEnd todavia es donde acabo la ida).
            returnHarmless = false;
            if (spareTargetUnderReturnArc && targetTransform != null)
            {
                float x = targetTransform.position.x;
                float minX = Mathf.Min(lastEnd.x, destination.x) - underArcMargin;
                float maxX = Mathf.Max(lastEnd.x, destination.x) + underArcMargin;
                bool underArc = x >= minX && x <= maxX;
                bool atLanding = Mathf.Abs(x - destination.x) <= landingDangerRadius;   // donde se clava la cabeza: sigue siendo peligroso
                returnHarmless = underArc && !atLanding;
            }

            // Origen del dibujo (donde nace) = donde acabo la ida. Final del dibujo (donde se clava la cabeza) = punto elegido.
            bool mirrored = !currentFlip;
            PlaceAimedBetween(lastEnd, destination, mirrored);
            flipbook.Play(currentFrames, mirrored);
            PlaySlither();

            if (debugLog) Debug.Log(name + ": regreso a " + (back.returnPoint != null ? back.returnPoint.name : back.point.name), this);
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

            Transform landing = spot.landingOverride != null ? spot.landingOverride : landingPoint;

            if (spot.aimAtLanding && landing != null && endMarker != null && baseVector.sqrMagnitude > 0.0001f)
            {
                PlaceAimedBetween(spot.point.position, landing.position, spot.flipX);
                return;
            }

            float scale = 1f;
            if (landing != null && baseSpan > 0.01f)
            {
                float span = Mathf.Abs(landing.position.x - spot.point.position.x);
                scale = Mathf.Clamp(span / baseSpan, minScale, maxScale);
            }

            ApplyPlacement(spot.point.position, scale * sizeMultiplier, Quaternion.identity, spot.flipX);
        }

        /// <summary>
        /// Apunta en 2D: escala y gira la serpiente para que su ORIGEN quede en "spotPosition"
        /// y su FINAL en "targetPosition" (aunque este mas arriba).
        /// </summary>
        private void PlaceAimedBetween(Vector3 spotPosition, Vector2 targetPosition, bool mirror)
        {
            Vector2 drawn = baseVector;
            if (mirror) drawn.x = -drawn.x;

            Vector2 wanted = targetPosition - (Vector2)spotPosition;
            if (wanted.sqrMagnitude < 0.0001f || drawn.sqrMagnitude < 0.0001f) wanted = drawn;

            // Al apuntar, lo importante es LLEGAR al destino: el limite superior es aimMaxScale, no maxScale.
            float scale = Mathf.Clamp(wanted.magnitude / drawn.magnitude, minScale, Mathf.Max(aimMaxScale, maxScale)) * sizeMultiplier;
            Quaternion rotation = Quaternion.Euler(0f, 0f, Vector2.SignedAngle(drawn, wanted));

            ApplyPlacement(spotPosition, scale, rotation, mirror);
        }

        /// <summary>Pone la serpiente con su origen en "spotPosition" y recuerda donde queda su final.</summary>
        private void ApplyPlacement(Vector3 spotPosition, float scale, Quaternion rotation, bool mirror)
        {
            snake.localScale = baseScale * scale;

            Vector2 origin = originOffset * scale;
            Vector2 end = endOffset * scale;
            if (mirror) { origin.x = -origin.x; end.x = -end.x; }

            Vector2 rotatedOrigin = rotation * (Vector3)origin;
            Vector2 rotatedEnd = rotation * (Vector3)end;

            Vector3 position = spotPosition;
            position.x -= rotatedOrigin.x;
            position.y -= rotatedOrigin.y;
            snake.SetPositionAndRotation(position, rotation);

            lastEnd = (Vector2)position + rotatedEnd;
            placedOrigin = spotPosition;
        }

        // El collider solo esta activo en los cuadros peligrosos (y en el regreso, solo si se pidio).
        private void HandleFrameChanged(int frame)
        {
            if (carried != null) { snakeCollider.enabled = false; return; }

            if (returning)
            {
                snakeCollider.enabled = returnIsDangerous && !returnHarmless && frame >= returnDangerFrameStart && frame <= returnDangerFrameEnd;
                return;
            }

            snakeCollider.enabled = frame >= dangerFrameStart && frame <= dangerFrameEnd;
        }

        private void PlaySlither()
        {
            if (slitherSound == null) return;
            slitherSource.clip = slitherSound;
            slitherSource.volume = soundVolume;
            slitherSource.Play();
        }

        private void HandleFinished()
        {
            slitherSource.Stop();
            snakeCollider.enabled = false;
            FinishCarry();

            // Termino la ida: espera escondida y luego vuelve a un punto al azar.
            if (!returning && returnTrip && originMarker != null && endMarker != null)
            {
                returnPending = true;
                returnAt = Time.time + returnPause;

                // Se elige ya el punto de regreso para avisar durante la pausa (ej. relleno que cae ahi).
                returnSpot = spots != null && spots.Length > 0 ? ChooseRandomSpot(true, true) : null;
                if (returnSpot != null && returnSpot.returnWarningImpl != null)
                    returnSpot.returnWarningImpl.Play(returnPause);
                return;
            }

            FinishRoute();
        }

        /// <summary>Fin del recorrido completo: descansa y queda libre para el siguiente ataque.</summary>
        private void FinishRoute()
        {
            returning = false;
            returnPending = false;
            returnSpot = null;
            returnHarmless = false;
            striking = false;
            snakeCollider.enabled = false;
            ReleaseCarried();
            nextStrikeTime = Time.time + Random.Range(cooldownRange.x, cooldownRange.y);
        }

        // ---------- AGARRE ----------

        /// <summary>La cabeza toco algo: si es agarrable (Mino) se lo lleva; si no, lo mata como antes.</summary>
        private void HandleTouched(Collider2D other)
        {
            if (carried != null) return;   // ya lleva a alguien

            ICapturable capturable = other.GetComponentInParent<ICapturable>();

            // Solo la CABEZA se lo lleva: si lo toca el cuerpo (lejos de la punta), muere al instante.
            if (capturable == null && debugLog)
                Debug.Log(name + ": lo que toco la serpiente (" + other.name + ") no tiene PlayerCapture -> muere.", this);

            bool touchedHead = capturable != null && TouchesHead(other, capturable);

            if (!touchedHead)
            {
                if (debugLog)
                {
                    TryGetHead(out Vector2 tip);
                    Debug.Log(name + ": MUERE. cuadro " + flipbook.FrameIndex + " | Mino en " + (capturable != null ? capturable.Position : (Vector2)other.transform.position)
                              + " | punta calculada " + tip + " | origen " + placedOrigin + " | final del arco " + lastEnd + " | escala " + snake.localScale.x.ToString("F2") + (returning ? " | REGRESO" : " | IDA"), this);
                    Debug.Break();   // pausa el juego para ver el collider en la Scene
                }

                IKillable killable = other.GetComponentInParent<IKillable>();
                if (killable != null) killable.Kill();
                return;
            }

            carried = capturable;
            carryFrom = capturable.Position;
            carryStartTime = Time.time;
            carryDuration = Mathf.Max(0.05f, flipbook.RemainingTime);
            capturable.BeginCapture();
            snakeCollider.enabled = false;                 // no vuelve a golpear mientras lo lleva

            if (debugLog) Debug.Log(name + ": se llevo a Mino.", this);
        }

        /// <summary>
        /// True si el collider de Mino toca la zona de la cabeza: los puntos del contorno que estan a menos de
        /// "headLength" de la punta (el punto mas lejano al origen).
        /// </summary>
        private bool TouchesHead(Collider2D other, ICapturable capturable)
        {
            PolygonCollider2D poly = snakeCollider as PolygonCollider2D;
            if (poly == null || poly.pathCount == 0)
            {
                if (debugLog) Debug.Log(name + ": el collider de la serpiente (" + snakeCollider.name + ") no es PolygonCollider2D o no tiene contorno -> no se puede ubicar la cabeza.", this);
                return false;
            }

            // La zona de cabeza crece o se achica con el tamano de la serpiente en este ataque.
            float sizeFactor = baseScale.x != 0f ? Mathf.Abs(snake.localScale.x / baseScale.x) : 1f;
            float length = headLength * sizeFactor;

            headPoints.Clear();
            float maxDistance = 0f;

            for (int i = 0; i < poly.pathCount; i++)
            {
                poly.GetPath(i, pathBuffer);
                foreach (Vector2 local in pathBuffer)
                {
                    Vector2 world = poly.transform.TransformPoint(local);
                    headPoints.Add(world);
                    float d = Vector2.Distance(world, placedOrigin);
                    if (d > maxDistance) maxDistance = d;
                }
            }

            // Cualquier parte de Mino cuenta: se prueban todos sus colliders (no solo el que disparo el contacto).
            minoColliders.Clear();
            Component minoRoot = capturable as Component;
            if (minoRoot != null)
                foreach (Collider2D c in minoRoot.GetComponentsInChildren<Collider2D>())
                    if (c.enabled && !c.isTrigger) minoColliders.Add(c);
            if (minoColliders.Count == 0) minoColliders.Add(other);

            // Punto REAL de contacto: el punto de la serpiente mas cercano a Mino (si se solapan, el de mayor penetracion).
            bool found = false;
            float bestDistance = float.MaxValue;
            Vector2 contact = default;

            foreach (Collider2D c in minoColliders)
            {
                ColliderDistance2D d = snakeCollider.Distance(c);
                if (d.isValid && d.distance < bestDistance)
                {
                    bestDistance = d.distance;
                    contact = d.pointA;
                    found = true;
                }
            }

            // Es cabeza si ese punto esta dentro de la zona (cerca de la punta, medido desde el origen).
            float contactDistance = found ? Vector2.Distance(contact, placedOrigin) : 0f;
            float threshold = maxDistance - length;
            bool touches = found && contactDistance >= threshold;

            if (debugLog)
                Debug.Log(name + ": contacto a " + contactDistance.ToString("F2") + " del origen; la cabeza empieza en " + threshold.ToString("F2")
                          + " (largo total " + maxDistance.ToString("F2") + ", zona de cabeza " + length.ToString("F2") + ") -> " + (touches ? "se lo lleva" : "muere"), this);
            return touches;
        }

        /// <summary>
        /// La cabeza es la punta del dibujo MAS LEJANA al origen (donde nace la serpiente).
        /// Se saca del contorno del cuadro actual, asi sigue la animacion cuadro por cuadro.
        /// </summary>
        private bool TryGetHead(out Vector2 head)
        {
            head = default;

            PolygonCollider2D poly = snakeCollider as PolygonCollider2D;
            if (poly == null || poly.pathCount == 0) return false;

            headPoints.Clear();
            float maxSqr = 0f;

            for (int i = 0; i < poly.pathCount; i++)
            {
                poly.GetPath(i, pathBuffer);
                foreach (Vector2 local in pathBuffer)
                {
                    Vector2 world = poly.transform.TransformPoint(local);
                    headPoints.Add(world);
                    float d = (world - placedOrigin).sqrMagnitude;   // la cabeza es lo mas lejano al origen
                    if (d > maxSqr) maxSqr = d;
                }
            }

            if (headPoints.Count == 0) return false;

            // Promedio de los puntos que estan casi tan lejos como el mas lejano: una punta estable, que no salta de vertice en vertice.
            float maxDistance = Mathf.Sqrt(maxSqr);
            float minDistance = maxDistance - 0.75f;
            Vector2 sum = Vector2.zero;
            int count = 0;

            foreach (Vector2 p in headPoints)
                if (Vector2.Distance(p, placedOrigin) >= minDistance) { sum += p; count++; }

            if (count == 0) return false;
            head = sum / count;
            return true;
        }

        /// <summary>Termino el arco: Mino aparece en el destino, quieto, y muere.</summary>
        private void FinishCarry()
        {
            if (carried == null) return;

            ICapturable capturable = carried;
            carried = null;

            capturable.MoveTo(lastEnd);   // aparece en el punto de llegada del arco
            capturable.EndCapture();

            IKillable killable = (capturable as Component)?.GetComponentInParent<IKillable>();
            if (killable != null) killable.Kill();

            // Queda quieto donde llego: sin fisica, la plataforma no lo empuja hacia arriba.
            Rigidbody2D body = (capturable as Component)?.GetComponent<Rigidbody2D>();
            if (body != null) body.simulated = false;

            // Se ve "detras" de la plataforma: semitransparente y, si hay material, con contorno.
            foreach (SpriteRenderer r in (capturable as Component).GetComponentsInChildren<SpriteRenderer>())
            {
                if (ghostMaterial != null)
                {
                    r.material = ghostMaterial;   // la transparencia la pone el material (Vertex Color W), no el sprite
                    continue;
                }

                Color c = r.color;
                c.a = ghostAlpha;
                r.color = c;
            }
        }

        /// <summary>Suelta a quien lleve sin matarlo (cierre de seguridad).</summary>
        private void ReleaseCarried()
        {
            if (carried == null) return;

            ICapturable capturable = carried;
            carried = null;
            capturable.EndCapture();
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.green;
            if (spots != null)
                foreach (StrikeSpot spot in spots)
                    if (spot != null && spot.point != null)
                    {
                        Gizmos.DrawWireSphere(spot.point.position, 0.3f);
                        if (spot.returnPoint != null)
                        {
                            Gizmos.color = Color.cyan;
                            Gizmos.DrawWireSphere(spot.returnPoint.position, 0.25f);
                            Gizmos.DrawLine(spot.point.position, spot.returnPoint.position);
                            Gizmos.color = Color.green;
                        }
                    }

            Vector2 dir = routeDirection.sqrMagnitude > 0.0001f ? routeDirection.normalized : Vector2.right;
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position, dir * 2f);
        }
    }
}