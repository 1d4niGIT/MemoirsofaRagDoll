using UnityEngine;

public class ControlsTabs : MonoBehaviour
{
    [SerializeField] private GameObject controllerImage;
    [SerializeField] private GameObject keyboardImage;

    private void OnEnable()
    {
        ShowKeyboard();
    }

    public void ShowController()
    {
        controllerImage.SetActive(true);
        keyboardImage.SetActive(false);
    }

    public void ShowKeyboard()
    {
        controllerImage.SetActive(false);
        keyboardImage.SetActive(true);
    }
}
