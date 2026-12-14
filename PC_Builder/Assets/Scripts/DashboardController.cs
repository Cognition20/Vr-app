using System;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace VRLab.Networking
{
    /// <summary>
    /// Просторовий дашборд: періодично робить GET-запит і виводить дані
    /// на World Space Canvas у VR-сцені.
    /// Джерело: реальний погодний сервіс Open-Meteo або локальний мок-сервер датчиків.
    /// </summary>
    public class DashboardController : MonoBehaviour
    {
        public enum DataSource { OpenMeteoWeather, MockSensors }

        [Header("Джерело даних")]
        [SerializeField] private DataSource source = DataSource.OpenMeteoWeather;

        [Tooltip("Open-Meteo: координати (за замовчуванням — Київ)")]
        [SerializeField] private float latitude = 50.45f;
        [SerializeField] private float longitude = 30.52f;
        [SerializeField] private string locationName = "Київ";

        [Tooltip("Мок-сервер. На шоломі Quest вкажіть IP комп'ютера, а не localhost!")]
        [SerializeField] private string mockServerBaseUrl = "http://localhost:8080";
        [Tooltip("Для тесту індикації: напр. \"delay=3\" або \"fail=500\"")]
        [SerializeField] private string mockTestQuery = "";

        [Tooltip("Автооновлення, сек (0 — вимкнено)")]
        [SerializeField] private float refreshInterval = 30f;

        [Header("UI-елементи дашборду")]
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI mainValueText;   // великий головний показник
        [SerializeField] private TextMeshProUGUI detailsText;     // список параметрів
        [SerializeField] private TextMeshProUGUI updatedAtText;
        [SerializeField] private Button refreshButton;            // кнопка «Оновити» (XR Ray / Poke)
        [SerializeField] private Button switchSourceButton;       // необов'язково
        [SerializeField] private NetworkStatusIndicator statusIndicator;

        private float _timer;
        private bool _requestInFlight;

        private void Start()
        {
            if (refreshButton != null) refreshButton.onClick.AddListener(Refresh);
            if (switchSourceButton != null) switchSourceButton.onClick.AddListener(SwitchSource);
            if (statusIndicator != null) statusIndicator.RetryAction = Refresh;
            Refresh();
        }

        private void Update()
        {
            if (refreshInterval <= 0f) return;
            _timer += Time.unscaledDeltaTime;
            if (_timer >= refreshInterval) Refresh();
        }

        public void SwitchSource()
        {
            source = source == DataSource.OpenMeteoWeather ? DataSource.MockSensors : DataSource.OpenMeteoWeather;
            Refresh();
        }

        /// <summary>Публічний метод — можна викликати з кнопки чи жесту у VR.</summary>
        public void Refresh()
        {
            _timer = 0f;
            if (_requestInFlight || NetworkClient.Instance == null) return;
            _requestInFlight = true;

            if (source == DataSource.OpenMeteoWeather)
            {
                string url = BuildOpenMeteoUrl();
                NetworkClient.Instance.GetJson<OpenMeteoResponse>(url, ShowWeather, ShowError, "Погода");
            }
            else
            {
                string url = mockServerBaseUrl.TrimEnd('/') + "/api/sensors"
                             + (string.IsNullOrEmpty(mockTestQuery) ? "" : "?" + mockTestQuery);
                NetworkClient.Instance.GetJson<SensorsResponse>(url, ShowSensors, ShowError, "Датчики");
            }
        }

        private string BuildOpenMeteoUrl()
        {
            var inv = CultureInfo.InvariantCulture; // крапка в координатах незалежно від локалі ОС
            return "https://api.open-meteo.com/v1/forecast" +
                   $"?latitude={latitude.ToString(inv)}&longitude={longitude.ToString(inv)}" +
                   "&current=temperature_2m,relative_humidity_2m,apparent_temperature," +
                   "wind_speed_10m,pressure_msl,weather_code&wind_speed_unit=ms&timezone=auto";
        }

        // ------------------------------------------------------------------ відображення

        private void ShowWeather(OpenMeteoResponse r)
        {
            _requestInFlight = false;
            var c = r.current;
            if (c == null) { ShowError("у відповіді немає блоку current"); return; }

            SetText(titleText, $"Погода — {locationName}");
            SetText(mainValueText, $"{c.temperature_2m:F1}°C  <size=50%>{WeatherCodeToText(c.weather_code)}</size>");

            var sb = new StringBuilder();
            sb.AppendLine($"Відчувається як: <b>{c.apparent_temperature:F1}°C</b>");
            sb.AppendLine($"Вологість: <b>{c.relative_humidity_2m:F0}%</b>");
            sb.AppendLine($"Вітер: <b>{c.wind_speed_10m:F1} м/с</b>");
            sb.AppendLine($"Тиск: <b>{c.pressure_msl:F0} гПа</b>");
            SetText(detailsText, sb.ToString());
            SetText(updatedAtText, $"Дані на {c.time?.Replace('T', ' ')} • оновлено {DateTime.Now:HH:mm:ss}");
        }

        private void ShowSensors(SensorsResponse r)
        {
            _requestInFlight = false;
            SetText(titleText, $"Датчики — {r.stationId}");

            int ok = 0, warn = 0, crit = 0;
            var sb = new StringBuilder();
            if (r.sensors != null)
            {
                foreach (var s in r.sensors)
                {
                    string color = s.status == "critical" ? "#FF4444" : s.status == "warning" ? "#FFB020" : "#40DD60";
                    if (s.status == "critical") crit++; else if (s.status == "warning") warn++; else ok++;
                    sb.AppendLine($"<color={color}>●</color> {s.name}: <b>{s.value:F1} {s.unit}</b> " +
                                  $"<size=70%><color=#AAAAAA>(норма {s.min:F0}–{s.max:F0})</color></size>");
                }
            }
            SetText(mainValueText, $"<color=#40DD60>{ok}</color> / <color=#FFB020>{warn}</color> / <color=#FF4444>{crit}</color>" +
                                   "  <size=40%>норма / увага / критично</size>");
            SetText(detailsText, sb.ToString());
            SetText(updatedAtText, $"Сервер: {r.timestamp} • оновлено {DateTime.Now:HH:mm:ss}");
        }

        private void ShowError(string error)
        {
            _requestInFlight = false;
            // Старі дані залишаються на екрані, позначаємо що вони застарілі.
            SetText(updatedAtText, $"<color=#FF5555>Не вдалося оновити: {error}</color>");
        }

        private static void SetText(TextMeshProUGUI t, string value)
        {
            if (t != null) t.text = value;
        }

        // Коди WMO, які повертає Open-Meteo
        private static string WeatherCodeToText(int code)
        {
            if (code == 0) return "ясно";
            if (code <= 3) return "хмарно";
            if (code <= 48) return "туман";
            if (code <= 57) return "мряка";
            if (code <= 67) return "дощ";
            if (code <= 77) return "сніг";
            if (code <= 82) return "злива";
            if (code <= 86) return "снігопад";
            return "гроза";
        }
    }
}
