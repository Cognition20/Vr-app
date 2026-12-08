using TMPro;
using UnityEngine;
using UnityEngine.UI;

[System.Serializable]
public class FormData
{
    public bool showHints = true;
    public bool highlightSlots = true;
    public float volume = 0.5f;
    public string userName = "";
}

public class FormController : MonoBehaviour
{
    const string Key = "form_data";

    [SerializeField] Toggle hintsToggle;
    [SerializeField] Toggle highlightToggle;
    [SerializeField] Slider volumeSlider;
    [SerializeField] TMP_Text volumeLabel;
    [SerializeField] TMP_InputField nameInput;
    [SerializeField] Button saveButton;
    [SerializeField] Button resetButton;
    [SerializeField] TMP_Text statusText;

    FormData data = new FormData();

    void Awake()
    {
        volumeSlider.onValueChanged.AddListener(v => volumeLabel.text = $"Гучність: {Mathf.RoundToInt(v * 100)}%");
        saveButton.onClick.AddListener(Save);
        resetButton.onClick.AddListener(ResetToDefaults);
    }

    void OnEnable() => Load();

    void Apply(FormData d)
    {
        hintsToggle.SetIsOnWithoutNotify(d.showHints);
        highlightToggle.SetIsOnWithoutNotify(d.highlightSlots);
        volumeSlider.SetValueWithoutNotify(d.volume);
        volumeLabel.text = $"Гучність: {Mathf.RoundToInt(d.volume * 100)}%";
        nameInput.SetTextWithoutNotify(d.userName);
    }

    void Load()
    {
        data = PlayerPrefs.HasKey(Key)
            ? JsonUtility.FromJson<FormData>(PlayerPrefs.GetString(Key))
            : new FormData();
        Apply(data);
        statusText.text = "";
    }

    void Save()
    {
        if (string.IsNullOrWhiteSpace(nameInput.text))
        {
            statusText.text = "Введіть ім'я.";
            return;
        }
        data.showHints = hintsToggle.isOn;
        data.highlightSlots = highlightToggle.isOn;
        data.volume = volumeSlider.value;
        data.userName = nameInput.text.Trim();

        PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
        statusText.text = "Збережено ✓";
    }

    void ResetToDefaults()
    {
        data = new FormData();
        PlayerPrefs.DeleteKey(Key);
        Apply(data);
        statusText.text = "Значення скинуто.";
    }
}