using System;
using UnityEngine;
using UnityEngine.UI;

namespace RagDoll.Core
{
    /// <summary>
    /// Ajustes del jugador (volumen, brillo, idioma). Se guardan en PlayerPrefs y se aplican solos
    /// al arrancar el juego, en cualquier escena.
    ///
    /// Brillo: un Canvas negro que vive entre escenas; su transparencia sube cuando bajas el brillo.
    /// </summary>
    public static class GameSettings
    {
        private const string VolumeKey = "settings.volume";
        private const string BrightnessKey = "settings.brightness";
        private const string LanguageKey = "settings.language";

        public const float MinBrightness = 0.25f; // nunca llega a negro total

        public static readonly string[] Languages = { "ENGLISH", "ESPAÑOL" };

        public static float MasterVolume { get; private set; } = 1f;
        public static float Brightness { get; private set; } = 1f;
        public static int LanguageIndex { get; private set; }
        public static string LanguageName => Languages[LanguageIndex];

        /// <summary>Cambio el idioma. Parametro: indice nuevo. Para futuros textos traducidos.</summary>
        public static event Action<int> OnLanguageChanged;

        private static Image overlay;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            MasterVolume = PlayerPrefs.GetFloat(VolumeKey, 1f);
            Brightness = Mathf.Clamp(PlayerPrefs.GetFloat(BrightnessKey, 1f), MinBrightness, 1f);
            LanguageIndex = Mathf.Clamp(PlayerPrefs.GetInt(LanguageKey, 0), 0, Languages.Length - 1);

            CreateBrightnessOverlay();
            ApplyAll();
        }

        public static void SetMasterVolume(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            AudioListener.volume = MasterVolume;
        }

        public static void SetBrightness(float value)
        {
            Brightness = Mathf.Clamp(value, MinBrightness, 1f);
            ApplyBrightness();
        }

        public static void NextLanguage()
        {
            LanguageIndex = (LanguageIndex + 1) % Languages.Length;
            OnLanguageChanged?.Invoke(LanguageIndex);
        }

        public static void ResetToDefaults()
        {
            SetMasterVolume(1f);
            SetBrightness(1f);
            LanguageIndex = 0;
            OnLanguageChanged?.Invoke(LanguageIndex);
            Save();
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(VolumeKey, MasterVolume);
            PlayerPrefs.SetFloat(BrightnessKey, Brightness);
            PlayerPrefs.SetInt(LanguageKey, LanguageIndex);
            PlayerPrefs.Save();
        }

        private static void ApplyAll()
        {
            AudioListener.volume = MasterVolume;
            ApplyBrightness();
        }

        private static void ApplyBrightness()
        {
            if (overlay == null) return;
            Color c = Color.black;
            c.a = 1f - Brightness;
            overlay.color = c;
        }

        private static void CreateBrightnessOverlay()
        {
            if (overlay != null) return;

            var root = new GameObject("BrightnessOverlay");
            UnityEngine.Object.DontDestroyOnLoad(root);

            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;

            var imageObject = new GameObject("Dim", typeof(RectTransform));
            imageObject.transform.SetParent(root.transform, false);

            overlay = imageObject.AddComponent<Image>();
            overlay.raycastTarget = false; // no bloquea clics

            var rect = overlay.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
    }
}