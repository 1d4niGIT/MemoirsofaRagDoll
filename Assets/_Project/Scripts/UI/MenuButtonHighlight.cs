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
    /// Va en cada boton. Si la lista Labels esta vacia, usa TODOS los TMP_Text hijos,
    /// asi funciona con botones que tienen varios textos (por ejemplo, columnas de letras).
    /// </summary>
    [RequireComponent(typeof(Selectable))]
    public class MenuButtonHighlight : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        [Tooltip("Vacio = usa todos los TMP_Text hijos del boton")]
        [SerializeField] private TMP_Text[] labels;
        [SerializeField] private Color normalColor = new Color(0.65f, 0.65f, 0.65f, 1f);
        [SerializeField] private Color selectedColor = new Color(1f, 0.95f, 0.7f, 1f);
        [SerializeField] private float selectedScale = 1.15f;
        [SerializeField] private float speed = 12f;

        private bool selected;
        private Vector3[] baseScales;

        private void Awake()
        {
            if (labels == null || labels.Length == 0)
                labels = GetComponentsInChildren<TMP_Text>(true);

            baseScales = new Vector3[labels.Length];
            for (int i = 0; i < labels.Length; i++)
                baseScales[i] = labels[i].transform.localScale;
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
            Color targetColor = selected ? selectedColor : normalColor;
            float scale = selected ? selectedScale : 1f;

            for (int i = 0; i < labels.Length; i++)
            {
                if (labels[i] == null) continue;

                labels[i].transform.localScale =
                    Vector3.Lerp(labels[i].transform.localScale, baseScales[i] * scale, t);
                labels[i].color = Color.Lerp(labels[i].color, targetColor, t);
            }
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