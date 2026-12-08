using UnityEngine;
using UnityEngine.InputSystem;

public class SpatialMenu : MonoBehaviour
{
    [SerializeField] GameObject panel;   // Canvas
    [SerializeField] float distance = 0.7f;
    [SerializeField] float heightOffset = -0.1f;

    InputAction toggleAction;

    void Awake()
    {
        toggleAction = new InputAction("ToggleMenu", InputActionType.Button);
        toggleAction.AddBinding("<XRController>{LeftHand}/menuButton");
        toggleAction.AddBinding("<MetaQuestTouchProController>{LeftHand}/menu");
        toggleAction.AddBinding("<Keyboard>/m");
        toggleAction.performed += _ => Toggle();
    }

    void OnEnable() => toggleAction.Enable();
    void OnDisable() => toggleAction.Disable();

    void Start() => panel.SetActive(false);

    public void Toggle()
    {
        Debug.Log("Toggle called");

        if (panel.activeSelf) { panel.SetActive(false); return; }

        var cam = Camera.main;
        if (cam == null)
        {
            Debug.LogError("Немає камери з тегом MainCamera");
            return;
        }

        Vector3 fwd = cam.transform.forward; fwd.y = 0f; fwd.Normalize();
        panel.transform.position = cam.transform.position + fwd * distance + Vector3.up * heightOffset;
        panel.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
        panel.SetActive(true);
    }
}