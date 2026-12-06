using UnityEngine;
using RagDoll.Player;

namespace RagDoll.GameFlow
{
    /// <summary>
    /// Al iniciar la escena, si hay un checkpoint guardado, coloca ahi a Mino y a la camara.
    /// Orden -100: corre antes que los demas scripts, que ya veran a Mino en su sitio.
    /// Va en un objeto vacio del nivel.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class CheckpointSpawner : MonoBehaviour
    {
        [SerializeField] private PlayerController player;

        private void Awake()
        {
            if (player == null || !CheckpointState.TryGet(out Vector2 position)) return;

            player.transform.position = position;

            Rigidbody2D body = player.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.position = position;
                body.linearVelocity = Vector2.zero;
            }

            
            Camera cam = Camera.main;
            if (cam != null)
                cam.transform.position = new Vector3(position.x, position.y, cam.transform.position.z);
        }
    }
}