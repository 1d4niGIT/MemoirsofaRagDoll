using UnityEngine;

namespace RagDoll.Core
{
    /// <summary>
    /// Todo lo que puede ser AGARRADO y llevado de un lado a otro por algo externo (por ejemplo,
    /// la cabeza de la serpiente se lleva a Mino). Quien agarra solo conoce esta interfaz,
    /// no al jugador (D de SOLID).
    ///
    /// Orden de uso: BeginCapture() -> MoveTo() cada frame -> EndCapture().
    /// </summary>
    public interface ICapturable
    {
        /// <summary>Posicion actual en el mundo.</summary>
        Vector2 Position { get; }

        /// <summary>Pierde el control y la fisica: queda a merced de quien lo agarro.</summary>
        void BeginCapture();

        /// <summary>Quien lo agarro lo coloca en esta posicion del mundo.</summary>
        void MoveTo(Vector2 position);

        /// <summary>Lo suelta: recupera la fisica y el control.</summary>
        void EndCapture();
    }
}
