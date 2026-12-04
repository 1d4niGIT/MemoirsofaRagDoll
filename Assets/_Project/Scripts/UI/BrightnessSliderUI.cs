using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class BrightnessSliderUI : MonoBehaviour
{
    private Slider slider;

    private void Awake()
    {
        slider = GetComponent<Slider>();
    }

    private void OnEnable()
    {
        if (BrightnessManager.Instance == null) return;

        // Mostrar el valor actual sin disparar el evento
        slider.SetValueWithoutNotify(BrightnessManager.Instance.Current);
        slider.onValueChanged.AddListener(BrightnessManager.Instance.Apply);
    }

    private void OnDisable()
    {
        if (BrightnessManager.Instance == null) return;

        slider.onValueChanged.RemoveListener(BrightnessManager.Instance.Apply);
    }
}
