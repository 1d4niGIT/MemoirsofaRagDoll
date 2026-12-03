namespace RagDoll.Core
{
    /// <summary>Quien tiene un hilo que se puede cortar (Mino, con SwingAbility).</summary>
    public interface IThreadCuttable
    {
        void CutThread();
    }
}
