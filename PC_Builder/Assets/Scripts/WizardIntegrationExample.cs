using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace VRLab.Networking
{
    /// <summary>
    /// ПРИКЛАД інтеграції з візардом Лабораторної 3.
    /// Якщо у вас уже є свій WizardController — просто додайте в нього
    /// виклики reportSender.* у відповідних місцях (позначено // <<<).
    /// Цей скрипт — мінімальний робочий візард для перевірки POST.
    /// </summary>
    public class WizardIntegrationExample : MonoBehaviour
    {
        [SerializeField] private WizardReportSender reportSender;
        [SerializeField] private TextMeshProUGUI stepTitleText;
        [SerializeField] private Button correctActionButton;   // «правильна дія»
        [SerializeField] private Button wrongActionButton;     // «неправильна дія» (для демонстрації помилок)
        [SerializeField] private Button restartButton;

        [SerializeField] private string[] steps =
        {
            "Крок 1. Візьміть інструмент",
            "Крок 2. Встановіть деталь у гніздо",
            "Крок 3. Закрутіть кріплення",
            "Крок 4. Перевірте з'єднання"
        };

        private int _current = -1;

        private void Start()
        {
            correctActionButton.onClick.AddListener(OnCorrect);
            wrongActionButton.onClick.AddListener(OnWrong);
            if (restartButton != null) restartButton.onClick.AddListener(StartWizard);
            StartWizard();
        }

        public void StartWizard()
        {
            reportSender.StartSession(steps.Length);          // <<< старт сесії
            _current = -1;
            SetButtons(true);
            NextStep();
        }

        private void NextStep()
        {
            _current++;
            if (_current >= steps.Length)
            {
                stepTitleText.text = "Візард завершено!";
                SetButtons(false);
                reportSender.FinishAndSend(completed: true);  // <<< формуємо і надсилаємо JSON
                return;
            }
            stepTitleText.text = steps[_current];
            reportSender.BeginStep(_current + 1, steps[_current]); // <<< початок кроку
        }

        private void OnCorrect()
        {
            reportSender.CompleteStep();                      // <<< крок виконано
            NextStep();
        }

        private void OnWrong()
        {
            reportSender.RegisterError("Неправильна дія на кроці " + (_current + 1)); // <<< помилка
        }

        private void SetButtons(bool on)
        {
            correctActionButton.interactable = on;
            wrongActionButton.interactable = on;
        }

        // Якщо користувач вийшов із візарда посередині
        private void OnApplicationPause(bool paused)
        {
            if (paused && reportSender.IsSessionActive)
                reportSender.FinishAndSend(completed: false);
        }
    }
}
