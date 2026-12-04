using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class VolumeController : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private Slider volumeSlider;

    private const string ParamName = "MasterVolume";
    private const string SaveKey = "MasterVolume";

    private void Start()
    {
        float saved = PlayerPrefs.GetFloat(SaveKey, 1f);
        volumeSlider.value = saved;
        SetVolume(saved);

        volumeSlider.onValueChanged.AddListener(SetVolume);
    }

    public void SetVolume(float value)
    {
        float dB = Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
        mixer.SetFloat(ParamName, dB);

        PlayerPrefs.SetFloat(SaveKey, value);
    }

    private void OnDestroy()
    {
        volumeSlider.onValueChanged.RemoveListener(SetVolume);
    }
}