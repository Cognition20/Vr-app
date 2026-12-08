
using UnityEngine;

public class WorkbenchInteraction : MonoBehaviour
{
    [Header("Objects")]
    [SerializeField] private Renderer workbenchRenderer;

    [Header("Highlight")]
    [SerializeField] private Color highlightColor = Color.yellow;

    private Material workbenchMaterial;
    private Color originalColor;
    private bool playerInside;

    private void Start()
    {
        if (workbenchRenderer != null)
        {
            workbenchMaterial = workbenchRenderer.material;
            originalColor = workbenchMaterial.color;
        }
    }



    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("Trigger спрацював! Об'єкт: " + other.name);

        if (!other.CompareTag("Player"))
            return;

        playerInside = true;

        if (workbenchMaterial != null)
            workbenchMaterial.color = highlightColor;

        Debug.Log("Гравець увійшов у зону столу!");
    }



    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInside = false;

        if (workbenchMaterial != null)
            workbenchMaterial.color = originalColor;
    }

    private void OnGUI()
    {
        if (!playerInside)
            return;

        GUIStyle style = new GUIStyle(GUI.skin.box);
        style.fontSize = 22;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Color.white;

        GUI.Box(
            new Rect(Screen.width / 2 - 220,
                     Screen.height - 110,
                     440, 60),
            "Ви біля робочого столу!",
            style
        );
    }
}
