using System;
using System.Collections.Generic;

// Класи-моделі для JsonUtility: [Serializable], публічні поля,
// імена полів збігаються з ключами JSON.

namespace VRLab.Networking
{
    // ===================== Open-Meteo (реальний погодний сервіс, без ключа) =====================
    // https://api.open-meteo.com/v1/forecast?latitude=50.45&longitude=30.52
    //   &current=temperature_2m,relative_humidity_2m,apparent_temperature,wind_speed_10m,pressure_msl,weather_code
    //   &timezone=auto

    [Serializable]
    public class OpenMeteoResponse
    {
        public float latitude;
        public float longitude;
        public string timezone;
        public OpenMeteoCurrent current;
        public OpenMeteoUnits current_units;
    }

    [Serializable]
    public class OpenMeteoCurrent
    {
        public string time;
        public float temperature_2m;
        public float relative_humidity_2m;
        public float apparent_temperature;
        public float wind_speed_10m;
        public float pressure_msl;
        public int weather_code;
    }

    [Serializable]
    public class OpenMeteoUnits
    {
        public string temperature_2m;
        public string relative_humidity_2m;
        public string wind_speed_10m;
        public string pressure_msl;
    }

    // ===================== Локальний мок-сервер датчиків =====================
    // GET http://<IP>:8080/api/sensors

    [Serializable]
    public class SensorsResponse
    {
        public string stationId;
        public string timestamp;
        public List<SensorReading> sensors;
    }

    [Serializable]
    public class SensorReading
    {
        public string id;
        public string name;
        public float value;
        public string unit;
        public float min;      // нижня межа норми
        public float max;      // верхня межа норми
        public string status;  // "ok" | "warning" | "critical"
    }

    // ===================== Звіт візарда (POST) =====================

    [Serializable]
    public class WizardReport
    {
        public string reportId;         // GUID звіту
        public string userId;           // ідентифікатор користувача
        public string sessionId;        // ідентифікатор сесії (запуск програми)
        public string scenarioId;       // який сценарій/візард
        public string deviceModel;
        public string appVersion;
        public string startedAtUtc;     // ISO-8601
        public string finishedAtUtc;
        public float totalDurationSec;
        public int totalErrors;
        public int stepsCompleted;
        public int stepsTotal;
        public bool completed;
        public List<WizardStepReport> steps = new List<WizardStepReport>();
    }

    [Serializable]
    public class WizardStepReport
    {
        public int index;
        public string title;
        public float durationSec;
        public int errors;
        public List<string> errorMessages = new List<string>();
        public bool completed;
    }

    [Serializable]
    public class ReportAckResponse
    {
        public string status;    // "ok"
        public string reportId;
        public string receivedAt;
        public string message;
    }
}
