using UnityEngine;
using RagDoll.Player;

namespace RagDoll.GameFlow
{
    /// <summary>
    /// Zona (trigger) que guarda un checkpoint cuando Mino la toca.
    /// Necesita un Collider2D con "Is Trigger" marcado.
    /// </summary>
    public class Checkpoint : MonoBehaviour
    {
        [Tooltip("Donde reaparece Mino. Vacio = la posicion de este objeto.")]
        [SerializeField] private Transform spawnPoint;

        private Vector2 SpawnPosition => spawnPoint != null ? spawnPoint.position : transform.position;

        private void Reset()
        {
            Collider2D area = GetComponent<Collider2D>();
            if (area != null) area.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() == null) return;

            CheckpointState.Set(SpawnPosition);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(SpawnPosition, 0.4f);
        }
    }
}