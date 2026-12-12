using System.Collections;
using System.Collections.Generic;
using MoreMountains.Feedbacks;
using UnityEngine;
using RagDoll.Core;

namespace RagDoll.VFX
{
    /// <summary>
    /// Aviso previo de la serpiente: trozos de relleno que caen girando desde arriba de la camara
    /// hasta ESTE objeto (colocalo sobre las pencas, donde va a salir la serpiente) y desaparecen.
    /// El ultimo trozo llega justo cuando termina el "Warning Time" de SnakeStrike.
    ///
    /// Reemplaza a FeelStrikeWarning en cada Warning_N: arrastra a "Extra Feedback" el MMF_Player
    /// que ya tenias (las pencas que se mueven, sonido, etc.) y se reproduce junto con la lluvia.
    /// SnakeStrike solo conoce IStrikeWarning.
    /// </summary>
    public class StuffingDropWarning : MonoBehaviour, IStrikeWarning
    {
        [Header("Relleno")]
        [Tooltip("Prefab con solo un SpriteRenderer. Su escala (0.12) es el tamano estandar.")]
        [SerializeField] private GameObject stuffingPrefab;
        [Tooltip("Cada aviso suelta una cantidad al azar entre 1 y este numero.")]
        [SerializeField, Min(1)] private int maxPieces = 4;
        [Tooltip("Segundos que tarda cada trozo en caer. Si el aviso dura menos, se usa lo que dure.")]
        [SerializeField] private float fallTime = 0.6f;
        [Tooltip("Cada trozo se escala al azar entre estos dos multiplicadores.")]
        [SerializeField] private Vector2 scaleMultiplier = new Vector2(0.7f, 1.3f);
        [Tooltip("Grados por segundo al girar (el sentido, horario o antihorario, es al azar).")]
        [SerializeField] private Vector2 spinSpeed = new Vector2(180f, 540f);
        [Tooltip("Separacion horizontal al azar (a cada lado) para que no caigan todos en la misma linea.")]
        [SerializeField] private float spreadX = 0.8f;
        [Tooltip("Cuanto por encima del borde superior de la camara aparece cada trozo.")]
        [SerializeField] private float cameraMargin = 1f;

        [Header("Feel (opcional)")]
        [SerializeField] private MMF_Player extraFeedback;

        private readonly List<GameObject> active = new List<GameObject>();

        public void Play(float duration)
        {
            if (extraFeedback != null) extraFeedback.PlayFeedbacks();
            if (stuffingPrefab == null) return;

            float fall = Mathf.Min(fallTime, duration);
            int count = Random.Range(1, maxPieces + 1);

            for (int i = 0; i < count; i++)
            {
                // Reparte las salidas: el primero parte al inicio y el ultimo llega al final del aviso.
                float t = count > 1 ? i / (count - 1f) : 1f;
                StartCoroutine(Drop((duration - fall) * t, fall));
            }
        }

        private IEnumerator Drop(float delay, float fall)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            float dx = Random.Range(-spreadX, spreadX);
            Vector3 end = transform.position + Vector3.right * dx;
            Vector3 start = new Vector3(end.x, TopOfCamera(end.y), end.z);

            GameObject piece = Instantiate(stuffingPrefab, start, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)));
            piece.transform.localScale *= Random.Range(scaleMultiplier.x, scaleMultiplier.y);
            active.Add(piece);

            float spin = (Random.value < 0.5f ? -1f : 1f) * Random.Range(spinSpeed.x, spinSpeed.y);

            for (float t = 0f; t < fall; t += Time.deltaTime)
            {
                float k = t / fall;
                piece.transform.position = Vector3.Lerp(start, end, k * k);   // acelera como si cayera
                piece.transform.Rotate(0f, 0f, spin * Time.deltaTime);
                yield return null;
            }

            active.Remove(piece);
            Destroy(piece);
        }

        private float TopOfCamera(float fallbackY)
        {
            Camera cam = Camera.main;
            return cam != null ? cam.transform.position.y + cam.orthographicSize + cameraMargin : fallbackY + 12f;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            foreach (GameObject piece in active)
                if (piece != null) Destroy(piece);
            active.Clear();

            if (extraFeedback != null) extraFeedback.StopFeedbacks();
        }
    }
}