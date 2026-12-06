using UnityEngine;
using UnityEngine.Events;
using RagDoll.Player;

namespace RagDoll.Levels
{
    /// <summary>
    /// Punto de control. Cuando Mino lo toca, guarda este lugar (en PlayerPrefs) como el sitio
    /// donde reaparece si muere. Solo guarda y avisa; quien reaparece a Mino es CheckpointRespawn.
    /// Collider2D en "Is Trigger". "On Activated" sirve para conectar un efecto de Feel o un sonido.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
        public const string KeyX = "CheckpointX";
        public const string KeyY = "CheckpointY";

        [SerializeField] private Transform respawnPoint;    // donde aparece Mino. Vacio = este objeto
        [SerializeField] private UnityEvent onActivated;    // efecto o sonido al activarse

        private bool activated;

        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (activated || other.GetComponentInParent<PlayerHealth>() == null) return;

            activated = true;
            Vector2 point = (respawnPoint != null ? respawnPoint : transform).position;
            PlayerPrefs.SetFloat(KeyX, point.x);
            PlayerPrefs.SetFloat(KeyY, point.y);
            PlayerPrefs.Save();

            onActivated?.Invoke();
        }
    }
}
