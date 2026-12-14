using UnityEngine;

/// <summary>血珠脈動（大小呼吸），讓血珠生動。</summary>
public class BloodOrbVisual : MonoBehaviour
{
    [SerializeField] float pulseAmount = 0.15f;
    [SerializeField] float pulseSpeed = 4f;

    Vector3 baseScale;
    float seed;

    void Awake()
    {
        baseScale = transform.localScale;
        seed = Random.value * 10f;
    }

    void Update()
    {
        float pulse = 1f + Mathf.Sin((Time.time + seed) * pulseSpeed) * pulseAmount;
        transform.localScale = baseScale * pulse;
    }
}