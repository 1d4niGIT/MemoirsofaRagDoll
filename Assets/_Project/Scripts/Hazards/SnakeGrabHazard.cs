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
        /// <summary>Se dispara con el collider que toco la cabeza de la serpiente.</summary>
        public event Action<Collider2D> Touched;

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
