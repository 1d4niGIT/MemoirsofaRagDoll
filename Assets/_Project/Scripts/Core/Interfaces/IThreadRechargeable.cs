namespace RagDoll.Core
{
    /// <summary>
    /// Todo lo que tiene hilo y se lo pueden recargar (Mino). La oveja solo conoce esta interfaz,
    /// no a ThreadSupply (D de SOLID).
    /// </summary>
    public interface IThreadRechargeable
    {
        float Current { get; }
        float Max { get; }

        /// <summary>Suma hilo. Devuelve false si ya estaba lleno.</summary>
        bool Add(float amount);

        /// <summary>True mientras un escondite esta recargando el hilo (el relleno espera).</summary>
        bool PriorityRecharge { get; set; }
    }
}