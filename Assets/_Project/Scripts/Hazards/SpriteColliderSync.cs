using System.Collections.Generic;
using UnityEngine;

namespace RagDoll.Hazards
{
    /// <summary>
    /// Mantiene el PolygonCollider2D igual al dibujo del cuadro actual: cada vez que cambia el sprite,
    /// copia su "Physics Shape" (el contorno que Unity genera al importarlo) al collider.
    /// Asi un dibujo cuadro por cuadro tiene un collider distinto en cada frame, sin crear ni animar
    /// colliders a mano (24 frames = 24 contornos automaticos).
    ///
    /// Va en el MISMO objeto que el SpriteRenderer y el PolygonCollider2D (los puntos se leen en el
    /// espacio local del sprite). Respeta flipX. No sabe quien cambia el sprite: sirve igual con un
    /// flipbook por codigo o con un Animator.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer), typeof(PolygonCollider2D))]
    public class SpriteColliderSync : MonoBehaviour
    {
        private SpriteRenderer rend;
        private PolygonCollider2D poly;
        private Sprite lastSprite;
        private bool lastFlip;
        private bool initialized;
        private readonly List<Vector2> points = new List<Vector2>();

        private void Awake()
        {
            rend = GetComponent<SpriteRenderer>();
            poly = GetComponent<PolygonCollider2D>();
        }

        // LateUpdate: despues de que el flipbook o el Animator cambiaron el sprite en este frame.
        private void LateUpdate()
        {
            Sprite s = rend.sprite;
            if (initialized && s == lastSprite && rend.flipX == lastFlip) return;

            initialized = true;
            lastSprite = s;
            lastFlip = rend.flipX;
            Rebuild(s);
        }

        private void Rebuild(Sprite s)
        {
            if (s == null)
            {
                poly.pathCount = 0;
                return;
            }

            int count = s.GetPhysicsOutlineCount();
            poly.pathCount = count;

            for (int i = 0; i < count; i++)
            {
                points.Clear();
                s.GetPhysicsOutline(i, points);

                if (rend.flipX)
                    for (int p = 0; p < points.Count; p++)
                        points[p] = new Vector2(-points[p].x, points[p].y);

                poly.SetPath(i, points);
            }
        }
    }
}
