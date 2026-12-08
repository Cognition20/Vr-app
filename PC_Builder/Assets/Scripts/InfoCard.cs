using TMPro;
using UnityEngine;

public class InfoCard : MonoBehaviour
{
    public static InfoCard Instance { get; private set; }

    [SerializeField] GameObject visual;
    [SerializeField] TMP_Text titleText;
    [SerializeField] TMP_Text bodyText;
    [SerializeField] float heightAbove = 0.15f;

    Transform target;

    void Awake()
    {
        Instance = this;
        visual.SetActive(false);
    }

    public void Show(Transform t, string title, string body)
    {
        target = t;
        titleText.text = title;
        bodyText.text = body;
        visual.SetActive(true);
    }

    public void Hide(Transform t)
    {
        if (target != t) return;   // не ховаємо чужу картку
        target = null;
        visual.SetActive(false);
    }

    void LateUpdate()
    {
        if (target == null) return;
        transform.position = target.position + Vector3.up * heightAbove;
        Vector3 dir = transform.position - Camera.main.transform.position;
        if (dir.sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(dir);
    }
}
