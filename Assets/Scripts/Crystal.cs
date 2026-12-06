using UnityEngine;

// 回転・上下に浮くクリスタル。触れると収集(star=trueなら星の庭の「星のかけら」)
public class Crystal : MonoBehaviour
{
    public bool star;
    Vector3 basePos;

    void Start() { basePos = transform.position; }

    void Update()
    {
        transform.Rotate(0, 90f * Time.deltaTime, 0, Space.World);
        transform.position = basePos + Vector3.up * Mathf.Sin(Time.time * 2f + basePos.x) * 0.2f;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.GetComponent<PlayerController>()) return;
        if (star) GameManager.Instance.CollectStar(); else GameManager.Instance.Collect();
        Destroy(gameObject);
    }
}
