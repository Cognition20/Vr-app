using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace VRLab.MixedReality
{
    /// <summary>
    /// Інформаційне вікно, зафіксоване просторовим якорем (OVRSpatialAnchor)
    /// поруч з об'єктом на столі, зі збереженням між запусками (Local Persistence).
    ///
    /// Перший запуск:  об'єкт поставлено на стіл → вікно ставиться поруч →
    ///                 створюється якір → SaveAnchorAsync → UUID у PlayerPrefs.
    /// Повторний запуск: UUID з PlayerPrefs → LoadUnboundAnchorsAsync → LocalizeAsync →
    ///                 вікно ставиться в збережену позу → BindTo.
    ///
    /// Скрипт вішається на КОРІНЬ вікна (World Space Canvas без батька в ієрархії).
    /// </summary>
    public class AnchoredInfoPanel : MonoBehaviour
    {
        private const string UuidKey = "vrlab_infopanel_anchor_uuid";
        private const string SavedAtKey = "vrlab_infopanel_anchor_saved_at";

        [Header("Прив'язка до об'єкта")]
        [SerializeField] private TableObjectPlacer placer;
        [Tooltip("Зсув від об'єкта з погляду користувача: X — праворуч, Y — вгору, Z — до користувача (м)")]
        [SerializeField] private Vector3 offsetFromObject = new Vector3(0.35f, 0.25f, 0f);

        [Header("UI")]
        [Tooltip("Текст зі статусом якоря (UUID, координати, створено/відновлено)")]
        [SerializeField] private TextMeshProUGUI anchorStatusText;

        public enum AnchorState { None, Creating, Saved, Restoring, Restored, Failed }
        public AnchorState State { get; private set; } = AnchorState.None;
        public Guid AnchorUuid => _anchor != null ? _anchor.Uuid : Guid.Empty;

        private OVRSpatialAnchor _anchor;
        private readonly List<OVRSpatialAnchor.UnboundAnchor> _unbound = new List<OVRSpatialAnchor.UnboundAnchor>();
        private bool _busy;

        private async void Start()
        {
            // Якір керує світовою позою, тому вікно не повинно мати батька
            if (transform.parent != null)
            {
                Debug.LogWarning("[Anchor] Вікно перенесено в корінь сцени (якір потребує кореневого об'єкта)");
                transform.SetParent(null, true);
            }

            if (placer == null) placer = FindFirstObjectByType<TableObjectPlacer>();

            // 1. Спроба відновити збережений якір
            string saved = PlayerPrefs.GetString(UuidKey, "");
            if (Guid.TryParse(saved, out Guid uuid))
            {
                if (await TryRestore(uuid)) return;
                Debug.LogWarning("[Anchor] Збережений якір не відновився — буде створено новий");
                PlayerPrefs.DeleteKey(UuidKey);
            }

            // 2. Якоря немає — чекаємо, поки об'єкт стане на стіл, і створюємо новий
            if (placer != null && !placer.IsPlaced)
            {
                SetStatus("Очікування розміщення об'єкта на столі…");
                placer.OnPlaced += OnObjectPlacedFirstTime;
            }
            else
            {
                PlaceNearObject();
                await CreateAndSaveAnchor();
            }
        }

        private async void OnObjectPlacedFirstTime(Transform obj, Meta.XR.MRUtilityKit.MRUKAnchor table)
        {
            placer.OnPlaced -= OnObjectPlacedFirstTime;
            PlaceNearObject();
            await CreateAndSaveAnchor();
        }

        // ================================================================== Відновлення

        private async Task<bool> TryRestore(Guid uuid)
        {
            State = AnchorState.Restoring;
            SetStatus($"Відновлення якоря…\n<size=70%>{uuid}</size>");

            var result = await OVRSpatialAnchor.LoadUnboundAnchorsAsync(new[] { uuid }, _unbound);
            if (!result.Success || result.Value == null || result.Value.Count == 0)
            {
                Debug.LogWarning($"[Anchor] LoadUnboundAnchorsAsync: не знайдено ({(result.Success ? "порожньо" : result.Status.ToString())})");
                return false;
            }

            OVRSpatialAnchor.UnboundAnchor unbound = result.Value[0];

            if (!unbound.Localized)
            {
                bool localized = await unbound.LocalizeAsync();
                if (!localized)
                {
                    Debug.LogWarning("[Anchor] Не вдалося локалізувати якір (інша кімната / мало ознак)");
                    return false;
                }
            }

            if (!unbound.TryGetPose(out Pose pose))
            {
                Debug.LogWarning("[Anchor] Поза якоря тимчасово недоступна");
                return false;
            }

            // Ставимо вікно в збережену позу і одразу прив'язуємо компонент якоря
            transform.SetPositionAndRotation(pose.position, pose.rotation);
            _anchor = gameObject.AddComponent<OVRSpatialAnchor>();
            unbound.BindTo(_anchor);

            State = AnchorState.Restored;
            string savedAt = PlayerPrefs.GetString(SavedAtKey, "?");
            SetStatus($"<color=#40DD60><b>Відновлено з якоря</b></color>\n" +
                      $"<size=70%>UUID: {_anchor.Uuid}\n" +
                      $"Позиція: {pose.position.x:F2}, {pose.position.y:F2}, {pose.position.z:F2}\n" +
                      $"Збережено: {savedAt}</size>");
            Debug.Log($"[Anchor] Відновлено {_anchor.Uuid} у {pose.position:F2}");
            return true;
        }

        // ================================================================== Створення

        private async Task CreateAndSaveAnchor()
        {
            if (_busy) return;
            _busy = true;
            try
            {
                State = AnchorState.Creating;
                SetStatus("Створення просторового якоря…");

                _anchor = gameObject.AddComponent<OVRSpatialAnchor>();

                // Чекаємо, поки рантайм створить і локалізує якір
                bool localized = await _anchor.WhenLocalizedAsync();
                if (!localized)
                {
                    Fail("Якір не створено (перевірте Anchor Support в OVRManager)");
                    return;
                }

                var save = await _anchor.SaveAnchorAsync();
                if (!save.Success)
                {
                    Fail($"Не вдалося зберегти якір: {save.Status}");
                    return;
                }

                string savedAt = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
                PlayerPrefs.SetString(UuidKey, _anchor.Uuid.ToString());
                PlayerPrefs.SetString(SavedAtKey, savedAt);
                PlayerPrefs.Save();

                State = AnchorState.Saved;
                Vector3 p = transform.position;
                SetStatus($"<color=#40DD60><b>Якір створено і збережено</b></color>\n" +
                          $"<size=70%>UUID: {_anchor.Uuid}\n" +
                          $"Позиція: {p.x:F2}, {p.y:F2}, {p.z:F2}\n" +
                          $"Перезапустіть сцену — вікно відновиться тут.</size>");
                Debug.Log($"[Anchor] Збережено {_anchor.Uuid} у {p:F2}");
            }
            finally
            {
                _busy = false;
            }
        }

        // ================================================================== Публічні дії

        /// <summary>Стерти збережений якір і створити новий біля об'єкта.</summary>
        public async void ResetAnchor()
        {
            if (_busy) return;
            await EraseCurrentAnchor();
            PlaceNearObject();
            await CreateAndSaveAnchor();
        }

        /// <summary>Перенести вікно перед користувачем і зберегти там новий якір.</summary>
        public async void MoveInFrontOfUserAndSave()
        {
            if (_busy) return;
            await EraseCurrentAnchor();

            Transform head = MRUtils.GetHead();
            if (head != null)
            {
                Vector3 fwd = head.forward; fwd.y = 0f; fwd.Normalize();
                Vector3 pos = head.position + fwd * 0.7f;
                transform.SetPositionAndRotation(pos, Quaternion.LookRotation(fwd, Vector3.up));
            }
            await CreateAndSaveAnchor();
        }

        private async Task EraseCurrentAnchor()
        {
            if (_anchor != null)
            {
                var erase = await _anchor.EraseAnchorAsync();
                Debug.Log($"[Anchor] Стерто {_anchor.Uuid}: {erase.Success}");
                Destroy(_anchor);
                _anchor = null;
                await Task.Yield(); // компонент знищується в кінці кадру
            }
            PlayerPrefs.DeleteKey(UuidKey);
            PlayerPrefs.DeleteKey(SavedAtKey);
            PlayerPrefs.Save();
            State = AnchorState.None;
        }

        // ================================================================== Розміщення

        /// <summary>Поставити вікно поруч з об'єктом на столі, обличчям до користувача.</summary>
        private void PlaceNearObject()
        {
            Transform head = MRUtils.GetHead();
            Vector3 headPos = head != null ? head.position : Vector3.zero;

            Vector3 objPos = placer != null && placer.PlacedObject != null
                ? placer.PlacedObject.position
                : headPos + Vector3.forward * 0.7f;

            Vector3 toUser = headPos - objPos; toUser.y = 0f;
            if (toUser.sqrMagnitude < 0.0001f) toUser = Vector3.back;
            toUser.Normalize();

            Vector3 viewDir = -toUser;                                  // напрямок погляду користувача
            Vector3 right = Vector3.Cross(Vector3.up, viewDir).normalized; // праворуч з погляду користувача

            Vector3 pos = objPos + right * offsetFromObject.x
                                 + Vector3.up * offsetFromObject.y
                                 + toUser * offsetFromObject.z;

            // World Space Canvas читається, коли його forward дивиться ВІД користувача
            Vector3 lookDir = pos - headPos; lookDir.y = 0f;
            if (lookDir.sqrMagnitude < 0.0001f) lookDir = viewDir;
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(lookDir.normalized, Vector3.up));
        }

        private void Fail(string message)
        {
            State = AnchorState.Failed;
            Debug.LogError("[Anchor] " + message);
            SetStatus($"<color=#FF5555><b>Помилка якоря</b></color>\n<size=70%>{message}</size>");
            if (_anchor != null) { Destroy(_anchor); _anchor = null; }
        }

        private void SetStatus(string text)
        {
            if (anchorStatusText != null) anchorStatusText.text = text;
        }
    }
}
