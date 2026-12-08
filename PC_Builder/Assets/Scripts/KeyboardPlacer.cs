using UnityEngine;

public class KeyboardPlacer : MonoBehaviour
{
    [SerializeField] float distance = 0.6f;
    [SerializeField] float heightOffset = -0.35f;
    [SerializeField] float tiltX = 25f;

    void OnEnable() => Place();

    void Place()
    {
        var cam = Camera.main;
        if (cam == null) return;

        Vector3 fwd = cam.transform.forward; fwd.y = 0f; fwd.Normalize();
        transform.position = cam.transform.position + fwd * distance + Vector3.up * heightOffset;
        transform.rotation = Quaternion.LookRotation(fwd, Vector3.up) * Quaternion.Euler(tiltX, 0f, 0f);
    }
}