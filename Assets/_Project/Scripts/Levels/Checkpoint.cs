using UnityEngine;
using UnityEngine.Events;
using RagDoll.GameFlow;
using RagDoll.Player;

namespace RagDoll.Levels
{
    /// <summary>
    /// Punto de control. Cuando Mino lo toca, guarda este lugar en CheckpointState como el sitio
    /// donde reaparece si muere. Solo guarda y avisa; quien coloca a Mino al recargar es CheckpointSpawner.
    /// Collider2D en "Is Trigger". "On Activated" sirve para conectar un efecto de Feel o un sonido.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Checkpoint : MonoBehaviour
    {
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
            CheckpointState.Set((respawnPoint != null ? respawnPoint : transform).position);
            onActivated?.Invoke();
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere((respawnPoint != null ? respawnPoint : transform).position, 0.4f);
        }
    }
}
