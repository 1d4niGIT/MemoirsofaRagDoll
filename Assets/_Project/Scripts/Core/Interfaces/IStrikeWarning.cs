namespace RagDoll.Core
{
    /// <summary>Aviso visual (VFX de anticipacion) que se reproduce justo antes de un ataque.</summary>
    public interface IStrikeWarning
    {
        /// <param name="duration">Segundos que debe durar el aviso completo.</param>
        void Play(float duration);
    }
}
