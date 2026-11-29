using UnityEngine;

namespace RagDoll.Player
{
    /// <summary>
    /// Cambia la friccion del collider de Mino segun este en el suelo o en el aire.
    /// - En el AIRE: material sin friccion, asi no se "pega" a los laterales de las plataformas.
    /// - En el SUELO: material con friccion normal, asi no resbala en las pendientes y se queda quieto.
    ///
    /// Es un componente aparte (composicion): no toca el controlador ni las habilidades, solo lee
    /// GroundSensor. Va en el mismo objeto que el jugador.
    ///
    /// Materiales (Project -> clic derecho -> Create -> 2D -> Physics Material 2D):
    ///  - Mino_Air:    Friction 0,   Bounciness 0
    ///  - Mino_Ground: Friction 0.4 (sube a 1 si resbala en pendientes), Bounciness 0
    /// Asigna cada uno aqui. En el Collider2D del jugador deja el campo Material en None:
    /// este script lo controla.
    /// </summary>
    [RequireComponent(typeof(GroundSensor), typeof(Collider2D))]
    public class PlayerFriction : MonoBehaviour
    {
        [SerializeField] private PhysicsMaterial2D airMaterial;      // sin friccion
        [SerializeField] private PhysicsMaterial2D groundMaterial;   // con friccion (vacio = material por defecto del proyecto)

        private GroundSensor ground;
        private Collider2D bodyCollider;
        private bool? wasGrounded;

        private void Awake()
        {
            ground = GetComponent<GroundSensor>();
            bodyCollider = GetComponent<Collider2D>();
        }

        private void FixedUpdate()
        {
            bool grounded = ground.IsGrounded;

            // Solo se cambia el material cuando cambia el estado, no en cada paso de fisica.
            if (wasGrounded.HasValue && wasGrounded.Value == grounded) return;

            wasGrounded = grounded;
            bodyCollider.sharedMaterial = grounded ? groundMaterial : airMaterial;
        }
    }
}
