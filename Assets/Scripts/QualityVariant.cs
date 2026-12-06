using UnityEngine;

// 品質3のときだけ「リアル版」の見た目に切り替える(1・2は「シンプル版」)
public class QualityVariant : MonoBehaviour
{
    public GameObject simple, real;

    void OnEnable() { QualityManager.Changed += Apply; Apply(QualityManager.Level); }
    void OnDisable() { QualityManager.Changed -= Apply; }

    void Apply(int level)
    {
        if (simple) simple.SetActive(level < 3);
        if (real) real.SetActive(level >= 3);
    }
}
