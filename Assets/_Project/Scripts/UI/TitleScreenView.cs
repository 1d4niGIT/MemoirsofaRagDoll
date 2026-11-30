using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace RagDoll.UI
{
    /// <summary>
    /// Pantalla de inicio: muestra el titulo y un texto parpadeante "Presiona ESPACIO".
    /// Al presionar espacio carga la escena del menu principal.
    ///
    /// Configuracion:
    ///  1. Escena "PantallaInicio" con un Canvas: titulo / logo y un TMP_Text con el aviso.
    ///  2. Pon este componente en un objeto vacio y arrastra el texto a "Prompt Text" (opcional).
    ///  3. Escribe el nombre exacto de la escena a cargar en "Menu Scene" y agregala en
    ///     File > Build Profiles. La pantalla de inicio debe ser la escena 0.
    ///
    /// El proyecto usa solo el Input System nuevo, por eso se lee Keyboard.current
    /// (Input.GetKeyDown daria error).
    /// </summary>
    public class TitleScreenView : MonoBehaviour
    {
        [Header("Escena")]
        [SerializeField] private string menuScene = "";

        [Header("Aviso parpadeante (opcional)")]
        [SerializeField] private TMP_Text promptText;
        [SerializeField] private float blinkSpeed = 2f;
        [SerializeField, Range(0f, 1f)] private float minAlpha = 0.25f;

        private bool loading;

        private void Start()
        {
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (loading) return;

            AnimatePrompt();

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
                GoToMenu();
        }

        private void AnimatePrompt()
        {
            if (promptText == null) return;

            float wave = (Mathf.Sin(Time.unscaledTime * blinkSpeed * Mathf.PI) + 1f) * 0.5f;
            Color c = promptText.color;
            c.a = Mathf.Lerp(minAlpha, 1f, wave);
            promptText.color = c;
        }

        private void GoToMenu()
        {
            loading = true; 
            SceneManager.LoadScene(menuScene);
        }
    }
}