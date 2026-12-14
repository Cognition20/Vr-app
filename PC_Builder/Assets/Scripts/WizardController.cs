
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VRLab.Networking;

[Serializable]
public class QuizQuestion
{
    [TextArea]
    public string question;

    public string[] answers;

    public int correctAnswerIndex;

    [TextArea]
    public string explanation;
}

public class WizardController : MonoBehaviour
{
    public enum WizardState
    {
        Intro,
        Question,
        Result
    }

    [Header("Panels")]
    public GameObject introPanel;
    public GameObject questionPanel;
    public GameObject resultPanel;

    [Header("Navigation")]
    public GameObject mainMenuPanel;

    [Header("Question UI")]
    public TMP_Text questionText;
    public TMP_Text progressText;
    public TMP_Text feedbackText;

    public Button[] answerButtons;
    public TMP_Text[] answerButtonLabels;

    public Button nextButton;

    [Header("Result UI")]
    public TMP_Text resultText;

    [Header("Questions")]
    public QuizQuestion[] questions;

    [Header("Network report (Lab 4)")]
    [Tooltip("Компонент WizardReportSender (на цьому ж об'єкті Test)")]
    public WizardReportSender reportSender;

    private WizardState currentState;

    private int currentQuestionIndex;
    private int score;

    private bool answered;

    void Start()
    {
        if (reportSender == null)
            reportSender = GetComponent<WizardReportSender>();

        ShowIntro();
    }

    // Відкриття екрану тестування
    public void ShowIntro()
    {
        mainMenuPanel.SetActive(false);

        currentState = WizardState.Intro;

        introPanel.SetActive(true);
        questionPanel.SetActive(false);
        resultPanel.SetActive(false);
    }

    // Повернення до головного меню
    public void ReturnToMenu()
    {
        if (reportSender != null && reportSender.IsSessionActive)
            reportSender.FinishAndSend(completed: false);

        currentState = WizardState.Intro;

        mainMenuPanel.SetActive(true);

        introPanel.SetActive(false);
        questionPanel.SetActive(false);
        resultPanel.SetActive(false);
    }

    // Початок тестування
    public void StartWizard()
    {
        if (questions == null || questions.Length == 0)
        {
            Debug.LogError("Запитання не додані!");
            return;
        }

        currentQuestionIndex = 0;
        score = 0;

        currentState = WizardState.Question;

        if (reportSender != null)
            reportSender.StartSession(questions.Length);

        ShowQuestion();
    }

    // Відображення запитання
    private void ShowQuestion()
    {
        introPanel.SetActive(false);
        questionPanel.SetActive(true);
        resultPanel.SetActive(false);

        QuizQuestion question =
            questions[currentQuestionIndex];

        questionText.text = question.question;

        progressText.text =
            $"Запитання {currentQuestionIndex + 1} / {questions.Length}";

        feedbackText.text = "";

        answered = false;

        nextButton.interactable = false;

        if (reportSender != null)
            reportSender.BeginStep(currentQuestionIndex + 1, question.question);

        for (int i = 0; i < answerButtons.Length; i++)
        {
            Button button = answerButtons[i];

            button.onClick.RemoveAllListeners();

            if (i < question.answers.Length)
            {
                button.gameObject.SetActive(true);
                button.interactable = true;

                answerButtonLabels[i].text =
                    question.answers[i];

                int selectedIndex = i;

                button.onClick.AddListener(
                    () => SelectAnswer(selectedIndex)
                );
            }
            else
            {
                button.gameObject.SetActive(false);
            }
        }
    }

    // Перевірка відповіді
    private void SelectAnswer(int selectedIndex)
    {
        if (answered)
            return;

        answered = true;

        QuizQuestion question =
            questions[currentQuestionIndex];

        bool isCorrect =
            selectedIndex == question.correctAnswerIndex;

        if (isCorrect)
        {
            score++;

            feedbackText.text =
                "Правильно! " + question.explanation;
        }
        else
        {
            feedbackText.text =
                "Неправильно. " + question.explanation;

            if (reportSender != null)
                reportSender.RegisterError(
                    $"Обрано \"{question.answers[selectedIndex]}\", " +
                    $"правильно \"{question.answers[question.correctAnswerIndex]}\"");
        }

        if (reportSender != null)
            reportSender.CompleteStep();

        foreach (Button button in answerButtons)
        {
            button.interactable = false;
        }

        nextButton.interactable = true;
    }

    // Перехід до наступного запитання
    public void NextQuestion()
    {
        if (!answered)
            return;

        currentQuestionIndex++;

        if (currentQuestionIndex < questions.Length)
        {
            ShowQuestion();
        }
        else
        {
            ShowResult();
        }
    }

    // Фінальний результат
    private void ShowResult()
    {
        currentState = WizardState.Result;

        introPanel.SetActive(false);
        questionPanel.SetActive(false);
        resultPanel.SetActive(true);

        resultText.text =
            $"Тест завершено!\n\n" +
            $"Правильних відповідей: {score} / {questions.Length}\n" +
            $"Результат: {(float)score / questions.Length * 100:F0}%";

        // Збереження результату
        PlayerPrefs.SetInt("LastScore", score);
        PlayerPrefs.SetInt("TotalQuestions", questions.Length);
        PlayerPrefs.Save();

        Debug.Log("Результат збережено: " + score);

        if (reportSender != null)
            reportSender.FinishAndSend(completed: true);
    }

    // Повторне проходження
    public void RestartWizard()
    {
        StartWizard();
    }
}
