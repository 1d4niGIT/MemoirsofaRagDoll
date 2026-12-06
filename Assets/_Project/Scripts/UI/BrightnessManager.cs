using UnityEngine;
using UnityEngine.UI;

public class BrightnessManager : MonoBehaviour
{
    public static BrightnessManager Instance { get; private set; }

    [SerializeField] private Image overlay;

    private const string SaveKey = "Brightness";

    public float Current { get; private set; } = 1f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        Apply(PlayerPrefs.GetFloat(SaveKey, 1f));
    }

    public void Apply(float value)
    {
        Current = value;

        Color c = overlay.color;
        c.a = 1f - value;
        overlay.color = c;

        PlayerPrefs.SetFloat(SaveKey, value);
    }
}