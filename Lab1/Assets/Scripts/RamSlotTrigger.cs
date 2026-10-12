using UnityEngine;

public class RamSlotTrigger : MonoBehaviour
{
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("RAM"))
        {
            Debug.Log("RAM потрапила в слот!");
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("RAM"))
        {
            Debug.Log("RAM вийнято зі слота.");
        }
    }
}
