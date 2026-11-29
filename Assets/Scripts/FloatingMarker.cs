using UnityEngine;

public class FloatingMarker : MonoBehaviour
{
    public float bobHeight = 0.2f;
    public float bobSpeed;

    private Vector3 startLocalPos;

    void Start()
    {
        startLocalPos = transform.localPosition;
    }

    void Update()
    {
        transform.localPosition = startLocalPos + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }
}