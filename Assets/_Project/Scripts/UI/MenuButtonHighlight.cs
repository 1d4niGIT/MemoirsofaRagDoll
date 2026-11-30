using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RagDoll.UI
{
    /// <summary>
    /// Efecto de un boton del menu: al estar seleccionado, el texto se ilumina y crece un poco.
    /// Pasar el mouse por encima selecciona el boton, asi solo hay UNO resaltado a la vez
    /// (el del mouse o el del teclado / mando).
    ///
    /// Va en cada boton. Necesita un TMP_Text hijo (se busca solo).
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class MenuButtonHighlight : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private Color normalColor = new Color(0.65f, 0.65f, 0.65f, 1f);
        [SerializeField] private Color selectedColor = new Color(1f, 0.95f, 0.7f, 1f);
        [SerializeField] private float selectedScale = 1.15f;
        [SerializeField] private float speed = 12f;

        private bool selected;
        private Vector3 baseScale;

        private void Awake()
        {
            if (label == null) label = GetComponentInChildren<TMP_Text>();
            baseScale = label.transform.localScale;
        }

        private void OnEnable()
        {
            selected = EventSystem.current != null
                       && EventSystem.current.currentSelectedGameObject == gameObject;
            Apply(1f); // aplica el estado directo, sin animacion
        }

        private void Update() => Apply(speed * Time.unscaledDeltaTime);

        private void Apply(float t)
        {
            // unscaledDeltaTime: anima tambien si el juego esta en pausa.
            Vector3 targetScale = baseScale * (selected ? selectedScale : 1f);
            Color targetColor = selected ? selectedColor : normalColor;

            label.transform.localScale = Vector3.Lerp(label.transform.localScale, targetScale, t);
            label.color = Color.Lerp(label.color, targetColor, t);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            // El mouse "selecciona" el boton: asi el teclado y el mouse comparten el mismo resaltado.
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(gameObject);
        }

        public void OnSelect(BaseEventData eventData) => selected = true;
        public void OnDeselect(BaseEventData eventData) => selected = false;
    }
}