
using UnityEngine;

public class SlotTarget : MonoBehaviour
{
    [SerializeField] private Transform snapPoint;

    public Transform SnapPoint =>
        snapPoint != null ? snapPoint : transform;
}