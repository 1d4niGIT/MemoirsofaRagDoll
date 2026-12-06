using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using RagDoll.Core;
using RagDoll.Player;

namespace RagDoll.Levels
{
    /// <summary>
    /// Va una sola vez en la escena (ej. en ---MANAGERS---).
    /// - Cuando Mino muere, espera un momento y recarga el nivel.
    /// - Al empezar el nivel, si hay un checkpoint guardado, coloca a Mino ahi.
    /// Recargar la escena deja todo limpio (vida, hilo, amenazas) sin tener que "revivir" nada.
    /// </summary>
    public class CheckpointRespawn : MonoBehaviour
    {
        [SerializeField] private float respawnDelay = 2f;   // tiempo para ver la muerte antes de reaparecer

        // Vale true despues del primer arranque de cada partida. Se reinicia solo al dar Play de nuevo,
        // pero se mantiene al recargar la escena tras morir.
        private static bool sessionStarted;

        private void OnEnable() => GameEvents.OnPlayerDied += HandlePlayerDied;
        private void OnDisable() => GameEvents.OnPlayerDied -= HandlePlayerDied;

        private void Start()
        {
            // Primer arranque de la partida: empieza desde el inicio, sin el checkpoint de la vez anterior.
            if (!sessionStarted)
            {
                sessionStarted = true;
                ClearCheckpoint();
                return;
            }

            if (!PlayerPrefs.HasKey(Checkpoint.KeyX)) return;

            PlayerHealth player = FindFirstObjectByType<PlayerHealth>();
            if (player == null) return;

            player.transform.position = new Vector3(
                PlayerPrefs.GetFloat(Checkpoint.KeyX),
                PlayerPrefs.GetFloat(Checkpoint.KeyY),
                player.transform.position.z);
        }

        private void HandlePlayerDied() => StartCoroutine(Reload());

        private IEnumerator Reload()
        {
            Time.timeScale = 1f;   // por si murio durante la camara lenta del apuntado
            yield return new WaitForSecondsRealtime(respawnDelay);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // Clic derecho sobre el componente: vuelve a empezar desde el inicio del nivel.
        [ContextMenu("Borrar checkpoint")]
        private void ClearCheckpoint()
        {
            PlayerPrefs.DeleteKey(Checkpoint.KeyX);
            PlayerPrefs.DeleteKey(Checkpoint.KeyY);
        }
    }
}