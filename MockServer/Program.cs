using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

const int Port = 8080;
string reportsDir = Path.Combine(AppContext.BaseDirectory, "reports");
string[] requiredFields = { "reportId", "userId", "totalDurationSec", "totalErrors", "steps" };

var jsonOptions = new JsonSerializerOptions
{
    PropertyNamingPolicy = null,                          // імена полів як у C#-моделях Unity
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // кирилиця без \uXXXX
    WriteIndented = true
};

var sensors = new SensorDef[]
{
    new("temp",      "Температура", "°C",   22.0,  4.0,  18,  26),
    new("humidity",  "Вологість",   "%",    45.0,  15.0, 30,  60),
    new("co2",       "CO₂",         "ppm",  700,   350,  400, 1000),
    new("pressure",  "Тиск",        "кПа",  101.3, 0.6,  100, 103),
    new("vibration", "Вібрація",    "мм/с", 2.5,   2.5,  0,   4.5),
    new("power",     "Споживання",  "кВт",  3.2,   1.5,  0,   4.5),
};

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls($"http://0.0.0.0:{Port}");
builder.Logging.SetMinimumLevel(LogLevel.Warning);
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNamingPolicy = null;
    o.SerializerOptions.Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping;
});
var app = builder.Build();

// ---------- журнал запитів ----------
app.Use(async (ctx, next) =>
{
    await next();
    Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] {ctx.Connection.RemoteIpAddress} " +
                      $"{ctx.Request.Method} {ctx.Request.Path}{ctx.Request.QueryString} -> {ctx.Response.StatusCode}");
});

// ---------- ?delay= і ?fail= для тестування статусів ----------
app.Use(async (ctx, next) =>
{
    if (ctx.Request.Query.TryGetValue("delay", out var d) &&
        double.TryParse(d, NumberStyles.Float, CultureInfo.InvariantCulture, out double sec))
    {
        await Task.Delay(TimeSpan.FromSeconds(Math.Clamp(sec, 0, 30)));
    }

    if (ctx.Request.Query.TryGetValue("fail", out var f) && int.TryParse(f, out int code))
    {
        ctx.Response.StatusCode = code;
        await ctx.Response.WriteAsJsonAsync(new { status = "error", message = $"Simulated HTTP {code}" });
        return;
    }
    await next();
});

// ---------- GET ----------
app.MapGet("/api/health", () => Results.Json(new { status = "ok", time = NowIso() }));

app.MapGet("/api/sensors", () =>
{
    double t = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
    var readings = sensors.Select((s, i) =>
    {
        double value = s.Base + s.Amp * Math.Sin(t / (20 + i * 7)) + (Random.Shared.NextDouble() * 2 - 1) * s.Amp * 0.15;
        double margin = (s.Max - s.Min) * 0.1;
        string status = value < s.Min - margin || value > s.Max + margin ? "critical"
                      : value < s.Min || value > s.Max ? "warning"
                      : "ok";
        return new
        {
            id = s.Id,
            name = s.Name,
            value = Math.Round(value, 2),
            unit = s.Unit,
            min = s.Min,
            max = s.Max,
            status
        };
    }).ToList();

    return Results.Json(new { stationId = "LAB-VR-01", timestamp = NowIso(), sensors = readings });
});

app.MapGet("/api/reports", () =>
{
    if (!Directory.Exists(reportsDir))
        return Results.Json(new { count = 0, reports = Array.Empty<object>() });

    var list = Directory.GetFiles(reportsDir, "*.json").OrderBy(p => p).Select(p =>
    {
        var r = JsonNode.Parse(File.ReadAllText(p))!.AsObject();
        return new
        {
            reportId = r["reportId"]?.ToString(),
            userId = r["userId"]?.ToString(),
            totalDurationSec = r["totalDurationSec"]?.GetValue<double>(),
            totalErrors = r["totalErrors"]?.GetValue<int>(),
            completed = r["completed"]?.GetValue<bool>(),
            receivedAt = r["receivedAt"]?.ToString()
        };
    }).ToList();

    return Results.Json(new { count = list.Count, reports = list });
});

// ---------- POST звіту візарда ----------
app.MapPost("/api/reports", async (HttpRequest request) =>
{
    string raw;
    using (var reader = new StreamReader(request.Body))
        raw = await reader.ReadToEndAsync();

    JsonObject? report;
    try
    {
        report = JsonNode.Parse(raw) as JsonObject;
    }
    catch (JsonException e)
    {
        return Results.Json(new { status = "error", message = "Invalid JSON: " + e.Message }, statusCode: 400);
    }
    if (report is null)
        return Results.Json(new { status = "error", message = "JSON object expected" }, statusCode: 400);

    var missing = requiredFields.Where(f => !report.ContainsKey(f)).ToList();
    if (missing.Count > 0)
        return Results.Json(new { status = "error", message = "Missing fields: " + string.Join(", ", missing) },
                            statusCode: 422);

    // Безпечне ім'я файлу з reportId
    string rid = new string((report["reportId"]?.ToString() ?? "")
        .Where(c => char.IsLetterOrDigit(c) || c == '-').Take(64).ToArray());
    if (rid.Length == 0) rid = "report";

    Directory.CreateDirectory(reportsDir);
    string path = Path.Combine(reportsDir, rid + ".json");
    bool duplicate = File.Exists(path); // ідемпотентність: повторне надсилання не дублює звіт

    string receivedAt = NowIso();
    report["receivedAt"] = receivedAt;
    await File.WriteAllTextAsync(path, report.ToJsonString(jsonOptions));

    int steps = report["steps"] is JsonArray arr ? arr.Count : 0;
    Console.ForegroundColor = ConsoleColor.Green;
    Console.WriteLine($"  ЗВІТ {rid}: user={report["userId"]} час={report["totalDurationSec"]}с " +
                      $"помилок={report["totalErrors"]} кроків={steps}{(duplicate ? " (повтор)" : "")}");
    Console.ResetColor();

    var ack = new
    {
        status = "ok",
        reportId = rid,
        receivedAt,
        message = duplicate ? "Duplicate, updated" : "Report stored"
    };
    return duplicate ? Results.Json(ack, statusCode: 200) : Results.Json(ack, statusCode: 201);
});

app.MapFallback(() => Results.Json(new { status = "error", message = "Not found" }, statusCode: 404));

Console.OutputEncoding = System.Text.Encoding.UTF8;
Console.WriteLine($"Мок-сервер запущено: http://localhost:{Port}   (у мережі: http://{LocalIp()}:{Port})");
Console.WriteLine($"Звіти зберігаються в: {reportsDir}");
Console.WriteLine("Ctrl+C — зупинити");
app.Run();

// ---------- допоміжне ----------
static string NowIso() => DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);

static string LocalIp()
{
    try
    {
        using var s = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
        s.Connect("8.8.8.8", 80); // пакет не надсилається, лише визначається інтерфейс
        return ((IPEndPoint)s.LocalEndPoint!).Address.ToString();
    }
    catch (SocketException)
    {
        return "127.0.0.1";
    }
}

record SensorDef(string Id, string Name, string Unit, double Base, double Amp, double Min, double Max);