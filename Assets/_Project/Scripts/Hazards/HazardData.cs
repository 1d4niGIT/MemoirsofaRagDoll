using UnityEngine;

namespace RagDoll.Hazards
{
    /// <summary>
    /// Datos de una amenaza (dano y empujon) guardados como asset.
    /// Todas las pencas iguales comparten el mismo asset: cambias un valor una vez y se actualizan todas.
    /// Crear uno nuevo: clic derecho en Project > Create > RagDoll > Hazard Data.
    /// </summary>
    [CreateAssetMenu(fileName = "HazardData", menuName = "RagDoll/Hazard Data")]
    public class HazardData : ScriptableObject
    {
        [Header("Dano")]
        public int damage = 10;
        public float hitInterval = 1f;

        [Header("Hilo que se suelta (VFX)")]
        public int snagLines = 2;   // lineas de hilo que salen de Mino al golpearlo

        [Header("Empujon")]
        public float knockbackSpeed = 7f;
        public float knockbackDuration = 0.2f;
        [Range(0f, 1f)] public float upwardBias = 0.4f;
    }
}
