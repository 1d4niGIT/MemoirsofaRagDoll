using UnityEngine;

namespace RagDoll.Core
{
    /// <summary>
    /// Crea un AudioSource para sonidos del mundo (tijeras, serpiente, oveja, agujas). Es 3D con caida lineal:
    /// se oye a todo volumen cerca de la camara y se va apagando hasta desaparecer lejos.
    /// Un solo lugar para ajustar esas distancias en todo el juego.
    /// </summary>
    public static class WorldSfx
    {
        // La camara esta ~10 unidades por detras del juego: con 12 se oye completo en pantalla.
        private const float FullVolumeDistance = 12f;
        private const float SilentDistance = 30f;

        public static AudioSource Create(GameObject owner)
        {
            AudioSource source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = FullVolumeDistance;
            source.maxDistance = SilentDistance;
            source.dopplerLevel = 0f;
            return source;
        }
    }
}
