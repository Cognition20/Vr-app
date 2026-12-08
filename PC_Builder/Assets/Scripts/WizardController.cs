using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class WizardStep
{
    public string title;
    public GameObject panel;
    public bool isQuestion;
    public Toggle[] answers;   // варіанти відповіді
    public int correctIndex;   // індекс правильної
}

[Serializable]
public class WizardResult
{
    public int score;
    public int total;
    public float percent;
    public bool passed;
    public float seconds;
    public string finishedAt;
}

public enum WizardState { Running, Finished }

public class WizardController : MonoBehaviour
{
    [SerializeField] WizardStep[] steps;
    [SerializeField] GameObject resultPanel;
    [SerializeField] TMP_Text stepLabel, hintText, resultText, nextLabel;
    [SerializeField] Button backButton, nextButton, restartButton;
    [SerializeField] Slider progress;
    [SerializeField, Range(0, 1)] float passThreshold = 0.7f;

    WizardState state;
    int index;
    float startTime;
    readonly Dictionary<int, int> given = new Dictionary<int, int>();

    void Awake()
    {
        nextButton.onClick.AddListener(Next);
        backButton.onClick.AddListener(Back);
        restartButton.onClick.AddListener(Restart);
    }

    void OnEnable() => Restart();

    void Restart()
    {
        resultText.text = "";
        given.Clear();
        foreach (var s in steps)
            if (s.answers != null)
                foreach (var t in s.answers) t.SetIsOnWithoutNotify(false);

        index = 0;
        startTime = Time.time;
        state = WizardState.Running;
        resultPanel.SetActive(false);
        ShowStep();
    }

    void ShowStep()
    {
        for (int i = 0; i < steps.Length; i++)
            steps[i].panel.SetActive(i == index);

        stepLabel.text = $"Крок {index + 1}/{steps.Length}: {steps[index].title}";
        progress.value = (float)index / steps.Length;
        backButton.interactable = index > 0;
        nextLabel.text = index == steps.Length - 1 ? "Завершити" : "Далі";
        hintText.text = "";
    }

    void Next()
    {
        Debug.Log("Next clicked");
        if (state != WizardState.Running) return;

        var step = steps[index];
        if (step.isQuestion)
        {
            int sel = SelectedIndex(step);
            if (sel < 0) { hintText.text = "Оберіть відповідь."; return; }
            given[index] = sel;
        }

        if (index >= steps.Length - 1) { Finish(); return; }
        index++;
        ShowStep();
    }

    void Back()
    {
        if (state != WizardState.Running || index == 0) return;
        index--;
        ShowStep();
    }

    static int SelectedIndex(WizardStep s)
    {
        for (int i = 0; i < s.answers.Length; i++)
            if (s.answers[i].isOn) return i;
        return -1;
    }

    void Finish()
    {
        state = WizardState.Finished;

        int total = 0, score = 0;
        for (int i = 0; i < steps.Length; i++)
        {
            if (!steps[i].isQuestion) continue;
            total++;
            if (given.TryGetValue(i, out int a) && a == steps[i].correctIndex) score++;
        }

        float percent = total == 0 ? 1f : (float)score / total;
        var result = new WizardResult
        {
            score = score,
            total = total,
            percent = percent * 100f,
            passed = percent >= passThreshold,
            seconds = Time.time - startTime,
            finishedAt = DateTime.Now.ToString("s")
        };

        File.WriteAllText(
            Path.Combine(Application.persistentDataPath, "wizard_result.json"),
            JsonUtility.ToJson(result, true));

        foreach (var s in steps) s.panel.SetActive(false);
        resultPanel.SetActive(true);
        progress.value = 1f;
        stepLabel.text = "Результат";
        resultText.text = $"{score}/{total} ({result.percent:0}%)\n" +
                          (result.passed ? "Тест складено ✓" : "Тест не складено ✗") +
                          $"\nЧас: {result.seconds:0} с";
    }
}