using Meta.XR.MRUtilityKit;
using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace VRLab.MixedReality
{
    /// <summary>
    /// Зчитує семантичні площини приміщення через Meta Scene API (MR Utility Kit):
    /// підлога (FLOOR), стіни (WALL_FACE), стіл (TABLE) тощо.
    /// Може підсвічувати знайдені площини напівпрозорими кольоровими прямокутниками.
    /// Потрібен об'єкт MRUK у сцені (Building Block "MR Utility Kit").
    /// </summary>
    public class SceneSurfaceReader : MonoBehaviour
    {
        [Header("Візуалізація площин")]
        [SerializeField] private bool showDebugPlanes = true;
        [Tooltip("Необов'язково. Якщо порожньо — використовується Sprites/Default")]
        [SerializeField] private Material planeMaterial;
        [SerializeField] private Color floorColor = new Color(0.2f, 0.6f, 1f, 0.25f);
        [SerializeField] private Color wallColor = new Color(1f, 1f, 1f, 0.12f);
        [SerializeField] private Color tableColor = new Color(0.2f, 1f, 0.3f, 0.35f);
        [SerializeField] private Color otherColor = new Color(1f, 0.8f, 0.2f, 0.2f);

        [Header("Фізика реальних поверхонь")]
        [Tooltip("Створювати колайдери для поверхонь кімнати, щоб об'єкти не провалювались")]
        [SerializeField] private bool createColliders = true;
        [SerializeField] private bool collideWithWalls = true;
        [Tooltip("Товщина колайдера площини «углиб» поверхні, м")]
        [SerializeField] private float colliderThickness = 0.05f;

        [Header("UI (необов'язково)")]
        [SerializeField] private TextMeshProUGUI summaryText;

        public static SceneSurfaceReader Instance { get; private set; }

        public bool IsReady { get; private set; }
        public MRUKRoom Room { get; private set; }
        public MRUKAnchor Floor { get; private set; }
        public MRUKAnchor Ceiling { get; private set; }
        public readonly List<MRUKAnchor> Walls = new List<MRUKAnchor>();
        public readonly List<MRUKAnchor> Tables = new List<MRUKAnchor>();

        /// <summary>Викликається, коли сцену зчитано (або одразу, якщо вже зчитана).</summary>
        public event Action<SceneSurfaceReader> OnSceneReady;

        private readonly List<GameObject> _debugPlanes = new List<GameObject>();
        private readonly List<GameObject> _colliders = new List<GameObject>();

        private void Awake() => Instance = this;

        private void Start()
        {
            if (MRUK.Instance == null)
            {
                Debug.LogError("[Scene] У сцені немає MRUK. Додайте Building Block «MR Utility Kit».");
                SetSummary("<color=#FF5555>MRUK не знайдено</color>");
                return;
            }
            SetSummary("Зчитування кімнати…");
            // Якщо сцена вже завантажена — колбек спрацює одразу
            MRUK.Instance.RegisterSceneLoadedCallback(OnSceneLoaded);
        }

        private void OnSceneLoaded()
        {
            Room = MRUK.Instance.GetCurrentRoom();
            if (Room == null)
            {
                Debug.LogWarning("[Scene] Кімнату не знайдено. На шоломі виконайте Space Setup, у симуляторі — оберіть синтетичну кімнату.");
                SetSummary("<color=#FF5555>Кімнату не знайдено</color>");
                return;
            }

            Walls.Clear();
            Tables.Clear();
            Floor = null;
            Ceiling = null;
            ClearDebugPlanes();

            int other = 0;
            foreach (MRUKAnchor anchor in Room.Anchors)
            {
                MRUKAnchor.SceneLabels label = anchor.Label;

                if (Has(label, MRUKAnchor.SceneLabels.FLOOR)) Floor = anchor;
                else if (Has(label, MRUKAnchor.SceneLabels.CEILING)) Ceiling = anchor;
                else if (Has(label, MRUKAnchor.SceneLabels.WALL_FACE)) Walls.Add(anchor);
                else if (Has(label, MRUKAnchor.SceneLabels.TABLE)) Tables.Add(anchor);
                else other++;

                if (createColliders && !Has(label, MRUKAnchor.SceneLabels.CEILING)
                    && (collideWithWalls || !Has(label, MRUKAnchor.SceneLabels.WALL_FACE)))
                    CreateSurfaceCollider(anchor);

                if (showDebugPlanes && anchor.PlaneRect.HasValue && !Has(label, MRUKAnchor.SceneLabels.CEILING))
                    CreateDebugPlane(anchor, ColorFor(label));
            }

            // Звіт у консоль і на панель
            var sb = new StringBuilder();
            sb.AppendLine($"<b>Кімната:</b> {Room.name}");
            sb.AppendLine($"Підлога: {(Floor != null ? "<color=#40DD60>так</color>" : "<color=#FF5555>ні</color>")}");
            sb.AppendLine($"Стін: <b>{Walls.Count}</b>");
            sb.AppendLine($"Столів: <b>{Tables.Count}</b>");
            foreach (var t in Tables)
            {
                if (t.PlaneRect.HasValue)
                {
                    Vector2 s = t.PlaneRect.Value.size;
                    sb.AppendLine($"  • {s.x:F2} × {s.y:F2} м, висота {t.transform.position.y:F2} м");
                }
            }
            sb.Append($"Інших об'єктів: {other}");
            SetSummary(sb.ToString());
            Debug.Log("[Scene] " + sb.ToString().Replace("<b>", "").Replace("</b>", ""));

            IsReady = true;
            OnSceneReady?.Invoke(this);
        }

        // ------------------------------------------------------------------ публічне

        public void SetDebugPlanesVisible(bool visible)
        {
            showDebugPlanes = visible;
            foreach (var go in _debugPlanes)
                if (go != null) go.SetActive(visible);
        }

        public void ToggleDebugPlanes() => SetDebugPlanesVisible(!showDebugPlanes);

        /// <summary>Найближчий до точки стіл (або null).</summary>
        public MRUKAnchor GetNearestTable(Vector3 point)
        {
            MRUKAnchor best = null;
            float bestDist = float.MaxValue;
            foreach (var t in Tables)
            {
                Vector3 d = t.transform.position - point;
                d.y = 0f;
                float dist = d.sqrMagnitude;
                if (dist < bestDist) { bestDist = dist; best = t; }
            }
            return best;
        }

        // ------------------------------------------------------------------ внутрішнє

        private static bool Has(MRUKAnchor.SceneLabels label, MRUKAnchor.SceneLabels flag) => (label & flag) != 0;

        private Color ColorFor(MRUKAnchor.SceneLabels label)
        {
            if (Has(label, MRUKAnchor.SceneLabels.FLOOR)) return floorColor;
            if (Has(label, MRUKAnchor.SceneLabels.WALL_FACE)) return wallColor;
            if (Has(label, MRUKAnchor.SceneLabels.TABLE)) return tableColor;
            return otherColor;
        }

        private void CreateDebugPlane(MRUKAnchor anchor, Color color)
        {
            Rect rect = anchor.PlaneRect.Value;

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "DebugPlane_" + anchor.Label;
            Destroy(quad.GetComponent<Collider>()); // щоб не заважав променям / poke

            // Площина якоря лежить у його локальній XY, нормаль — локальна +Z
            quad.transform.SetParent(anchor.transform, false);
            quad.transform.localPosition = new Vector3(rect.center.x, rect.center.y, 0.002f);
            quad.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // лицьова сторона Quad — у бік нормалі
            quad.transform.localScale = new Vector3(rect.width, rect.height, 1f);

            var renderer = quad.GetComponent<Renderer>();
            Material mat = planeMaterial != null ? new Material(planeMaterial) : new Material(Shader.Find("Sprites/Default"));
            mat.color = color;
            renderer.material = mat;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _debugPlanes.Add(quad);
        }

        /// <summary>
        /// Невидимий колайдер для реальної поверхні.
        /// Площина (стільниця, підлога, стіна): тонкий бокс «углиб» поверхні.
        /// Лише об'єм (напр. шафа): бокс розміром з об'єм.
        /// </summary>
        private void CreateSurfaceCollider(MRUKAnchor anchor)
        {
            var go = new GameObject("RealCollider_" + anchor.Label);
            go.transform.SetParent(anchor.transform, false);
            var box = go.AddComponent<BoxCollider>();

            if (anchor.PlaneRect.HasValue)
            {
                Rect r = anchor.PlaneRect.Value;
                // Площина — у локальній XY якоря, нормаль +Z; бокс іде в -Z (всередину поверхні)
                box.center = new Vector3(r.center.x, r.center.y, -colliderThickness * 0.5f);
                box.size = new Vector3(r.width, r.height, colliderThickness);
            }
            else if (anchor.VolumeBounds.HasValue)
            {
                Bounds b = anchor.VolumeBounds.Value;
                box.center = b.center;
                box.size = b.size;
            }
            else
            {
                Destroy(go);
                return;
            }
            _colliders.Add(go);
        }

        private void ClearDebugPlanes()
        {
            foreach (var go in _debugPlanes)
                if (go != null) Destroy(go);
            _debugPlanes.Clear();
            foreach (var go in _colliders)
                if (go != null) Destroy(go);
            _colliders.Clear();
        }

        private void SetSummary(string text)
        {
            if (summaryText != null) summaryText.text = text;
        }
    }
}