using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace VRLab.Networking
{
    /// <summary>Загальний мережевий стан, який показує просторовий UI.</summary>
    public enum NetworkState
    {
        Idle,       // нічого не відбувається
        Loading,    // запит у процесі (або повторна спроба)
        Success,    // останній запит успішний
        Error       // помилка з'єднання / сервера / розбору JSON
    }

    /// <summary>
    /// Мережевий модуль на основі UnityWebRequest.
    /// - GET з автоматичним розбором JSON у [Serializable]-клас
    /// - POST JSON-пакета
    /// - таймаут, повторні спроби для мережевих помилок і 5xx
    /// - подія OnStateChanged для індикатора статусу
    /// Додайте на порожній GameObject "Network" у сцені (один на сцену).
    /// </summary>
    public class NetworkClient : MonoBehaviour
    {
        public static NetworkClient Instance { get; private set; }

        [Header("Параметри запитів")]
        [Tooltip("Таймаут одного запиту, сек")]
        [SerializeField] private int timeoutSeconds = 10;
        [Tooltip("Скільки разів повторювати запит при помилці з'єднання або 5xx")]
        [SerializeField] private int maxRetries = 2;
        [Tooltip("Пауза між повторними спробами, сек")]
        [SerializeField] private float retryDelay = 1.5f;
        [SerializeField] private bool verboseLog = true;

        /// <summary>(стан, текст повідомлення для UI)</summary>
        public event Action<NetworkState, string> OnStateChanged;

        public NetworkState State { get; private set; } = NetworkState.Idle;
        public string LastMessage { get; private set; } = "";

        private int _activeRequests;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        // ------------------------------------------------------------------
        // Публічний API
        // ------------------------------------------------------------------

        /// <summary>GET-запит, відповідь розбирається JsonUtility у тип T.</summary>
        public Coroutine GetJson<T>(string url, Action<T> onSuccess, Action<string> onError = null,
                                    string label = "Отримання даних")
        {
            return StartCoroutine(SendRoutine(
                () =>
                {
                    var req = UnityWebRequest.Get(url);
                    req.SetRequestHeader("Accept", "application/json");
                    return req;
                },
                body =>
                {
                    T data;
                    try
                    {
                        data = JsonUtility.FromJson<T>(body);
                    }
                    catch (Exception e)
                    {
                        return "Некоректний JSON: " + e.Message;
                    }
                    if (data == null) return "Порожня відповідь сервера";
                    onSuccess?.Invoke(data);
                    return null; // null = без помилки
                },
                onError, label));
        }

        /// <summary>POST-запит: payload серіалізується в JSON (JsonUtility).</summary>
        public Coroutine PostJson(string url, object payload, Action<string> onSuccess,
                                  Action<string> onError = null, string label = "Надсилання звіту")
        {
            string json = JsonUtility.ToJson(payload);
            return PostRawJson(url, json, onSuccess, onError, label);
        }

        /// <summary>POST уже готового JSON-рядка (наприклад, збереженого звіту).</summary>
        public Coroutine PostRawJson(string url, string json, Action<string> onSuccess,
                                     Action<string> onError = null, string label = "Надсилання звіту")
        {
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);
            if (verboseLog) Debug.Log($"[Network] POST {url}\n{json}");

            return StartCoroutine(SendRoutine(
                () =>
                {
                    // Новий об'єкт на кожну спробу: UnityWebRequest не можна надсилати двічі.
                    var req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST)
                    {
                        uploadHandler = new UploadHandlerRaw(bodyRaw),
                        downloadHandler = new DownloadHandlerBuffer()
                    };
                    req.SetRequestHeader("Content-Type", "application/json; charset=utf-8");
                    req.SetRequestHeader("Accept", "application/json");
                    return req;
                },
                body =>
                {
                    onSuccess?.Invoke(body);
                    return null;
                },
                onError, label));
        }

        // ------------------------------------------------------------------
        // Ядро: надсилання з таймаутом і повторами
        // ------------------------------------------------------------------

        /// <param name="handleBody">Обробка тіла відповіді; повертає текст помилки або null.</param>
        private IEnumerator SendRoutine(Func<UnityWebRequest> factory, Func<string, string> handleBody,
                                       Action<string> onError, string label)
        {
            BeginRequest(label);
            string lastError = "Невідома помилка";

            for (int attempt = 0; attempt <= maxRetries; attempt++)
            {
                using (UnityWebRequest req = factory())
                {
                    req.timeout = timeoutSeconds;
                    float t0 = Time.realtimeSinceStartup;
                    yield return req.SendWebRequest();
                    float ms = (Time.realtimeSinceStartup - t0) * 1000f;

                    if (req.result == UnityWebRequest.Result.Success)
                    {
                        string body = req.downloadHandler != null ? req.downloadHandler.text : "";
                        if (verboseLog)
                            Debug.Log($"[Network] {req.method} {req.url} -> {req.responseCode} ({ms:F0} мс)\n{body}");

                        string parseError = handleBody(body);
                        if (parseError == null)
                        {
                            EndRequest(true, $"{label}: успішно ({ms:F0} мс)");
                            yield break;
                        }
                        lastError = parseError;
                        break; // помилку розбору повторювати немає сенсу
                    }

                    lastError = DescribeError(req);
                    Debug.LogWarning($"[Network] {req.method} {req.url} — спроба {attempt + 1}: {lastError}");

                    // 4xx — помилка запиту, повтор не допоможе
                    bool retryable = req.result == UnityWebRequest.Result.ConnectionError
                                     || req.responseCode >= 500 || req.responseCode == 0;
                    if (!retryable) break;
                }

                if (attempt < maxRetries)
                {
                    SetState(NetworkState.Loading, $"{label}: повтор {attempt + 1}/{maxRetries}…");
                    yield return new WaitForSecondsRealtime(retryDelay);
                }
            }

            EndRequest(false, $"{label}: {lastError}");
            onError?.Invoke(lastError);
        }

        private static string DescribeError(UnityWebRequest req)
        {
            switch (req.result)
            {
                case UnityWebRequest.Result.ConnectionError:
                    return string.IsNullOrEmpty(req.error) || req.error.Contains("timed out")
                        ? "немає з'єднання з сервером (таймаут)"
                        : "помилка з'єднання: " + req.error;
                case UnityWebRequest.Result.ProtocolError:
                    return $"сервер повернув HTTP {req.responseCode}";
                case UnityWebRequest.Result.DataProcessingError:
                    return "помилка обробки даних: " + req.error;
                default:
                    return req.error ?? "невідома помилка";
            }
        }

        // ------------------------------------------------------------------
        // Стан для UI (враховує кілька одночасних запитів)
        // ------------------------------------------------------------------

        private void BeginRequest(string label)
        {
            _activeRequests++;
            SetState(NetworkState.Loading, label + "…");
        }

        private void EndRequest(bool success, string message)
        {
            _activeRequests = Mathf.Max(0, _activeRequests - 1);
            // Поки інші запити ще йдуть, помилку все одно показуємо, а успіх — лише в кінці.
            if (!success || _activeRequests == 0)
                SetState(success ? NetworkState.Success : NetworkState.Error, message);
        }

        private void SetState(NetworkState state, string message)
        {
            State = state;
            LastMessage = message;
            OnStateChanged?.Invoke(state, message);
        }

        /// <summary>Повернути індикатор у стан Idle (викликає UI після показу успіху).</summary>
        public void ResetToIdle()
        {
            if (_activeRequests == 0 && State == NetworkState.Success)
                SetState(NetworkState.Idle, "");
        }
    }
}
