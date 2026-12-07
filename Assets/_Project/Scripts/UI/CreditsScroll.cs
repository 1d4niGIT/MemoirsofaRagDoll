using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace RagDoll.UI
{
    /// <summary>
    /// Creditos que suben de abajo hacia arriba. Al terminar queda un momento en negro
    /// y vuelven a empezar. Va en CreditsPanel; "content" es el objeto que contiene todos los textos.
    /// </summary>
    public class CreditsScroll : MonoBehaviour
    {
        [SerializeField] private RectTransform content;
        [SerializeField] private float speed = 120f;     // que tan rapido suben
        [SerializeField] private float blackTime = 2f;   // segundos en negro antes de repetir

        private void OnEnable() => StartCoroutine(Loop());

        private IEnumerator Loop()
        {
            RectTransform view = (RectTransform)transform;
            LayoutRebuilder.ForceRebuildLayoutImmediate(content);

            float startY = -view.rect.height;   // justo debajo de la pantalla
            float endY = content.rect.height;   // ya salio por arriba

            while (true)
            {
                content.anchoredPosition = new Vector2(content.anchoredPosition.x, startY);

                while (content.anchoredPosition.y < endY)
                {
                    content.anchoredPosition += Vector2.up * (speed * Time.unscaledDeltaTime);
                    yield return null;
                }

                yield return new WaitForSecondsRealtime(blackTime);
            }
        }
    }
}
