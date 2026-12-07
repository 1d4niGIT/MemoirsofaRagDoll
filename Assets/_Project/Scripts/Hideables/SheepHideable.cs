using UnityEngine;

namespace RagDoll.Hideables
{
    /// <summary>
    /// Oveja de lana: se pasea de un lado a otro y lleva consigo a quien se esconde en ella,
    /// porque HideAbility pone al jugador como hijo del HidePoint.
    /// Es polimorfismo aplicado a gameplay: toda la logica de esconderse viene de HideableBase,
    /// esta clase solo agrega el movimiento.
    ///
    /// Consejo: deja la escala de la oveja y de su HidePoint en (1, 1, 1) para que el jugador
    /// no se deforme al ser hijo.
    /// </summary>
    public class SheepHideable : HideableBase
    {
        [SerializeField] private float patrolDistance = 3f; // distancia maxima desde el punto inicial
        [SerializeField] private float speed = 1f;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] AudioClip bleatClip;
        [SerializeField] private float minBleatInterval = 3f;
        [SerializeField] private float maxBleatInterval = 8f;
        [SerializeField] private float audibleDistance = 15f;

        private float startX;
        private int direction = 1;
        private float nextBleatTime;
        private Transform camTransform;
        private void Start()
        {
            startX = transform.position.x;
            if (Camera.main != null)
                camTransform = Camera.main.transform;

            ScheduleNextBleat();
        }

        private void Update()
        {
            Vector3 position = transform.position;
            position.x += direction * speed * Time.deltaTime;

            float offset = position.x - startX;
            if (Mathf.Abs(offset) >= patrolDistance)
            {
                position.x = startX + Mathf.Sign(offset) * patrolDistance;
                direction = -direction;
            }

            transform.position = position;


            if (IsNearCamera() && Time.time >= nextBleatTime)
            {
                PlayBleat();
                ScheduleNextBleat();
            } 
    
        }
        private bool IsNearCamera()
        {
            if (camTransform == null) return true;
            return Vector2.Distance(transform.position, camTransform.position) <= audibleDistance;
        }
        
        
        
        public void PlayBleat()
        {
            if (audioSource == null || bleatClip == null) return;

            
            audioSource.pitch = Random.Range(0.92f, 1.08f);
            audioSource.PlayOneShot(bleatClip);
        }

        private void ScheduleNextBleat()
        {
            nextBleatTime = Time.time + Random.Range(minBleatInterval, maxBleatInterval);
        }

        






    }
}
