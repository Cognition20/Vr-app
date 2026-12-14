using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

namespace VRLab.Networking
{
    /// <summary>
    /// Збирає дії користувача під час покрокового візарда (Лабораторна 3)
    /// і після завершення надсилає JSON-звіт POST-запитом на сервер.
    ///
    /// Виклики з вашого візарда:
    ///   StartSession(stepsTotal)      — при старті візарда
    ///   BeginStep(index, title)       — при показі кроку
    ///   RegisterError("опис")         — коли користувач зробив помилку
    ///   CompleteStep()                — крок виконано
    ///   FinishAndSend(completed:true) — візард завершено (або перервано: false)
    ///
    /// Якщо надіслати не вдалося — звіт зберігається на диск і
    /// відправляється повторно при наступному запуску / кнопці «Повторити».
    /// </summary>
    public class WizardReportSender : MonoBehaviour
    {
        [Header("Сервер")]
        [SerializeField] private string serverBaseUrl = "http://localhost:8080";
        [SerializeField] private string reportsEndpoint = "/api/reports";

        [Header("Ідентифікація")]
        [SerializeField] private string scenarioId = "lab3-wizard";
        [Tooltip("Якщо порожньо — генерується і зберігається в PlayerPrefs")]
        [SerializeField] private string userId = "";

        [Header("UI (необов'язково)")]
        [SerializeField] private TextMeshProUGUI resultText;          // підсумок на фінальному екрані
        [SerializeField] private NetworkStatusIndicator statusIndicator;

        public event Action<WizardReport> OnReportSent;
        public event Action<string> OnReportFailed;

        private WizardReport _report;
        private WizardStepReport _currentStep;
        private float _sessionStart, _stepStart;
        private static readonly string SessionId = Guid.NewGuid().ToString("N").Substring(0, 12);

        private string PendingDir => Path.Combine(Application.persistentDataPath, "pending_reports");
        private string Url => serverBaseUrl.TrimEnd('/') + reportsEndpoint;

        private void Awake()
        {
            if (string.IsNullOrEmpty(userId))
            {
                userId = PlayerPrefs.GetString("vrlab_user_id", "");
                if (string.IsNullOrEmpty(userId))
                {
                    userId = "user-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                    PlayerPrefs.SetString("vrlab_user_id", userId);
                    PlayerPrefs.Save();
                }
            }
        }

        private void Start()
        {
            if (statusIndicator != null) statusIndicator.RetryAction = ResendPending;
            ResendPending(); // дослати те, що не пішло минулого разу
        }

        // ================================================================== API для візарда

        public void StartSession(int stepsTotal)
        {
            _sessionStart = Time.realtimeSinceStartup;
            _report = new WizardReport
            {
                reportId = Guid.NewGuid().ToString(),
                userId = userId,
                sessionId = SessionId,
                scenarioId = scenarioId,
                deviceModel = SystemInfo.deviceModel,
                appVersion = Application.version,
                startedAtUtc = DateTime.UtcNow.ToString("o"),
                stepsTotal = stepsTotal
            };
            _currentStep = null;
        }

        public void BeginStep(int index, string title)
        {
            if (_report == null) StartSession(0);
            if (_currentStep != null && !_currentStep.completed) CloseCurrentStep(false);

            _stepStart = Time.realtimeSinceStartup;
            _currentStep = new WizardStepReport { index = index, title = title };
            _report.steps.Add(_currentStep);
        }

        public void RegisterError(string message)
        {
            if (_currentStep == null) BeginStep(-1, "поза кроком");
            _currentStep.errors++;
            _currentStep.errorMessages.Add($"{Time.realtimeSinceStartup - _stepStart:F1}s: {message}");
            _report.totalErrors++;
        }

        public void CompleteStep() => CloseCurrentStep(true);

        public void FinishAndSend(bool completed = true)
        {
            if (_report == null) { Debug.LogWarning("[Wizard] FinishAndSend без StartSession"); return; }
            CloseCurrentStep(false); // незавершений крок, якщо є

            _report.finishedAtUtc = DateTime.UtcNow.ToString("o");
            _report.totalDurationSec = Round(Time.realtimeSinceStartup - _sessionStart);
            _report.completed = completed;
            _report.stepsCompleted = _report.steps.FindAll(s => s.completed).Count;
            if (_report.stepsTotal == 0) _report.stepsTotal = _report.steps.Count;

            ShowSummary(_report, "Надсилання звіту…");
            Send(_report);
            _report = null; // сесію закрито; новий візард — новий StartSession
        }

        public bool IsSessionActive => _report != null;

        // ================================================================== внутрішнє

        private void CloseCurrentStep(bool completed)
        {
            if (_currentStep == null) return;
            _currentStep.durationSec = Round(Time.realtimeSinceStartup - _stepStart);
            _currentStep.completed = completed;
            _currentStep = null;
        }

        private void Send(WizardReport report)
        {
            string json = JsonUtility.ToJson(report, true);
            NetworkClient.Instance.PostRawJson(Url, json,
                body =>
                {
                    var ack = SafeParse(body);
                    ShowSummary(report, $"<color=#40DD60>Звіт надіслано</color> (ID {ack?.reportId ?? report.reportId})");
                    OnReportSent?.Invoke(report);
                },
                err =>
                {
                    SavePending(report.reportId, json);
                    ShowSummary(report, $"<color=#FF5555>Не надіслано: {err}</color>\nЗвіт збережено, буде надіслано пізніше.");
                    OnReportFailed?.Invoke(err);
                },
                "Звіт візарда");
        }

        private void SavePending(string id, string json)
        {
            try
            {
                Directory.CreateDirectory(PendingDir);
                File.WriteAllText(Path.Combine(PendingDir, id + ".json"), json);
            }
            catch (Exception e) { Debug.LogError("[Wizard] Не вдалося зберегти звіт: " + e.Message); }
        }

        /// <summary>Повторне надсилання збережених звітів (кнопка «Повторити»).</summary>
        public void ResendPending()
        {
            if (!Directory.Exists(PendingDir) || NetworkClient.Instance == null) return;
            foreach (string file in Directory.GetFiles(PendingDir, "*.json"))
            {
                string path = file;
                string json = File.ReadAllText(path);
                NetworkClient.Instance.PostRawJson(Url, json,
                    _ => { File.Delete(path); Debug.Log("[Wizard] Дослано: " + Path.GetFileName(path)); },
                    _ => { /* залишається на диску */ },
                    "Дослання звіту");
            }
        }

        private void ShowSummary(WizardReport r, string networkLine)
        {
            if (resultText == null) return;
            resultText.text =
                $"<b>Підсумок</b>\n" +
                $"Користувач: {r.userId}\n" +
                $"Час виконання: <b>{FormatTime(r.totalDurationSec)}</b>\n" +
                $"Кроків: {r.stepsCompleted}/{r.stepsTotal}\n" +
                $"Помилок: <b>{r.totalErrors}</b>\n\n{networkLine}";
        }

        private static ReportAckResponse SafeParse(string body)
        {
            try { return JsonUtility.FromJson<ReportAckResponse>(body); } catch { return null; }
        }

        private static float Round(float v) => Mathf.Round(v * 100f) / 100f;
        private static string FormatTime(float s) => $"{(int)s / 60:00}:{s % 60:00.0}";
    }
}
