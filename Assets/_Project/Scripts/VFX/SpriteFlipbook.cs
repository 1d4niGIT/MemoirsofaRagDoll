using UnityEngine;

namespace RagDoll.VFX
{
    /// <summary>
    /// Reproduce una lista de sprites cuadro por cuadro en el SpriteRenderer, a "framesPerSecond".
    /// Es un flipbook simple hecho por codigo (sin Animator): no hay estados, transiciones ni
    /// "Exit Time" de los que preocuparse. Al terminar, deja el SpriteRenderer sin sprite (invisible).
    ///
    /// Avisa con eventos: FrameChanged(indice) en cada cuadro nuevo y Finished al terminar, para que
    /// otros componentes (por ejemplo la serpiente) reaccionen sin que esta clase los conozca.
    /// Usa Time.deltaTime: si hay camara lenta, la animacion tambien se ralentiza.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFlipbook : MonoBehaviour
    {
        [SerializeField] private float framesPerSecond = 12f;

        private SpriteRenderer rend;
        private Sprite[] frames;
        private float time;
        private int index = -1;
        private bool playing;
        private bool reversed;

        public bool IsPlaying => playing;
        public int FrameIndex => index;

        /// <summary>Segundos que faltan para que termine la animacion en curso (0 si no esta reproduciendo).</summary>
        public float RemainingTime => playing && frames != null && framesPerSecond > 0f
            ? Mathf.Max(0f, frames.Length / framesPerSecond - time)
            : 0f;

        public event System.Action<int> FrameChanged;
        public event System.Action Finished;

        private void Awake()
        {
            rend = GetComponent<SpriteRenderer>();
            rend.sprite = null;   // empieza invisible
        }

        /// <param name="clip">Los cuadros en orden.</param>
        /// <param name="flipX">Espejo horizontal (para reutilizar el mismo dibujo hacia el otro lado).</param>
        public void Play(Sprite[] clip, bool flipX = false)
        {
            if (clip == null || clip.Length == 0) return;

            frames = clip;
            rend.flipX = flipX;
            reversed = false;
            time = 0f;
            playing = true;
            ShowFrame(0);
        }

        /// <summary>Reproduce los mismos cuadros del ultimo al primero (el camino de vuelta). FrameChanged avisa el indice del DIBUJO, no del orden de reproduccion.</summary>
        public void PlayReversed(Sprite[] clip, bool flipX = false)
        {
            if (clip == null || clip.Length == 0) return;

            frames = clip;
            rend.flipX = flipX;
            reversed = true;
            time = 0f;
            playing = true;
            ShowFrame(0);
        }

        /// <summary>Igual que Play, pero reparte los cuadros para que toda la animacion dure "duration" segundos.</summary>
        public void Play(Sprite[] clip, bool flipX, float duration)
        {
            if (clip != null && clip.Length > 0 && duration > 0f)
                framesPerSecond = clip.Length / duration;
            Play(clip, flipX);
        }

        public void Stop()
        {
            playing = false;
            index = -1;
            rend.sprite = null;
        }

        private void Update()
        {
            if (!playing) return;

            time += Time.deltaTime;
            int i = Mathf.FloorToInt(time * framesPerSecond);

            if (i >= frames.Length)
            {
                Stop();
                Finished?.Invoke();
                return;
            }

            if (i != index) ShowFrame(i);
        }

        private void ShowFrame(int i)
        {
            index = i;
            int drawn = reversed ? frames.Length - 1 - i : i;   // cuadro del dibujo que se muestra
            rend.sprite = frames[drawn];
            FrameChanged?.Invoke(drawn);
        }
    }
}