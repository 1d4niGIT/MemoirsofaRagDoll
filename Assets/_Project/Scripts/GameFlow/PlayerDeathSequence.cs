using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using RagDoll.Core;

namespace RagDoll.GameFlow
{
    /// <summary>
    /// Muerte estilo Little Nightmares: la camara se acerca un poco y la pantalla se oscurece;
    /// luego se recarga el nivel (Mino reaparece en el ultimo checkpoint) y la pantalla se aclara
    /// poco a poco. Va en un objeto vacio del nivel.
    /// Usa tiempo sin escalar, asi funciona aunque el juego este en camara lenta.
    /// </summary>
    public class PlayerDeathSequence : MonoBehaviour
    {
        [Header("Referencias")]
        [Tooltip("CanvasGroup del Canvas con la imagen negra a pantalla completa.")]
        [SerializeField] private CanvasGroup fade;
        [Tooltip("El CinemachineBrain de la Main Camera. Vacio = lo busca solo.")]
        [SerializeField] private CinemachineBrain brain;

        [Header("Camara")]
        [Tooltip("0.8 = la camara se acerca un 20 %.")]
        [SerializeField, Range(0.4f, 1f)] private float zoomAmount = 0.8f;

        [Header("Al morir")]
        [Tooltip("Espera antes de empezar, para ver la animacion de muerte.")]
        [SerializeField] private float deathDelay = 0.8f;
        [SerializeField] private float zoomDuration = 2f;
        [SerializeField] private float fadeOutDuration = 1.5f;
        [Tooltip("Tiempo en negro antes de recargar el nivel.")]
        [SerializeField] private float blackHold = 0.5f;

        [Header("Al revivir")]
        [SerializeField] private float fadeInDuration = 2.5f;
        [SerializeField] private bool zoomOutOnRevive = true;

        /// <summary>True desde que Mino muere hasta que se recarga el nivel.</summary>
        public static bool IsDying { get; private set; }

        private static bool fadeInPending;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            IsDying = false;
            fadeInPending = false;
        }

        private void Awake()
        {
            IsDying = false;

            if (brain == null) brain = FindFirstObjectByType<CinemachineBrain>();

            // Si venimos de una muerte, empieza en negro: no se ve ni un frame del nivel.
            fade.alpha = fadeInPending ? 1f : 0f;
        }

        private void OnEnable() => GameEvents.OnPlayerDied += HandlePlayerDied;
        private void OnDisable() => GameEvents.OnPlayerDied -= HandlePlayerDied;

        private void HandlePlayerDied()
        {
            if (IsDying) return;

            IsDying = true;
            StartCoroutine(DeathRoutine());
        }

        private IEnumerator DeathRoutine()
        {
            yield return new WaitForSecondsRealtime(deathDelay);

            CinemachineCamera live = GetLiveCamera();
            float startSize = live != null ? live.Lens.OrthographicSize : 0f;

            float total = Mathf.Max(zoomDuration, fadeOutDuration);
            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                if (live != null)
                    SetOrthoSize(live, Mathf.Lerp(startSize, startSize * zoomAmount, Progress(t, zoomDuration)));

                fade.alpha = Progress(t, fadeOutDuration);
                yield return null;
            }
            fade.alpha = 1f;

            yield return new WaitForSecondsRealtime(blackHold);

            fadeInPending = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        private IEnumerator Start()
        {
            if (!fadeInPending) yield break;
            fadeInPending = false;

            yield return null; // un frame: deja que Cinemachine coloque la camara

            CinemachineCamera live = zoomOutOnRevive ? GetLiveCamera() : null;
            float normalSize = live != null ? live.Lens.OrthographicSize : 0f;

            for (float t = 0f; t < fadeInDuration; t += Time.unscaledDeltaTime)
            {
                float k = Progress(t, fadeInDuration);
                fade.alpha = 1f - k;

                if (live != null)
                    SetOrthoSize(live, Mathf.Lerp(normalSize * zoomAmount, normalSize, k));

                yield return null;
            }

            fade.alpha = 0f;
            if (live != null) SetOrthoSize(live, normalSize);
        }

        // ---------- Utilidades ----------
        private CinemachineCamera GetLiveCamera()
            => brain != null ? brain.ActiveVirtualCamera as CinemachineCamera : null;

        private static void SetOrthoSize(CinemachineCamera cam, float size)
        {
            LensSettings lens = cam.Lens;
            lens.OrthographicSize = size;
            cam.Lens = lens;
        }

        // 0 -> 1 suavizado (empieza y termina despacio).
        private static float Progress(float time, float duration)
            => Mathf.SmoothStep(0f, 1f, time / Mathf.Max(0.01f, duration));
    }
}