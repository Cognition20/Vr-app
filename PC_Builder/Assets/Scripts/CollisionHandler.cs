
using UnityEngine;

public class CollisionHandler : MonoBehaviour
{
    private void OnCollisionEnter(Collision collision)
    {
        Debug.Log(
            gameObject.name + " зіткнувся з " +
            collision.gameObject.name
        );
    }
}

