using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RagDoll.UI
{
    /// <summary>
    /// Galeria con flechas: muestra una imagen a la vez y avanza o retrocede en bucle.
    /// Va en GalleryPanel. Al abrirlo (OnEnable) vuelve a la primera imagen.
    /// Tambien se maneja con A / D, flechas izquierda / derecha y LB / RB o cruceta del mando.
    /// </summary>
    public class GalleryView : MonoBehaviour
    {
        [SerializeField] private Image display;
        [SerializeField] private TMP_Text counterLabel;
        [SerializeField] private Sprite[] images;

        private int index;

        private void OnEnable()
        {
            index = 0;
            Refresh();
        }

        private void Update()
        {
            if (images == null || images.Length < 2) return;

            Keyboard kb = Keyboard.current;
            Gamepad pad = Gamepad.current;

            bool next = (kb != null && (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame))
                     || (pad != null && (pad.dpad.right.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame));

            bool previous = (kb != null && (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame))
                         || (pad != null && (pad.dpad.left.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame));

            if (next) Next();
            else if (previous) Previous();
        }

      
        public void Next() => Move(1);
        public void Previous() => Move(-1);

        private void Move(int step)
        {
            if (images == null || images.Length == 0) return;

         
            index = (index + step + images.Length) % images.Length;
            Refresh();
        }

        private void Refresh()
        {
            if (images == null || images.Length == 0)
            {
                display.enabled = false;
                counterLabel.text = "GALLERY";
                return;
            }

            display.enabled = true;
            display.sprite = images[index];
            counterLabel.text = "GALLERY   " + (index + 1) + " / " + images.Length;
        }
    }
}
