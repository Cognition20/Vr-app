
using UnityEngine;

public class InteractionController : MonoBehaviour
{
    [Header("Interaction")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float interactionDistance = 5f;
    [SerializeField] private float holdDistance = 1.5f;

    private GameObject heldObject;
    private Collider heldCollider;
    private Rigidbody heldRigidbody;

    private Transform originalParent;
    private Vector3 originalPosition;
    private Quaternion originalRotation;

    private bool originalKinematic;

    private void Awake()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }
    }

    private void Update()
    {
        if (playerCamera == null)
        {
            return;
        }

        if (heldObject != null)
        {
            MoveHeldObject();
        }

        if (Input.GetMouseButtonDown(0))
        {
            HandleClick();
        }
    }

    private void HandleClick()
    {
        Ray ray = playerCamera.ViewportPointToRay(
            new Vector3(0.5f, 0.5f, 0f)
        );

        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                interactionDistance,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide))
        {
            if (heldObject != null)
            {
                ReturnObject();
            }

            return;
        }

        // якщо тримаЇмо RAM, перев≥р€Їмо,
        // чи натиснули на правильний слот.
        if (heldObject != null)
        {
            SlotTarget slot = hit.collider.GetComponentInParent<SlotTarget>();

            if (slot != null)
            {
                PlaceObject(slot);
            }
            else
            {
                ReturnObject();
            }

            return;
        }

        // якщо н≥чого не тримаЇмо, пробуЇмо вз€ти RAM.
        if (hit.collider.CompareTag("RAM"))
        {
            PickUpObject(hit.collider.gameObject);
        }
    }

    private void PickUpObject(GameObject target)
    {
        heldObject = target;

        originalParent = target.transform.parent;
        originalPosition = target.transform.position;
        originalRotation = target.transform.rotation;

        heldCollider = target.GetComponent<Collider>();
        heldRigidbody = target.GetComponent<Rigidbody>();

        if (heldRigidbody != null)
        {
            originalKinematic = heldRigidbody.isKinematic;
            heldRigidbody.isKinematic = true;
            heldRigidbody.useGravity = false;
        }

        if (heldCollider != null)
        {
            heldCollider.enabled = false;
        }

        Debug.Log("RAM вз€то. Ќаведи курсор на слот ≥ натисни Ћ ћ.");
    }

    private void MoveHeldObject()
    {
        Transform cameraTransform = playerCamera.transform;

        heldObject.transform.position =
            cameraTransform.position +
            cameraTransform.forward * holdDistance;

        heldObject.transform.rotation =
            cameraTransform.rotation;
    }

    private void PlaceObject(SlotTarget slot)
    {
        Transform point = slot.SnapPoint;

        heldObject.transform.SetParent(null);
        heldObject.transform.SetPositionAndRotation(
            point.position,
            point.rotation
        );

        if (heldCollider != null)
        {
            heldCollider.enabled = true;
        }

        if (heldRigidbody != null)
        {
            heldRigidbody.useGravity = false;
            heldRigidbody.isKinematic = true;
        }

        Debug.Log("RAM усп≥шно встановлено у слот!");

        ClearHeldObject();
    }

    private void ReturnObject()
    {
        heldObject.transform.SetParent(originalParent);

        heldObject.transform.SetPositionAndRotation(
            originalPosition,
            originalRotation
        );

        if (heldCollider != null)
        {
            heldCollider.enabled = true;
        }

        if (heldRigidbody != null)
        {
            heldRigidbody.isKinematic = originalKinematic;
            heldRigidbody.useGravity = true;
        }

        Debug.Log("RAM повернуто на початкове м≥сце.");

        ClearHeldObject();
    }

    private void ClearHeldObject()
    {
        heldObject = null;
        heldCollider = null;
        heldRigidbody = null;
        originalParent = null;
    }
}