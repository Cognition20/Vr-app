using UnityEngine;

public class CollisionDetector : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        Debug.Log(
            $"{gameObject.name} зіткнувся з {collision.gameObject.name}"
        );
    }
}
