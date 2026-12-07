namespace RagDoll.Core
{
    /// <summary>
    /// Lo que un escondite con lana necesita de quien se esconde para curarlo: ver su vida,
    /// curarlo y avisar que la cura la hace el escondite. La oveja y la pila solo conocen esta
    /// interfaz, no a PlayerHealth (D de SOLID).
    /// </summary>
    public interface IHealable
    {
        int CurrentHealth { get; }
        int MaxHealth { get; }

        /// <summary>Cura. Se ignora si ya murio.</summary>
        void Heal(int amount);

        /// <summary>True mientras un escondite lo cura: su regeneracion propia se pausa.</summary>
        bool IsHealedExternally { get; set; }
    }
}
