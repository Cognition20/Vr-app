using System;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VRLab.MixedReality
{
    /// <summary>
    /// Гарячі клавіші для тестування в Meta XR Simulator / Play Mode без шолома.
    /// Працює і зі старим Input Manager, і з новим Input System.
    /// </summary>
    public class MRDebugKeys : MonoBehaviour
    {
        [SerializeField] private PassthroughController passthrough;
        [SerializeField] private SceneSurfaceReader sceneReader;
        [SerializeField] private TableObjectPlacer tablePlacer;
        [SerializeField] private AnchoredInfoPanel infoPanel;

        [Header("Клавіші")]
        [SerializeField] private KeyCode togglePassthroughKey = KeyCode.F1;
        [SerializeField] private KeyCode toggleDebugPlanesKey = KeyCode.F2;
        [SerializeField] private KeyCode replaceOnTableKey = KeyCode.F3;
        [SerializeField] private KeyCode moveAnchorHereKey = KeyCode.F4;
        [SerializeField] private KeyCode resetAnchorKey = KeyCode.F5;

        private void Start()
        {
            if (passthrough == null) passthrough = FindFirstObjectByType<PassthroughController>();
            if (sceneReader == null) sceneReader = FindFirstObjectByType<SceneSurfaceReader>();
            if (tablePlacer == null) tablePlacer = FindFirstObjectByType<TableObjectPlacer>();
            if (infoPanel == null) infoPanel = FindFirstObjectByType<AnchoredInfoPanel>();

            Debug.Log($"[MR Keys] {togglePassthroughKey} — Passthrough, {toggleDebugPlanesKey} — площини, " +
                      $"{replaceOnTableKey} — переставити на стіл, {moveAnchorHereKey} — якір перед собою, " +
                      $"{resetAnchorKey} — скинути якір");
        }

        private void Update()
        {
            if (Down(togglePassthroughKey) && passthrough != null) passthrough.Toggle();
            if (Down(toggleDebugPlanesKey) && sceneReader != null) sceneReader.ToggleDebugPlanes();
            if (Down(replaceOnTableKey) && tablePlacer != null && sceneReader != null && sceneReader.IsReady) tablePlacer.Place();
            if (Down(moveAnchorHereKey) && infoPanel != null) infoPanel.MoveInFrontOfUserAndSave();
            if (Down(resetAnchorKey) && infoPanel != null) infoPanel.ResetAnchor();
        }

        private static bool Down(KeyCode code)
        {
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && Enum.TryParse(code.ToString(), out Key key) && key != Key.None
                && kb[key].wasPressedThisFrame)
                return true;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(code)) return true;
#endif
            return false;
        }
    }
}
