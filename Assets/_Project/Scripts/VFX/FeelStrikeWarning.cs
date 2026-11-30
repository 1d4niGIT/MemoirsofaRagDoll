using MoreMountains.Feedbacks;
using UnityEngine;
using RagDoll.Core;

namespace RagDoll.VFX
{
    /// <summary>
    /// Adaptador: usa un MMF_Player de Feel como aviso previo de un punto de la serpiente.
    /// SnakeStrike solo conoce IStrikeWarning; no sabe que detras hay Feel.
    ///
    /// Va en el mismo objeto que el MMF_Player (Warning_N). Todo lo que se ve y se oye
    /// (animacion de cuadros, sonido, activar/desactivar el dibujo) se configura como
    /// feedbacks dentro del MMF_Player. La duracion de ese aviso la decide el MMF_Player:
    /// pon "Warning Time" en SnakeStrike igual (o un poco mayor) que lo que dure.
    /// </summary>
    [RequireComponent(typeof(MMF_Player))]
    public class FeelStrikeWarning : MonoBehaviour, IStrikeWarning
    {
        private MMF_Player player;

        private void Awake()
        {
            player = GetComponent<MMF_Player>();
        }

        public void Play(float duration)
        {
            if (player == null) player = GetComponent<MMF_Player>();
            player.PlayFeedbacks();
        }

        private void OnDisable()
        {
            if (player != null) player.StopFeedbacks();
        }
    }
}
