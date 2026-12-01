using UnityEngine;
using UnityEngine.Events;
using RagDoll.Core;

namespace RagDoll.Player
{
    /// <summary>
    /// Hace que Mino pueda ser agarrado y llevado (ICapturable). Es un componente aparte (composicion),
    /// igual que PlayerKnockback: ni la vida ni el controlador saben de serpientes.
    ///
    /// Al ser agarrado: cancela las habilidades en curso (balanceo, planeo...), quita la velocidad,
    /// apaga la fisica y el controlador, y se OCULTA (va "dentro" de la serpiente). Al soltarlo,
    /// todo vuelve a la normalidad.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(PlayerController))]
    public class PlayerCapture : MonoBehaviour, ICapturable
    {
        [Header("Avisos (conectalos en el Inspector)")]
        [SerializeField] private UnityEvent onCaptured;
        [SerializeField] private UnityEvent onReleased;

        private Rigidbody2D body;
        private PlayerController controller;
        private IAbility[] abilities;
        private readonly System.Collections.Generic.List<Renderer> hidden = new System.Collections.Generic.List<Renderer>();

        public bool IsCaptured { get; private set; }
        public Vector2 Position => transform.position;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            controller = GetComponent<PlayerController>();
            abilities = GetComponents<IAbility>();
        }

        public void BeginCapture()
        {
            if (IsCaptured) return;
            IsCaptured = true;

            foreach (IAbility ability in abilities)
                ability.Cancel();

            body.linearVelocity = Vector2.zero;
            body.simulated = false;       // sin fisica ni colisiones: la serpiente lo mueve
            controller.enabled = false;   // sin input mientras lo llevan

            // Oculta todo lo que se dibuja de Mino (y recuerda que estaba visible para restaurarlo igual).
            hidden.Clear();
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
                if (r.enabled) { r.enabled = false; hidden.Add(r); }

            onCaptured?.Invoke();
        }

        public void MoveTo(Vector2 position)
        {
            if (!IsCaptured) return;
            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }

        public void EndCapture()
        {
            if (!IsCaptured) return;
            IsCaptured = false;

            body.simulated = true;
            body.linearVelocity = Vector2.zero;
            controller.enabled = true;

            foreach (Renderer r in hidden)
                if (r != null) r.enabled = true;
            hidden.Clear();

            onReleased?.Invoke();
        }

        // Seguridad: si Mino se desactiva mientras lo llevan, no se queda sin fisica.
        private void OnDisable()
        {
            if (IsCaptured) EndCapture();
        }
    }
}