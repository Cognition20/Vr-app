using TMPro;
using UnityEngine;

public class QuizManager : MonoBehaviour
{
    [SerializeField] private TMP_InputField nameInput;

    public void Save()
    {
        if (string.IsNullOrWhiteSpace(nameInput.text))
            return;

        PlayerPrefs.SetString("UserName", nameInput.text);
        PlayerPrefs.Save();

        Debug.Log("Ім'я збережено: " + nameInput.text);
    }

    public void Reset()
    {
        nameInput.text = "";
        PlayerPrefs.DeleteKey("UserName");
    }

    private void Start()
    {
        nameInput.text = PlayerPrefs.GetString("UserName", "");
    }
}