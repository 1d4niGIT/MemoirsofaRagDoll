using Unity.Cinemachine;
using UnityEngine;
using RagDoll.Core;

namespace RagDoll.CameraSystem
{
    /// <summary>
    /// Zona que aleja (o acerca) la camara mientras el jugador esta dentro.
    /// Activa una CinemachineCamera propia de la zona; al salir la apaga y el Brain
    /// vuelve a la camara base con una transicion suave (la configura el Brain, no este script).
    ///
    /// Reconoce al jugador por IKillable (no conoce a Mino) y cuenta sus colliders,
    /// porque Mino tiene varios y cada uno dispara su propio Enter/Exit.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class CameraZoomZone : MonoBehaviour
    {
        [SerializeField] private CinemachineCamera zoneCamera;

        private int insideCount;

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;

            if (zoneCamera == null)
            {
                Debug.LogWarning(name + ": falta asignar la Zone Camera.", this);
                return;
            }

            zoneCamera.gameObject.SetActive(false);   // la camara base manda hasta entrar
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (zoneCamera == null || other.GetComponentInParent<IKillable>() == null) return;

            insideCount++;
            if (insideCount == 1) zoneCamera.gameObject.SetActive(true);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (zoneCamera == null || other.GetComponentInParent<IKillable>() == null) return;

            insideCount = Mathf.Max(0, insideCount - 1);
            if (insideCount == 0) zoneCamera.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            insideCount = 0;
            if (zoneCamera != null) zoneCamera.gameObject.SetActive(false);
        }
    }
}
