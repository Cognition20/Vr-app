using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRBaseInteractable))]
public class InfoCardTarget : MonoBehaviour
{
    [SerializeField] string title = "DDR4 RAM";
    [SerializeField, TextArea(2, 5)] string description = "16 √¡, 3200 Ã√ˆ";
    [SerializeField] bool showOnSelect = true;

    XRBaseInteractable interactable;

    void Awake()
    {
        interactable = GetComponent<XRBaseInteractable>();
        interactable.hoverEntered.AddListener(OnHoverIn);
        interactable.hoverExited.AddListener(OnHoverOut);
        if (showOnSelect)
        {
            interactable.selectEntered.AddListener(OnSelectIn);
            interactable.selectExited.AddListener(OnSelectOut);
        }
    }

    void OnDestroy()
    {
        interactable.hoverEntered.RemoveListener(OnHoverIn);
        interactable.hoverExited.RemoveListener(OnHoverOut);
        interactable.selectEntered.RemoveListener(OnSelectIn);
        interactable.selectExited.RemoveListener(OnSelectOut);
    }

    void OnHoverIn(HoverEnterEventArgs _) => Show();
    void OnHoverOut(HoverExitEventArgs _) { if (!interactable.isSelected) Hide(); }
    void OnSelectIn(SelectEnterEventArgs _) => Show();
    void OnSelectOut(SelectExitEventArgs _) => Hide();

    void Show() => InfoCard.Instance?.Show(transform, title, description);
    void Hide() => InfoCard.Instance?.Hide(transform);
}