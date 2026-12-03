namespace RagDoll.Core
{
    /// <summary>Algo que corta el hilo mientras IsCutting sea true (ej. tijeras cerradas).</summary>
    public interface IThreadCutter
    {
        bool IsCutting { get; }
    }
}
