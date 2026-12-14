using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VRLab.Networking
{
    /// <summary>
    /// Індикатор мережевого статусу на World Space Canvas:
    /// кольорова «лампочка», обертальний спінер під час завантаження,
    /// текст стану і кнопка «Повторити» при помилці.
    /// </summary>
    public class NetworkStatusIndicator : MonoBehaviour
    {
        [Header("Посилання на UI")]
        [SerializeField] private Image statusLamp;          // кружечок-індикатор
        [SerializeField] private RectTransform spinner;     // іконка, що обертається
        [SerializeField] private TextMeshProUGUI statusText;
        [SerializeField] private Button retryButton;        // необов'язково
        [SerializeField] private CanvasGroup panelGroup;    // необов'язково, для плавного зникнення

        [Header("Кольори")]
        [SerializeField] private Color idleColor = new Color(0.55f, 0.55f, 0.6f);
        [SerializeField] private Color loadingColor = new Color(1f, 0.75f, 0.1f);
        [SerializeField] private Color successColor = new Color(0.2f, 0.85f, 0.35f);
        [SerializeField] private Color errorColor = new Color(0.95f, 0.25f, 0.25f);

        [Header("Поведінка")]
        [SerializeField] private float spinnerSpeed = 270f;      // град/сек
        [SerializeField] private float successHideDelay = 3f;    // через скільки сек повернутись в Idle

        /// <summary>Що робити по кнопці «Повторити» (призначає DashboardController / Wizard).</summary>
        public System.Action RetryAction;

        private NetworkState _state = NetworkState.Idle;
        private float _successTimer;

        private void OnEnable()
        {
            if (retryButton != null) retryButton.onClick.AddListener(OnRetryClicked);
            TrySubscribe();
        }

        private void Start() => TrySubscribe(); // якщо NetworkClient ініціалізувався пізніше

        private bool _subscribed;
        private void TrySubscribe()
        {
            if (_subscribed || NetworkClient.Instance == null) return;
            NetworkClient.Instance.OnStateChanged += Apply;
            _subscribed = true;
            Apply(NetworkClient.Instance.State, NetworkClient.Instance.LastMessage);
        }

        private void OnDisable()
        {
            if (retryButton != null) retryButton.onClick.RemoveListener(OnRetryClicked);
            if (_subscribed && NetworkClient.Instance != null)
                NetworkClient.Instance.OnStateChanged -= Apply;
            _subscribed = false;
        }

        private void Apply(NetworkState state, string message)
        {
            _state = state;
            _successTimer = successHideDelay;

            string prefix;
            Color c;
            switch (state)
            {
                case NetworkState.Loading: c = loadingColor; prefix = "Завантаження"; break;
                case NetworkState.Success: c = successColor; prefix = "Успіх"; break;
                case NetworkState.Error:   c = errorColor;   prefix = "Помилка з'єднання"; break;
                default:                   c = idleColor;    prefix = "Онлайн"; break;
            }

            if (statusLamp != null) statusLamp.color = c;
            if (spinner != null) spinner.gameObject.SetActive(state == NetworkState.Loading);
            if (retryButton != null) retryButton.gameObject.SetActive(state == NetworkState.Error);
            if (statusText != null)
            {
                statusText.color = c;
                statusText.text = string.IsNullOrEmpty(message) ? prefix : $"<b>{prefix}</b>\n<size=70%>{message}</size>";
            }
            if (panelGroup != null) panelGroup.alpha = 1f;
        }

        private void Update()
        {
            if (_state == NetworkState.Loading && spinner != null)
                spinner.Rotate(0f, 0f, -spinnerSpeed * Time.unscaledDeltaTime);

            if (_state == NetworkState.Success)
            {
                _successTimer -= Time.unscaledDeltaTime;
                if (panelGroup != null && _successTimer < 1f)
                    panelGroup.alpha = Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(_successTimer));
                if (_successTimer <= 0f && NetworkClient.Instance != null)
                    NetworkClient.Instance.ResetToIdle();
            }
        }

        private void OnRetryClicked() => RetryAction?.Invoke();
    }
}
