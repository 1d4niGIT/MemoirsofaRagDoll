using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using RagDoll.Core;
using RagDoll.GameFlow;

namespace RagDoll.UI
{
    /// <summary>
    /// Pantalla de pausa: Escape (o Start en el mando) la abre y la cierra.
    /// Desde Settings, Escape (o B) vuelve a la pausa en lugar de reanudar.
    /// Va en un objeto que SIEMPRE este activo (el Canvas), nunca en PausePanel.
    /// Publica GameEvents.OnGamePaused para que otros sistemas reaccionen.
    /// </summary>
    public class PauseMenuView : MonoBehaviour
    {
        [Header("Paneles")]
        [SerializeField] private GameObject pausePanel;     // fondo + botones + ajustes
        [SerializeField] private GameObject pauseButtons;   // titulo y los 4 botones
        [SerializeField] private GameObject settingsPanel;  // copia del panel Settings del menu
        [Tooltip("Paneles que se abren desde Settings (Controls, Iluminacion). Escape los cierra y vuelve a Settings.")]
        [SerializeField] private GameObject[] subPanels;

        [Header("Primer boton seleccionado (teclado / mando)")]
        [SerializeField] private Selectable firstSelected;          // Resume
        [SerializeField] private Selectable settingsFirstSelected;  // BackButton de Settings

        [Header("Se apaga mientras esta en pausa")]
        [Tooltip("Evita que un clic en un boton cuente como ataque del jugador.")]
        [SerializeField] private RagDoll.Player.PlayerInput playerInput;

        [Header("Escena")]
        [SerializeField] private string menuScene = "MainMenu";

        public bool IsPaused { get; private set; }

        private bool SettingsOpen => settingsPanel != null && settingsPanel.activeSelf;

        private void Start() => pausePanel.SetActive(false);

        private void Update()
        {
            if (PlayerDeathSequence.IsDying) return;

            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;

            bool toggle = (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                       || (pad != null && pad.startButton.wasPressedThisFrame);
            bool back = pad != null && pad.buttonEast.wasPressedThisFrame;

            GameObject openSub = OpenSubPanel();
            if (openSub != null)
            {
                if (toggle || back)
                {
                    openSub.SetActive(false);
                    OpenSettings();
                }
            }
            else if (SettingsOpen)
            {
                if (toggle || back) CloseSettings();
            }
            else if (toggle || (IsPaused && back))
            {
                SetPaused(!IsPaused);
            }
        }

        // ---------- Botones (OnClick) ----------
        public void Resume() => SetPaused(false);

        public void RestartFromCheckpoint()
        {
            SetPaused(false); // devuelve el tiempo a 1 antes de recargar
            // Sin LevelIntroState.RequestIntro(): la intro no se repite.
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public void OpenSettings()
        {
            pauseButtons.SetActive(false);
            settingsPanel.SetActive(true);
            Select(settingsFirstSelected);
        }

        public void CloseSettings()
        {
            settingsPanel.SetActive(false);
            pauseButtons.SetActive(true);
            Select(firstSelected);
        }

        public void ExitToMainMenu()
        {
            CheckpointState.Clear(); // una partida nueva no debe heredar el checkpoint
            SetPaused(false);
            SceneManager.LoadScene(menuScene);
        }

        // ---------- Interno ----------
        private void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;

            pausePanel.SetActive(paused);
            if (paused)
            {
                pauseButtons.SetActive(true);
                if (settingsPanel != null) settingsPanel.SetActive(false);
            }
            CloseSubPanels();

            Time.timeScale = paused ? 0f : 1f;

            if (playerInput != null) playerInput.enabled = !paused;

            GameEvents.RaiseGamePaused(paused);

            if (paused) Select(firstSelected);
        }

        private GameObject OpenSubPanel()
        {
            if (subPanels == null) return null;
            foreach (GameObject p in subPanels)
                if (p != null && p.activeSelf) return p;
            return null;
        }

        private void CloseSubPanels()
        {
            if (subPanels == null) return;
            foreach (GameObject p in subPanels)
                if (p != null) p.SetActive(false);
        }

        private static void Select(Selectable selectable)
        {
            if (selectable != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(selectable.gameObject);
        }

        private void OnDisable()
        {
            // Si el objeto se destruye en pausa, no dejes el juego congelado.
            if (IsPaused) Time.timeScale = 1f;
        }
    }
}