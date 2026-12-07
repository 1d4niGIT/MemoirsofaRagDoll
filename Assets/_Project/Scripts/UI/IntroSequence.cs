using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RagDoll.UI
{
    /// <summary>
    /// Intro de vinetas (escena "Intro"), con efecto de cuento. Las vinetas se detectan solas: cada hijo de
    /// "Vinetas Root" (el Canvas) es una vineta, y salen en el ORDEN de la jerarquia (de arriba a abajo).
    /// Dentro de cada vineta se buscan estos objetos POR NOMBRE:
    ///   ArteGroup  (con un CanvasGroup)  y, dentro de el, "Arte": el arte; hace fade y un zoom lento,
    ///   Marco                            el marco negro con el hueco; "respira" y NUNCA se desvanece,
    ///   Texto      (opcional, con un TextMeshPro)  aparece palabra por palabra despues del arte.
    /// Solo la vineta que toca esta encendida: los marcos son opacos y, encendidos a la vez, solo se veria
    /// el hueco que tienen en comun.
    /// Clic / Espacio / Enter / boton del mando: siguiente. Escape (o Start): salta toda la intro.
    /// Al terminar (o saltar) guarda que ya se vio y carga el nivel. MainMenuView.Play decide si se muestra.
    /// </summary>
    public class IntroSequence : MonoBehaviour
    {
        /// <summary>Clave de PlayerPrefs: 1 si el jugador ya vio la intro.</summary>
        public const string SeenKey = "IntroSeen";

        private class Vineta
        {
            public GameObject root;
            public CanvasGroup group;
            public RectTransform art;
            public RectTransform frame;
            public CanvasGroup text;   // opcional
            public TMP_Text words;     // el texto TMP de "Texto" (palabra por palabra)
            public int wordCount;
        }

        [Header("Vinetas")]
        [SerializeField] private Transform vinetasRoot;   // el Canvas (si esta vacio, se busca solo)

        [Header("Tiempos (segundos)")]
        [SerializeField] private float startDelay = 0.5f;
        [SerializeField] private float fadeTime = 0.8f;
        [SerializeField] private bool autoAdvance = true;   // si no, solo avanza con clic o tecla
        [SerializeField] private float holdTime = 4f;       // cuanto se queda cada vineta (si autoAdvance)

        [Header("Efecto de cuento")]
        [SerializeField] private float zoomAmount = 0.06f;      // cuanto se acerca el arte (0.06 = 6%)
        [SerializeField] private float zoomDuration = 8f;       // en cuantos segundos llega a ese zoom
        [SerializeField] private float breathAmount = 0.04f;    // cuanto crece el marco en cada latido (0.04 = 4%)
        [SerializeField] private float breathsPerSecond = 0.4f; // velocidad del latido
        [SerializeField] private float textDelay = 1.5f;        // el texto empieza despues del arte
        [SerializeField] private float wordsPerSecond = 3f;     // palabras que aparecen por segundo

        [Header("Narrador")]
        [SerializeField] private AudioClip[] narraciones;   // una por vineta, en el mismo orden de la jerarquia
        [SerializeField, Range(0f, 1f)] private float narrationVolume = 1f;
        [SerializeField] private float narrationDelay = 0.3f; // segundos de espera antes de que empiece a hablar

        [Header("Escena")]
        [SerializeField] private string nextScene = "Nivel1";

        private readonly List<Vineta> panels = new List<Vineta>();
        private Vineta current;
        private float elapsed;
        private bool skipRequested;
        private AudioSource narrator;

        private void Start()
        {
            if (vinetasRoot == null)
            {
                Canvas canvas = FindFirstObjectByType<Canvas>();
                if (canvas != null) vinetasRoot = canvas.transform;
            }

            CollectPanels();

            if (panels.Count == 0)
            {
                Debug.LogWarning("IntroSequence: no se encontro ninguna vineta (cada una necesita un hijo 'ArteGroup' con CanvasGroup).", this);
                Finish();
                return;
            }

            foreach (Vineta v in panels)
            {
                v.group.alpha = 0f;
                v.group.blocksRaycasts = false;
                if (v.text != null) v.text.alpha = 0f;
                if (v.words != null) v.words.maxVisibleWords = 0;
                v.root.SetActive(false);   // todas apagadas; se encienden de a una
            }

            narrator = gameObject.AddComponent<AudioSource>();
            narrator.playOnAwake = false;
            narrator.spatialBlend = 0f; // 2D

            StartCoroutine(Run());
        }

        /// <summary>Arma la lista de vinetas desde la jerarquia, en orden, buscando los hijos por nombre.</summary>
        private void CollectPanels()
        {
            foreach (Transform child in vinetasRoot)
            {
                Transform artGroup = child.Find("ArteGroup");
                if (artGroup == null) continue;

                CanvasGroup group = artGroup.GetComponent<CanvasGroup>();
                if (group == null)
                {
                    Debug.LogWarning("IntroSequence: '" + child.name + "/ArteGroup' no tiene Canvas Group.", child);
                    continue;
                }

                Transform text = child.Find("Texto");
                TMP_Text words = text != null ? text.GetComponentInChildren<TMP_Text>(true) : null;
                CanvasGroup textGroup = null;
                if (text != null)
                {
                    textGroup = text.GetComponent<CanvasGroup>();
                    if (textGroup == null) textGroup = text.gameObject.AddComponent<CanvasGroup>();
                }

                panels.Add(new Vineta
                {
                    root = child.gameObject,
                    group = group,
                    art = artGroup.Find("Arte") as RectTransform,
                    frame = child.Find("Marco") as RectTransform,
                    text = textGroup,
                    words = words,
                    wordCount = words != null
                        ? words.text.Split(new[] { ' ', '\n' }, System.StringSplitOptions.RemoveEmptyEntries).Length
                        : 0
                });
            }
        }

        private IEnumerator Run()
        {
            yield return Wait(startDelay);

            Vineta previous = null;

            int index = -1;
            foreach (Vineta v in panels)
            {
                index++;
                if (skipRequested) break;

                // La vineta nueva se enciende (con el arte aun invisible) y la anterior se apaga en el mismo
                // momento: el marco nuevo tapa todo y el hueco queda negro, sin dejar ver nada raro.
                v.root.SetActive(true);
                if (previous != null) previous.root.SetActive(false);
                previous = v;

                current = v;
                elapsed = 0f;
                ApplyEffects();

                // Narracion de esta vineta (si hay clip). narratingUntil dice cuando termina de hablar.
                AudioClip clip = narraciones != null && index < narraciones.Length ? narraciones[index] : null;
                float narratingUntil = 0f;
                if (clip != null)
                {
                    narrator.clip = clip;
                    narrator.volume = narrationVolume;
                    narrator.PlayDelayed(narrationDelay);
                    narratingUntil = Time.unscaledTime + narrationDelay + clip.length;
                }

                yield return Fade(v.group, 0f, 1f);

                // holdTime se cuenta desde que el texto termino de aparecer. Un clic mientras escribe lo completa;
                // el siguiente clic pasa a la otra vineta.
                float held = 0f;
                while (!skipRequested && !(autoAdvance && held >= holdTime))
                {
                    bool done = v.words == null || v.words.maxVisibleWords >= v.wordCount;   // texto completo
                    if (NextPressed())
                    {
                        if (done) break;
                        elapsed = textDelay + v.wordCount / wordsPerSecond;
                    }
                    // holdTime solo corre cuando el texto termino Y el narrador dejo de hablar.
                    if (done && Time.unscaledTime >= narratingUntil) held += Time.unscaledDeltaTime;
                    yield return null;
                }

                narrator.Stop();   // si avanzo con clic, se corta la narracion
                yield return Fade(v.group, v.group.alpha, 0f);
                current = null;
            }

            Finish();
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;

            if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame))
                skipRequested = true;

            if (current != null)
            {
                elapsed += Time.unscaledDeltaTime;
                ApplyEffects();
            }
        }

        /// <summary>Zoom lento del arte, latido del marco y aparicion del texto.</summary>
        private void ApplyEffects()
        {
            if (current.art != null)
            {
                float zoom = 1f + zoomAmount * Mathf.Clamp01(elapsed / zoomDuration);
                current.art.localScale = new Vector3(zoom, zoom, 1f);
            }

            if (current.frame != null)
            {
                // Solo crece (de 1 a 1 + breathAmount): si se achicara, los bordes del marco dejarian ver el arte.
                float wave = (Mathf.Sin(elapsed * breathsPerSecond * 2f * Mathf.PI) + 1f) * 0.5f;
                float beat = 1f + breathAmount * wave;
                current.frame.localScale = new Vector3(beat, beat, 1f);
            }

            // El texto aparece palabra por palabra despues del arte y se desvanece junto con el arte.
            if (current.text != null)
                current.text.alpha = current.group.alpha;
            if (current.words != null)
                current.words.maxVisibleWords = Mathf.FloorToInt(Mathf.Max(0f, elapsed - textDelay) * wordsPerSecond);
        }

        private IEnumerator Fade(CanvasGroup group, float from, float to)
        {
            float t = 0f;
            while (t < fadeTime && !skipRequested)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Lerp(from, to, t / fadeTime);
                yield return null;
            }

            group.alpha = skipRequested ? 0f : to;
        }

        private IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds && !skipRequested)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
        }

        private static bool NextPressed()
        {
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;

            return (mouse != null && mouse.leftButton.wasPressedThisFrame)
                || (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                || (pad != null && pad.buttonSouth.wasPressedThisFrame);
        }

        /// <summary>Para el boton "Saltar" (OnClick).</summary>
        public void Skip() => skipRequested = true;

        private void Finish()
        {
            SceneManager.LoadScene(nextScene);
        }
    }
}