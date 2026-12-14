using Oculus.Interaction;
using UnityEngine;

public class RamSocket : MonoBehaviour
{
    [SerializeField] private float height = 0.025f;
    [SerializeField] private float rotationY = 0f;

    private Renderer rend;
    private Color defaultColor;
    private Rigidbody installed;
    private Grabbable installedGrab;

    private void Start()
    {
        rend = GetComponent<Renderer>();
        defaultColor = rend.material.color;
    }

    private void OnTriggerStay(Collider other)
    {
        if (installed != null) return;

        var rb = other.attachedRigidbody;
        if (rb == null || !rb.CompareTag("RAM")) return;
        if (rb.constraints == RigidbodyConstraints.FreezeAll) return;

        var grab = rb.GetComponent<Grabbable>();
        if (grab.SelectingPointsCount > 0)
        {
            rend.material.color = Color.yellow;
            return;
        }

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.constraints = RigidbodyConstraints.FreezeAll;

        installed = rb;
        installedGrab = grab;
        IgnoreBoard(true);
        Follow();
        rend.material.color = Color.green;
    }

    private void LateUpdate()
    {
        if (installed == null) return;

        if (installedGrab.SelectingPointsCount > 0) // планку вит€гнули
        {
            installed.constraints = RigidbodyConstraints.None;
            IgnoreBoard(false);
            installed = null;
            rend.material.color = defaultColor;
            return;
        }

        Follow(); // рухаЇмось разом ≥з платою
    }

    private void Follow()
    {
        installed.transform.SetPositionAndRotation(
            transform.position + transform.up * height,
            transform.rotation * Quaternion.Euler(0, rotationY, 0));
    }

    // щоб планка не штовхала плату
    private void IgnoreBoard(bool ignore)
    {
        foreach (var ram in installed.GetComponentsInChildren<Collider>())
            foreach (var board in transform.root.GetComponentsInChildren<Collider>())
                if (!board.isTrigger)
                    Physics.IgnoreCollision(ram, board, ignore);
    }

    private void OnTriggerExit(Collider other)
    {
        if (installed == null) rend.material.color = defaultColor;
    }
}