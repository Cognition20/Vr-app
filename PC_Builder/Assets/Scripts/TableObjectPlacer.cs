using Meta.XR.MRUtilityKit;
using System;
using UnityEngine;

namespace VRLab.MixedReality
{
    /// <summary>
    /// Ставить цифровий 3D-об'єкт на поверхню реального столу, знайденого Scene API.
    /// - вибирає найближчий до користувача стіл
    /// - ставить об'єкт у центр стільниці нижньою гранню на поверхню
    /// - повертає об'єкт «обличчям» до користувача
    /// - прив'язує об'єкт до якоря столу (рухається разом із корекцією трекінгу)
    /// - додає невидимий колайдер стільниці, щоб фізичні об'єкти не провалювались
    /// </summary>
    public class TableObjectPlacer : MonoBehaviour
    {
        [Header("Що ставимо")]
        [Tooltip("Об'єкт зі сцени (напр. група MotherBoard + RAM)")]
        [SerializeField] private Transform objectToPlace;
        [Tooltip("Або префаб — буде створено, якщо Object To Place порожній")]
        [SerializeField] private GameObject prefab;

        [Header("Розміщення")]
        [SerializeField] private SceneSurfaceReader sceneReader;
        [SerializeField] private bool parentToTableAnchor = true;
        [Tooltip("Не потрібно, якщо в SceneSurfaceReader увімкнено Create Colliders")]
        [SerializeField] private bool createTableCollider = false;
        [Tooltip("Підйом над поверхнею, м (щоб не «втопити» об'єкт)")]
        [SerializeField] private float surfaceOffset = 0.003f;
        [Tooltip("Додатковий поворот навколо вертикалі, град (якщо модель дивиться не туди)")]
        [SerializeField] private float yawOffset = 0f;

        [Header("Якщо столу немає")]
        [SerializeField] private float fallbackHeight = 0.8f;
        [SerializeField] private float fallbackDistance = 0.6f;

        public Transform PlacedObject => objectToPlace;
        public MRUKAnchor TableAnchor { get; private set; }
        public bool IsPlaced { get; private set; }

        /// <summary>(об'єкт, якір столу або null для запасного розміщення)</summary>
        public event Action<Transform, MRUKAnchor> OnPlaced;

        private GameObject _tableCollider;

        private void Start()
        {
            if (objectToPlace == null && prefab != null)
                objectToPlace = Instantiate(prefab).transform;

            if (objectToPlace == null)
            {
                Debug.LogError("[Table] Не вказано Object To Place або Prefab");
                return;
            }

            if (sceneReader == null) sceneReader = FindFirstObjectByType<SceneSurfaceReader>();
            if (sceneReader == null)
            {
                Debug.LogError("[Table] Немає SceneSurfaceReader у сцені");
                return;
            }

            if (sceneReader.IsReady) Place();
            else sceneReader.OnSceneReady += _ => Place();
        }

        /// <summary>Поставити (або переставити) об'єкт на найближчий стіл.</summary>
        public void Place()
        {
            Transform head = MRUtils.GetHead();
            Vector3 headPos = head != null ? head.position : Vector3.zero;

            TableAnchor = sceneReader.GetNearestTable(headPos);

            // Від'єднуємо від попереднього якоря перед переміщенням
            objectToPlace.SetParent(null, true);

            Vector3 surfacePoint;
            if (TableAnchor != null)
            {
                surfacePoint = GetTableTopCenter(TableAnchor);
                if (createTableCollider) CreateTableCollider(TableAnchor);
            }
            else
            {
                Vector3 fwd = head != null ? Flat(head.forward) : Vector3.forward;
                surfacePoint = new Vector3(headPos.x, 0f, headPos.z) + fwd * fallbackDistance;
                surfacePoint.y = sceneReader.Floor != null ? sceneReader.Floor.transform.position.y + fallbackHeight : fallbackHeight;
                Debug.LogWarning("[Table] Стіл не знайдено — об'єкт розміщено перед користувачем");
            }

            // Повернути до користувача
            Vector3 toUser = Flat(headPos - surfacePoint);
            if (toUser.sqrMagnitude < 0.0001f) toUser = Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(toUser, Vector3.up) * Quaternion.Euler(0f, yawOffset, 0f);

            objectToPlace.SetPositionAndRotation(surfacePoint, rot);

            // Опустити/підняти так, щоб нижня грань моделі лягла на стільницю
            float bottom = GetBottomY(objectToPlace);
            objectToPlace.position += Vector3.up * (surfacePoint.y - bottom + surfaceOffset);

            // Фізика: скинути швидкості, щоб нічого не «полетіло» після телепорту
            foreach (var rb in objectToPlace.GetComponentsInChildren<Rigidbody>())
            {
                if (rb.isKinematic) continue;
#if UNITY_6000_0_OR_NEWER
                rb.linearVelocity = Vector3.zero;
#else
                rb.velocity = Vector3.zero;
#endif
                rb.angularVelocity = Vector3.zero;
            }

            if (parentToTableAnchor && TableAnchor != null)
                objectToPlace.SetParent(TableAnchor.transform, true);

            IsPlaced = true;
            Debug.Log($"[Table] Об'єкт «{objectToPlace.name}» розміщено в {objectToPlace.position:F2}" +
                      (TableAnchor != null ? " на столі" : " (запасне місце)"));
            OnPlaced?.Invoke(objectToPlace, TableAnchor);
        }

        // ------------------------------------------------------------------ геометрія

        /// <summary>Центр верхньої поверхні столу у світових координатах.</summary>
        public static Vector3 GetTableTopCenter(MRUKAnchor table)
        {
            // Стіл має 2D-площину (стільниця) і/або 3D-об'єм
            if (table.PlaneRect.HasValue)
                return table.transform.TransformPoint(table.PlaneRect.Value.center);

            if (table.VolumeBounds.HasValue)
            {
                Bounds b = table.VolumeBounds.Value;
                Vector3 center = table.transform.TransformPoint(b.center);
                float topY = float.MinValue;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = b.center + Vector3.Scale(b.extents,
                        new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    topY = Mathf.Max(topY, table.transform.TransformPoint(corner).y);
                }
                return new Vector3(center.x, topY, center.z);
            }

            return table.transform.position;
        }

        private void CreateTableCollider(MRUKAnchor table)
        {
            if (_tableCollider != null) Destroy(_tableCollider);
            if (!table.PlaneRect.HasValue) return;

            Rect r = table.PlaneRect.Value;
            _tableCollider = new GameObject("RealTableCollider");
            _tableCollider.transform.SetParent(table.transform, false);
            var box = _tableCollider.AddComponent<BoxCollider>();
            // Площина в локальній XY, нормаль +Z — товщина 2 см «углиб» стола
            box.center = new Vector3(r.center.x, r.center.y, -0.01f);
            box.size = new Vector3(r.width, r.height, 0.02f);
        }

        private static float GetBottomY(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return root.position.y;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b.min.y;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.normalized;
        }
    }

    /// <summary>Спільні допоміжні методи для MR-скриптів.</summary>
    public static class MRUtils
    {
        private static Transform _head;

        /// <summary>Трансформ голови користувача (CenterEyeAnchor).</summary>
        public static Transform GetHead()
        {
            if (_head != null) return _head;
            var rig = UnityEngine.Object.FindFirstObjectByType<OVRCameraRig>();
            if (rig != null) _head = rig.centerEyeAnchor;
            else if (Camera.main != null) _head = Camera.main.transform;
            return _head;
        }
    }
}