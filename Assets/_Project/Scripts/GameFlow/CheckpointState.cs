using UnityEngine;
using UnityEngine.SceneManagement;

namespace RagDoll.GameFlow
{
    /// <summary>
    /// Ultimo checkpoint alcanzado. Es estatico, asi que sobrevive al recargar la escena.
    /// Guarda el nombre de la escena para no aplicarse a otro nivel.
    /// </summary>
    public static class CheckpointState
    {
        private static bool hasCheckpoint;
        private static string sceneName;
        private static Vector2 position;

        public static void Set(Vector2 newPosition)
        {
            hasCheckpoint = true;
            sceneName = SceneManager.GetActiveScene().name;
            position = newPosition;
        }

        public static void Clear() => hasCheckpoint = false;

        public static bool TryGet(out Vector2 result)
        {
            result = position;
            return hasCheckpoint && sceneName == SceneManager.GetActiveScene().name;
        }

       
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetAll() => hasCheckpoint = false;
    }
}