using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RagDoll.Core;

namespace RagDoll.UI
{
    /// <summary>
    /// Panel de Settings: volumen, idioma, brillo, controles y reset.
    /// Va en el propio panel; al abrirlo (OnEnable) muestra los valores guardados.
    /// Los sliders y botones llaman a los metodos publicos desde su Inspector.
    /// </summary>
    public class SettingsView : MonoBehaviour
    {
        [SerializeField] private Slider volumeSlider;
        [SerializeField] private Slider brightnessSlider;
        [SerializeField] private TMP_Text languageLabel;
        [SerializeField] private GameObject controlsPanel;

        private void OnEnable()
        {
            RefreshUI();
            if (controlsPanel != null) controlsPanel.SetActive(false);
        }

        // Al cerrar el panel se guardan los cambios.
        private void OnDisable() => GameSettings.Save();

        private void RefreshUI()
        {
            // SetValueWithoutNotify: coloca el slider sin disparar su evento.
            volumeSlider.SetValueWithoutNotify(GameSettings.MasterVolume);
            brightnessSlider.SetValueWithoutNotify(GameSettings.Brightness);
            languageLabel.text = GameSettings.LanguageName;
        }

        // ---------- Sliders (On Value Changed, opcion "Dynamic float") ----------
        public void SetMasterVolume(float value) => GameSettings.SetMasterVolume(value);
        public void SetBrightness(float value) => GameSettings.SetBrightness(value);

        // ---------- Botones (OnClick) ----------
        public void NextLanguage()
        {
            GameSettings.NextLanguage();
            languageLabel.text = GameSettings.LanguageName;
        }

        public void OpenControls() => controlsPanel.SetActive(true);
        public void CloseControls() => controlsPanel.SetActive(false);

        public void ResetSettings()
        {
            GameSettings.ResetToDefaults();
            RefreshUI();
        }
    }
}