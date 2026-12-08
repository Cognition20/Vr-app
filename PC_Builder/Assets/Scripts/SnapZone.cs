using UnityEngine;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRSocketInteractor))]
public class SnapZone : MonoBehaviour
{
    [Header("Фільтр")]
    [Tooltip("Якщо порожньо, приймається будь-який предмет")]
    [SerializeField] string requiredTag = "";

    [Header("Поведінка")]
    [Tooltip("Заблокувати предмет після встановлення")]
    [SerializeField] bool lockOnSnap = false;
    [SerializeField] bool makeKinematicOnSnap = true;

    [Header("Події")]
    public UnityEvent<GameObject> onSnapped;
    public UnityEvent<GameObject> onReleased;

    XRSocketInteractor socket;
    Rigidbody snappedRb;
    bool wasKinematic;

    void Awake()
    {
        socket = GetComponent<XRSocketInteractor>();
        socket.selectEntered.AddListener(OnSnap);
        socket.selectExited.AddListener(OnRelease);
    }

    void OnDestroy()
    {
        socket.selectEntered.RemoveListener(OnSnap);
        socket.selectExited.RemoveListener(OnRelease);
    }

    // Фільтр: чи може зона прийняти цей предмет
    // (працює, якщо socket.hoverFilters/selectFilters не використовуються;
    // для XRI 3.x краще реалізувати IXRSelectFilter)
    void OnSnap(SelectEnterEventArgs args)
    {
        var obj = args.interactableObject.transform.gameObject;

        if (!string.IsNullOrEmpty(requiredTag) && !obj.CompareTag(requiredTag))
        {
            // Невідповідний предмет: одразу відпускаємо
            socket.interactionManager.CancelInteractorSelection(
                (IXRSelectInteractor)socket);
            return;
        }

        if (obj.TryGetComponent(out snappedRb) && makeKinematicOnSnap)
        {
            wasKinematic = snappedRb.isKinematic;
            snappedRb.isKinematic = true;
        }

        if (lockOnSnap && args.interactableObject is XRGrabInteractable grab)
            grab.enabled = false; // предмет більше не можна взяти

        onSnapped?.Invoke(obj);
    }

    void OnRelease(SelectExitEventArgs args)
    {
        var obj = args.interactableObject.transform.gameObject;

        if (snappedRb != null && makeKinematicOnSnap)
            snappedRb.isKinematic = wasKinematic;

        snappedRb = null;
        onReleased?.Invoke(obj);
    }

    /// <summary>Розблокувати предмет (якщо lockOnSnap = true).</summary>
    public void Unlock()
    {
        if (socket.firstInteractableSelected is XRGrabInteractable grab)
            grab.enabled = true;
    }
}