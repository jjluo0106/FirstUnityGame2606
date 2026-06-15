using UnityEngine;

public class DestroyAfterTime : MonoBehaviour
{
    public float lifetime = 0.3f; // 火焰持續 0.3 秒

    void Start()
    {
        Destroy(gameObject, lifetime);
    }
}