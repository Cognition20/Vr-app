using System;
using UnityEngine;

namespace VRLab.MixedReality
{
    /// <summary>
    /// Вмикає режим Passthrough (змішана реальність):
    /// - ховає віртуальні об'єкти, які в MR не потрібні (кімната, віртуальний стіл)
    /// - OVRManager.isInsightPassthroughEnabled = true
    /// - вмикає OVRPassthroughLayer
    /// - камера CenterEye очищує фон прозорим кольором (0,0,0,0), щоб крізь
    ///   «порожні» пікселі було видно реальне оточення
    /// Кожен крок виконується окремо: помилка в одному не зупиняє інші.
    /// </summary>
    public class PassthroughController : MonoBehaviour
    {
        [Header("Посилання (знаходяться автоматично, якщо порожні)")]
        [SerializeField] private OVRManager ovrManager;
        [SerializeField] private OVRPassthroughLayer passthroughLayer;
        [SerializeField] private Camera centerEyeCamera;

        [Header("Налаштування")]
        [SerializeField] private bool enableOnStart = true;
        [Range(0f, 1f)]
        [SerializeField] private float passthroughOpacity = 1f;

        [Tooltip("Віртуальні об'єкти, які ховаються в MR-режимі (Room, WorkBench тощо)")]
        [SerializeField] private GameObject[] hideInMixedReality;

        public bool IsEnabled { get; private set; }

        private CameraClearFlags _originalClearFlags;
        private Color _originalBackground;
        private bool _cameraSaved;

        private void Awake()
        {
            Debug.Log("[MR] PassthroughController: Awake");

            Step("пошук OVRManager", () =>
            {
                if (ovrManager == null) ovrManager = OVRManager.instance;
                if (ovrManager == null) ovrManager = FindFirstObjectByType<OVRManager>();
                if (ovrManager == null) Debug.LogWarning("[MR] OVRManager не знайдено");
            });

            Step("пошук камери", () =>
            {
                if (centerEyeCamera == null)
                {
                    var rig = FindFirstObjectByType<OVRCameraRig>();
                    if (rig != null && rig.centerEyeAnchor != null)
                        centerEyeCamera = rig.centerEyeAnchor.GetComponent<Camera>();
                    if (centerEyeCamera == null) centerEyeCamera = Camera.main;
                }
                if (centerEyeCamera != null)
                {
                    _originalClearFlags = centerEyeCamera.clearFlags;
                    _originalBackground = centerEyeCamera.backgroundColor;
                    _cameraSaved = true;
                }
            });

            Step("пошук OVRPassthroughLayer", () =>
            {
                if (passthroughLayer == null) passthroughLayer = FindFirstObjectByType<OVRPassthroughLayer>();
                if (passthroughLayer == null && ovrManager != null)
                {
                    passthroughLayer = ovrManager.gameObject.AddComponent<OVRPassthroughLayer>();
                    Debug.Log("[MR] OVRPassthroughLayer додано автоматично");
                }
                if (passthroughLayer != null) TrySetUnderlay(passthroughLayer);
            });
        }

        private void Start()
        {
            Debug.Log("[MR] PassthroughController: Start");
            SetPassthrough(enableOnStart);
        }

        public void Toggle() => SetPassthrough(!IsEnabled);

        public void SetPassthrough(bool enable)
        {
            IsEnabled = enable;

            // 1. Спершу ховаємо/показуємо віртуальні об'єкти — це не залежить від SDK
            Step("приховування об'єктів", () =>
            {
                if (hideInMixedReality == null || hideInMixedReality.Length == 0)
                {
                    Debug.LogWarning("[MR] Список Hide In Mixed Reality порожній");
                    return;
                }
                foreach (var go in hideInMixedReality)
                {
                    if (go == null) continue;
                    go.SetActive(!enable);
                    Debug.Log($"[MR] {(enable ? "Сховано" : "Показано")}: {go.name}");
                }
            });

            // 2. Passthrough у OVRManager
            Step("OVRManager.isInsightPassthroughEnabled", () =>
            {
                if (ovrManager != null) ovrManager.isInsightPassthroughEnabled = enable;
            });

            // 3. Шар passthrough
            Step("OVRPassthroughLayer", () =>
            {
                if (passthroughLayer == null) return;
                passthroughLayer.enabled = enable;
                passthroughLayer.textureOpacity = passthroughOpacity;
            });

            // 4. Прозорий фон камери
            Step("фон камери", () =>
            {
                if (centerEyeCamera == null) return;
                if (enable)
                {
                    centerEyeCamera.clearFlags = CameraClearFlags.SolidColor;
                    centerEyeCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
                }
                else if (_cameraSaved)
                {
                    centerEyeCamera.clearFlags = _originalClearFlags;
                    centerEyeCamera.backgroundColor = _originalBackground;
                }
            });

            Debug.Log($"[MR] Passthrough {(enable ? "увімкнено" : "вимкнено")}");
        }

        /// <summary>Виконати крок; при помилці — записати в Console і йти далі.</summary>
        private static void Step(string name, Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                Debug.LogError($"[MR] Помилка на кроці «{name}»: {e.GetType().Name}: {e.Message}\n{e.StackTrace}");
            }
        }

        /// <summary>
        /// У старих версіях Meta XR SDK шар має поле overlayType (Overlay/Underlay).
        /// У нових його прибрали — там passthrough і так малюється під сценою,
        /// а прозорість задає альфа-канал камери. Тому поле ставимо лише якщо воно є.
        /// </summary>
        private static void TrySetUnderlay(OVRPassthroughLayer layer)
        {
            var type = typeof(OVRPassthroughLayer);
            var field = type.GetField("overlayType");
            var prop = field == null ? type.GetProperty("overlayType") : null;

            if (field != null)
                field.SetValue(layer, Enum.Parse(field.FieldType, "Underlay", true));
            else if (prop != null && prop.CanWrite)
                prop.SetValue(layer, Enum.Parse(prop.PropertyType, "Underlay", true));
            // інакше — нова версія SDK, нічого робити не треба
        }
    }
}