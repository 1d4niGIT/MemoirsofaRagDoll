using Unity.Cinemachine;
using UnityEngine;

namespace RagDoll.CameraSystem
{
    /// <summary>
    /// Va en la CinemachineCamera base (la que sigue a Mino). Mientras esta "acelerada", la camara
    /// sigue a Mino mas rapido (menos damping) y la transicion entre camaras es mas corta.
    /// Tambien puede apagar el Confiner 2D para que la camara suba por encima de los limites del nivel.
    /// Al restaurar, vuelve a los valores normales del nivel. No sabe quien la pide: se conecta
    /// desde el Inspector (por ejemplo, a los avisos de PlayerCapture).
    /// </summary>
    public class CameraFollowBoost : MonoBehaviour
    {
        [SerializeField] private CinemachineBrain brain;                 // el de la Main Camera
        [SerializeField] private CinemachinePositionComposer composer;   // el de esta camara
        [Tooltip("Opcional: el Confiner 2D de esta camara. Se apaga mientras esta acelerada para que la camara pueda subir por encima de los limites (CameraBounds) y no pierda a Mino.")]
        [SerializeField] private CinemachineConfiner2D confiner;
        [Tooltip("Duracion de la transicion entre camaras mientras esta acelerada.")]
        [SerializeField] private float fastBlendTime = 0.3f;
        [Tooltip("Damping X e Y mientras esta acelerada (menor = sigue mas rapido).")]
        [SerializeField] private Vector2 fastDamping = new Vector2(0.1f, 0.1f);

        private CinemachineBlendDefinition normalBlend;
        private Vector3 normalDamping;
        private CinemachineCamera cam;
        private bool boosted;
        private bool fastDampingOn;
        private float lastY;

        public void Boost()
        {
            if (boosted || brain == null || composer == null) return;
            boosted = true;

            normalBlend = brain.DefaultBlend;
            normalDamping = composer.Damping;

            brain.DefaultBlend = new CinemachineBlendDefinition(normalBlend.Style, fastBlendTime);
            if (cam == null) cam = GetComponent<CinemachineCamera>();
            Transform target = cam != null ? cam.Target.TrackingTarget : null;
            lastY = target != null ? target.position.y : 0f;

            SetFastDamping(true);
            if (confiner != null) confiner.enabled = false;
        }

        // Damping rapido solo mientras Mino SUBE; al bajar, el seguimiento normal (sin tirones hacia abajo).
        private void Update()
        {
            if (!boosted || cam == null) return;

            Transform target = cam.Target.TrackingTarget;
            if (target == null) return;

            float y = target.position.y;
            float previous = lastY;
            lastY = y;

            if (y < previous - 0.001f && fastDampingOn) SetFastDamping(false);
            else if (y > previous + 0.001f && !fastDampingOn) SetFastDamping(true);
        }

        private void SetFastDamping(bool fast)
        {
            fastDampingOn = fast;
            composer.Damping = fast ? new Vector3(fastDamping.x, fastDamping.y, normalDamping.z) : normalDamping;
        }

        public void Restore()
        {
            if (!boosted) return;
            boosted = false;

            brain.DefaultBlend = normalBlend;
            composer.Damping = normalDamping;
            if (confiner != null) confiner.enabled = true;
        }

        private void OnDisable() => Restore();
    }
}