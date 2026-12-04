using UnityEngine;
using RagDoll.Player;

namespace RagDoll.Pickups
{
    /// <summary>
    /// Ovillo de lana o madeja de pabilo: devuelve hilo al tocarlo.
    /// Es UN solo script; la diferencia entre un ovillo y una madeja es solo el valor de "Amount"
    /// (ejemplo: ovillo = 30, madeja = 60) y el arte.
    /// Si Mino tiene el hilo lleno, el objeto no se gasta y queda para despues.
    /// Una vez recogido, vuelve a aparecer despues de "Respawn Time" segundos (0 = no vuelve).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ThreadPickup : MonoBehaviour
    {
        [SerializeField] private float amount = 30f;
        [SerializeField] private float respawnTime = 20f;   // segundos para reaparecer; 0 = desaparece para siempre

        private Collider2D hitbox;
        private Renderer[] renderers;

        // Deja el collider como trigger al agregar el componente en el editor.
        private void Reset()
        {
            GetComponent<Collider2D>().isTrigger = true;
        }

        private void Awake()
        {
            hitbox = GetComponent<Collider2D>();
            renderers = GetComponentsInChildren<Renderer>();
        }

        private void OnTriggerEnter2D(Collider2D other) => TryCollect(other);

        // Si Mino estaba lleno al tocarlo, lo recoge cuando gaste hilo sin tener que salir y volver a entrar.
        private void OnTriggerStay2D(Collider2D other) => TryCollect(other);

        private void TryCollect(Collider2D other)
        {
            ThreadSupply supply = other.GetComponentInParent<ThreadSupply>();
            if (supply == null) return;

            if (!supply.Add(amount)) return;

            if (respawnTime <= 0f)
            {
                gameObject.SetActive(false);
                return;
            }

            SetCollected(true);
            Invoke(nameof(Respawn), respawnTime);
        }

        private void Respawn() => SetCollected(false);

        // Esconde el dibujo y apaga el collider, sin desactivar el objeto (asi puede volver solo).
        private void SetCollected(bool collected)
        {
            hitbox.enabled = !collected;
            foreach (Renderer r in renderers)
                r.enabled = !collected;
        }
    }
}