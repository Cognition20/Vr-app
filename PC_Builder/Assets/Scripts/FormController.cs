
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FormController : MonoBehaviour
{
    [Header("UI Elements")]
    public Toggle SoundToggle;
    public Slider SoundSlider;
    public Button SaveButton;
    public Button ResetButton;
    public TMP_InputField InputField;
    public Button MenuButton;

    [Header("Navigation")]
    public GameObject MainMenuPanel;
    public GameObject FormPanel;

    [Header("Default Values")]
    public float DefaultVolume = 0.5f;
    public string DefaultName = "Player";

    private const string SoundKey = "SoundEnabled";
    private const string VolumeKey = "SoundVolume";
    private const string NameKey = "PlayerName";

    void Awake()
    {
        // Підключення кнопок
        SaveButton.onClick.AddListener(SaveData);
        ResetButton.onClick.AddListener(ResetData);
        MenuButton.onClick.AddListener(ReturnToMenu);

        // Відстеження змін налаштувань
        SoundToggle.onValueChanged.AddListener(OnSoundChanged);
        SoundSlider.onValueChanged.AddListener(OnVolumeChanged);
    }

    void Start()
    {
        LoadData();
    }

    // Завантаження збережених даних
    public void LoadData()
    {
        SoundToggle.SetIsOnWithoutNotify(
            PlayerPrefs.GetInt(SoundKey, 1) == 1
        );

        SoundSlider.SetValueWithoutNotify(
            PlayerPrefs.GetFloat(VolumeKey, DefaultVolume)
        );

        InputField.SetTextWithoutNotify(
            PlayerPrefs.GetString(NameKey, DefaultName)
        );

        ApplySoundSettings();
    }

    // Збереження даних
    public void SaveData()
    {
        PlayerPrefs.SetInt(
            SoundKey,
            SoundToggle.isOn ? 1 : 0
        );

        PlayerPrefs.SetFloat(
            VolumeKey,
            SoundSlider.value
        );

        PlayerPrefs.SetString(
            NameKey,
            InputField.text
        );

        PlayerPrefs.Save();

        Debug.Log("Дані успішно збережено!");
    }

    // Скидання налаштувань
    public void ResetData()
    {
        SoundToggle.SetIsOnWithoutNotify(true);
        SoundSlider.SetValueWithoutNotify(DefaultVolume);
        InputField.SetTextWithoutNotify(DefaultName);

        ApplySoundSettings();

        SaveData();

        Debug.Log("Налаштування скинуто!");
    }

    // Зміна стану звуку
    private void OnSoundChanged(bool value)
    {
        ApplySoundSettings();
    }

    // Зміна гучності
    private void OnVolumeChanged(float value)
    {
        ApplySoundSettings();
    }

    // Застосування налаштувань звуку
    private void ApplySoundSettings()
    {
        AudioListener.volume = SoundToggle.isOn
            ? SoundSlider.value
            : 0f;
    }

    // Відкриття форми
    public void OpenForm()
    {
        MainMenuPanel.SetActive(false);
        FormPanel.SetActive(true);

        LoadData();
    }

    // Повернення до головного меню
    public void ReturnToMenu()
    {
        FormPanel.SetActive(false);
        MainMenuPanel.SetActive(true);
    }

    private void OnDestroy()
    {
        SaveButton.onClick.RemoveListener(SaveData);
        ResetButton.onClick.RemoveListener(ResetData);
        MenuButton.onClick.RemoveListener(ReturnToMenu);

        SoundToggle.onValueChanged.RemoveListener(OnSoundChanged);
        SoundSlider.onValueChanged.RemoveListener(OnVolumeChanged);
    }
}
