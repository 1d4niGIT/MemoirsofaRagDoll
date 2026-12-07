using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RagDoll.GameFlow;

namespace RagDoll.UI
{
    /// <summary>
    /// Menu principal: Play, Settings, Extras y Quit, mas el panel de Controles
    /// (se abre desde el boton CONTROLS de Settings).
    /// Escape (o B / Circulo en el mando) retrocede un nivel:
    /// Controles -> Settings -> Menu.
    /// </summary>
    public class MainMenuView : MonoBehaviour
    {
        [Header("Escena")]
        [SerializeField] private string firstLevelScene = "Nivel1";
        [SerializeField] private string introScene = "Intro";   // vinetas siempre (dejalo vacio para no usarla)

        [Header("Paneles")]
        [SerializeField] private GameObject menuPanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private GameObject extrasPanel;
        [SerializeField] private GameObject controlsPanel;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private GameObject galleryPanel;

        [Header("Primer boton seleccionado (teclado / mando)")]
        [SerializeField] private Selectable menuFirstSelected;
        [SerializeField] private Selectable settingsFirstSelected;
        [SerializeField] private Selectable extrasFirstSelected;
        [SerializeField] private Selectable controlsFirstSelected;
        [SerializeField] private Selectable creditsFirstSelected;
        [SerializeField] private Selectable galleryFirstSelected;

        private void Start()
        {
            Time.timeScale = 1f;
            ShowMenu();
        }

        private void Update()
        {
            if (menuPanel.activeSelf) return;

            bool back = (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
                     || (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame);
            if (!back) return;

            // Desde Controles se vuelve a Settings; desde lo demas, al menu.
            if (controlsPanel != null && controlsPanel.activeSelf) OpenSettings();
            else ShowMenu();
            if (controlsPanel != null && controlsPanel.activeSelf) OpenSettings();
            else if ((creditsPanel != null && creditsPanel.activeSelf)
                  || (galleryPanel != null && galleryPanel.activeSelf)) OpenExtras();
            else ShowMenu();
        }

        // ---------- Botones (OnClick) ----------
        public void Play()
        {
            CheckpointState.Clear();
            LevelIntroState.RequestIntro();

            SceneManager.LoadScene(string.IsNullOrEmpty(introScene) ? firstLevelScene : introScene);
        }

        public void OpenSettings() => ShowOnly(settingsPanel, settingsFirstSelected);
        public void OpenExtras() => ShowOnly(extrasPanel, extrasFirstSelected);
        public void OpenControls() => ShowOnly(controlsPanel, controlsFirstSelected);
        public void OpenCredits() => ShowOnly(creditsPanel, creditsFirstSelected);
        public void OpenGallery() => ShowOnly(galleryPanel, galleryFirstSelected);

        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        public void BackToMenu() => ShowMenu();

        // ---------- Interno ----------
        private void ShowMenu() => ShowOnly(menuPanel, menuFirstSelected);

        private void ShowOnly(GameObject panel, Selectable firstSelected)
        {
            menuPanel.SetActive(panel == menuPanel);
            settingsPanel.SetActive(panel == settingsPanel);
            extrasPanel.SetActive(panel == extrasPanel);
            if (controlsPanel != null) controlsPanel.SetActive(panel == controlsPanel);
            if (creditsPanel != null) creditsPanel.SetActive(panel == creditsPanel);
            if (galleryPanel != null) galleryPanel.SetActive(panel == galleryPanel);

            if (firstSelected != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(firstSelected.gameObject);
        }
    }
}