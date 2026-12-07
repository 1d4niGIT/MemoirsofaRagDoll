using System;
using UnityEngine;
using RagDoll.Core;

namespace RagDoll.Hazards
{
    /// <summary>
    /// Reemplaza al DeadlyNeedleHazard en el collider de la serpiente. Al tocar a alguien NO lo mata
    /// por su cuenta: AVISA con el evento Touched y quien controla a la serpiente (SnakeStrike)
    /// decide que hacer (llevarselo o matarlo).
    ///
    /// Si nadie escucha el evento, se comporta como la aguja mortal: mata a cualquier IKillable.
    /// Hereda de HazardBase, asi que solo cambia QUE pasa al golpear (O de SOLID).
    /// </summary>
    public class SnakeGrabHazard : HazardBase
    {
        
        [SerializeField] private AudioSource snakeSource;
        [SerializeField] private AudioSource rumbleSource;
        //Recursos de Audio para el sonido de la serpiente, como el de un temblor
        
        [SerializeField] private AudioClip snakeClip;
        [SerializeField] private AudioClip rumbleClip;

        
        [SerializeField] private float audibleDistance = 18f; //la distancia para escuchar el sonido de la serpiente
        [Range(0f, 1f)][SerializeField] private float snakeVolume = 1f;
        [Range(0f, 1f)][SerializeField] private float rumbleVolume = 0.7f;


        /// <summary>Se dispara con el collider que toco la cabeza de la serpiente.</summary>
        public event Action<Collider2D> Touched;
        
        private Transform camTransform;
        private bool isSnakeOut; //Indicar si la serpiente esta afuera o saltando
        private void Awake()
        {
            if (Camera.main != null)
                camTransform = Camera.main.transform;

            SetupSource(snakeSource, snakeClip, snakeVolume);
            SetupSource(rumbleSource, rumbleClip, rumbleVolume);

        }
        private void SetupSource(AudioSource source, AudioClip clip, float volume)
        {
            if (source == null || clip == null) return;
            source.clip = clip;
            source.loop = true; // Se mantienen activos mientras dure el salto/aparición
            source.volume = volume;
            source.spatialBlend = 0f;
            source.playOnAwake = false;
        }

        private void OnEnable()
        {
            // Si la serpiente se activa con SetActive(true) al saltar, arranca ambos sonidos
            StartSnakeAttackAudio();
        }
        private void OnDisable()
        {
            // Si la serpiente se oculta con SetActive(false), detiene ambos sonidos
            StopSnakeAttackAudio();
        }


        private void Update()
        {
            // Si la serpiente está afuera pero el jugador se aleja de la cámara, silencia;
            // si vuelve a acercarse mientras sigue afuera, reanuda.
            if (!isSnakeOut) return;

            if (IsNearCamera())
            {
                if (snakeSource != null && snakeSource.clip != null && !snakeSource.isPlaying)
                    snakeSource.Play();

                if (rumbleSource != null && rumbleSource.clip != null && !rumbleSource.isPlaying)
                    rumbleSource.Play();

            }
            else
            {
                StopAudioSources();
            }
        
        
        }

        public void StartSnakeAttackAudio()
        {
            isSnakeOut = true;
            if (!IsNearCamera()) return;

            if (snakeSource != null && snakeSource.clip != null)
            {
                snakeSource.Stop();
                snakeSource.Play();
            }

            if (rumbleSource != null && rumbleSource.clip != null)
            {
                rumbleSource.Stop();
                rumbleSource.Play();
            }
        }

        public void StopSnakeAttackAudio()
        {
            isSnakeOut = false;
            StopAudioSources();
        }

        private void StopAudioSources()
        {


            if (snakeSource != null && snakeSource.isPlaying)
                snakeSource.Stop();

            if (rumbleSource != null && rumbleSource.isPlaying)
                rumbleSource.Stop();
        }

        private bool IsNearCamera()
        {
            if (camTransform == null && Camera.main != null)
                camTransform = Camera.main.transform;

            if (camTransform == null) return true;
            return Vector2.Distance(transform.position, camTransform.position) <= audibleDistance;
        }
        protected override void OnHit(IDamageable target, Collider2D other)
        {
            if (Touched != null)
            {
                Touched(other);
                return;
            }

            IKillable killable = other.GetComponentInParent<IKillable>();
            if (killable != null) killable.Kill();
            else base.OnHit(target, other);
        }
    }
}
