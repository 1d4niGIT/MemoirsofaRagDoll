using UnityEngine;

public class PanelToggle : MonoBehaviour
{
    [SerializeField] private GameObject panel;

    private void Start()
    {
        panel.SetActive(false); // empieza cerrado
    }

    public void Toggle()
    {
        panel.SetActive(!panel.activeSelf);
    }

    public void Open() => panel.SetActive(true);
    public void Close() => panel.SetActive(false);
}