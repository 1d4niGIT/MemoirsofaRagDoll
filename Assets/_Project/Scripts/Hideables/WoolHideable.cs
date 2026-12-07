using UnityEngine;
using RagDoll.Core;

namespace RagDoll.Hideables
{
    /// <summary>
    /// Escondite con stock de lana (la oveja y la pila de algodon). Mientras Mino esta dentro, el escondite
    /// lo cura (Mino no se regenera por su cuenta) y gasta su lana:
    ///  - Si le falta hilo: le da hilo. El relleno espera.
    ///  - Con el hilo lleno y poco relleno: le da relleno.
    ///  - Con hilo y relleno llenos: solo invulnerable, no gasta lana.
    /// Si la lana llega a 0 queda "agotado": no se puede entrar y Mino sale solo.
    /// Las clases hijas deciden que pasa al agotarse (la oveja cambia de visual, la pila desaparece).
    /// </summary>
    public abstract class WoolHideable : HideableBase
    {
        [Header("Lana")]
        [SerializeField] private float maxWool = 25f;
        [SerializeField] private float woolDrainPerSecond = 2.5f;     // lana que gasta por segundo al recargar el hilo de Mino
        [SerializeField] private float threadPerWool = 1f;            // hilo que recibe Mino por cada punto de lana
        [SerializeField] private float stuffingPerSecond = 8f;        // relleno que le da a Mino por segundo
        [SerializeField] private float woolPerStuffing = 1f;          // lana que gasta por cada punto de relleno

        private IThreadRechargeable occupantThread;
        private IHealable occupantHealth;
        private float healBuffer;   // el relleno es entero: se acumulan decimales hasta llegar a 1

        protected float MaxWool => maxWool;
        protected float Wool { get; private set; }

        /// <summary>Lana restante entre 0 y 1.</summary>
        protected float Wool01 => maxWool > 0f ? Wool / maxWool : 0f;

        protected bool IsDepleted { get; private set; }

        public override bool IsOpen => !IsDepleted;

        public override bool CanHide(GameObject hider) => IsOpen && base.CanHide(hider);

        protected virtual void Awake()
        {
            Wool = maxWool;
        }

        protected override void OnEntered(GameObject hider)
        {
            occupantThread = hider.GetComponent<IThreadRechargeable>();
            occupantHealth = hider.GetComponent<IHealable>();
            healBuffer = 0f;
            if (occupantHealth != null) occupantHealth.IsHealedExternally = true;
        }

        protected override void OnExited(GameObject hider)
        {
            if (occupantHealth != null) occupantHealth.IsHealedExternally = false;
            occupantThread = null;
            occupantHealth = null;
        }

        /// <summary>Se llama cada frame desde Update. Devuelve true si este frame se estuvo gastando lana.</summary>
        protected bool ConsumeForOccupant()
        {
            if (occupantThread == null) return false;

            bool canGive = !IsDepleted && Wool > 0f;
            bool needsThread = canGive && occupantThread.Current < occupantThread.Max;
            bool needsStuffing = canGive && !needsThread && occupantHealth != null
                                 && occupantHealth.CurrentHealth < occupantHealth.MaxHealth;

            if (needsStuffing)
            {
                float given = Mathf.Min(stuffingPerSecond * Time.deltaTime, Wool / woolPerStuffing);
                Wool -= given * woolPerStuffing;

                healBuffer += given;
                int whole = Mathf.FloorToInt(healBuffer);
                if (whole > 0)
                {
                    healBuffer -= whole;
                    occupantHealth.Heal(whole);
                }
            }
            else if (needsThread)
            {
                float woolUsed = Mathf.Min(woolDrainPerSecond * Time.deltaTime, Wool);
                float threadGiven = woolUsed * threadPerWool;

                float space = occupantThread.Max - occupantThread.Current;
                if (threadGiven > space)
                {
                    threadGiven = space;
                    woolUsed = space / threadPerWool;
                }

                occupantThread.Add(threadGiven);
                Wool -= woolUsed;
            }
            else
            {
                return false;
            }

            if (Wool <= 0.0001f)
            {
                Wool = 0f;
                SetDepleted(true);
            }

            return true;
        }

        /// <summary>Suma lana (para que la oveja la regenere). Si estaba agotada y se llena, se reabre.</summary>
        protected void AddWool(float amount)
        {
            if (Wool >= maxWool) return;

            Wool = Mathf.Min(maxWool, Wool + amount);
            if (IsDepleted && Wool >= maxWool) SetDepleted(false);
        }

        private void SetDepleted(bool depleted)
        {
            if (IsDepleted == depleted) return;
            IsDepleted = depleted;
            OnDepletedChanged(depleted);
        }

        /// <summary>Gancho para las clases hijas: se agoto la lana (true) o se recupero (false).</summary>
        protected virtual void OnDepletedChanged(bool depleted) { }
    }
}