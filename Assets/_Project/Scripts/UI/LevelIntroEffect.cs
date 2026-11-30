using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using RagDoll.GameFlow;

namespace RagDoll.UI
{
    /// <summary>
    /// Intro del nivel con 3 efectos a la vez:
    ///  1. Negro que se aclara poco a poco (alfa del CanvasGroup).
    ///  2. Imagen borrosa que se enfoca (Depth of Field Gaussian por codigo).
    ///  3. Revelado desde el centro hacia afuera con borde de ola (shader RadialWaveReveal).
    /// Solo se reproduce si el menu la pidio con LevelIntroState (boton Play), no al reiniciar.
    ///
  
    public class LevelIntroEffect : MonoBehaviour
    {
        [Header("Efecto 1 y 3: negro / ola")]
        [SerializeField] private Image overlayImage;
        [SerializeField] private CanvasGroup blackOverlay;

        [Header("Efecto 2: desenfoque")]
        [SerializeField] private Volume blurVolume;
        [SerializeField] private float maxBlurRadius = 1.5f;

        [Header("Tiempos (segundos)")]
        [SerializeField] private float blackHold = 0.6f;
        [SerializeField] private float waveDuration = 3f;   // revelado desde el centro
        [SerializeField] private float fadeDelay = 1f;      // cuando empieza a aclarar el negro
        [SerializeField] private float fadeDuration = 2.5f; // cuanto tarda en aclarar
        [SerializeField] private float blurDuration = 3.5f; // cuanto tarda en enfocar

        [Header("Pruebas")]
        [Tooltip("Reproduce la intro aunque no vengas del menu (para probar el nivel solo).")]
        [SerializeField] private bool alwaysPlay;

        private static readonly int ProgressId = Shader.PropertyToID("_Progress");

        private DepthOfField dof;
        private Material overlayMaterial;

        private void Awake()
        {
            bool play = LevelIntroState.Consume() || alwaysPlay;

            if (!play)
            {
                if (blackOverlay != null) blackOverlay.alpha = 0f;
                if (blurVolume != null) blurVolume.enabled = false;
                enabled = false;
                return;
            }

            // Copia del material para no modificar el asset del proyecto.
            overlayMaterial = new Material(overlayImage.material);
            overlayImage.material = overlayMaterial;

            // Primer frame ya negro y borroso, sin parpadeo.
            overlayMaterial.SetFloat(ProgressId, 0f);
            blackOverlay.alpha = 1f;
            SetupBlur();
        }

        private IEnumerator Start()
        {
            if (!enabled) yield break;

            if (blackHold > 0f) yield return new WaitForSecondsRealtime(blackHold);

            float total = Mathf.Max(waveDuration, fadeDelay + fadeDuration, blurDuration);
            for (float t = 0f; t < total; t += Time.unscaledDeltaTime)
            {
                float wave = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / waveDuration));
                float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - fadeDelay) / fadeDuration));
                float blur = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / blurDuration));

                overlayMaterial.SetFloat(ProgressId, wave);
                blackOverlay.alpha = 1f - fade;
                dof.gaussianMaxRadius.value = Mathf.Lerp(maxBlurRadius, 0f, blur);
                yield return null;
            }

            blackOverlay.alpha = 0f;
            dof.active = false;
        }

        private void OnDestroy()
        {
            if (overlayMaterial != null) Destroy(overlayMaterial);
        }

        private void SetupBlur()
        {
            if (!blurVolume.profile.TryGet(out dof))
                dof = blurVolume.profile.Add<DepthOfField>(true);

            dof.active = true;
            dof.mode.Override(DepthOfFieldMode.Gaussian);
            dof.gaussianStart.Override(0f);
            dof.gaussianEnd.Override(0.1f);
            dof.gaussianMaxRadius.Override(maxBlurRadius);
        }
    }
}