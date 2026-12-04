using UnityEngine;

public class CloudDrift : MonoBehaviour
{
    [SerializeField] private float speed = 0.2f;   // negativo = izquierda, positivo = derecha
    [SerializeField] private float loopWidth = 40f; // ancho tras el cual vuelve al inicio

    private Vector3 start;

    private void Awake() => start = transform.localPosition;

    private void Update()
    {
        float x = Mathf.Repeat(transform.localPosition.x - start.x + speed * Time.deltaTime + loopWidth * 0.5f, loopWidth) - loopWidth * 0.5f;
        transform.localPosition = new Vector3(start.x + x, start.y, start.z);
    }
}