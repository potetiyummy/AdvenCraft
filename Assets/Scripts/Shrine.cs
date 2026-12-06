using UnityEngine;

// 中央の遺跡。全クリスタルを集めて触れるとクリア
public class Shrine : MonoBehaviour
{
    public Light glow;
    bool cleared;

    void Update()
    {
        var gm = GameManager.Instance;
        if (glow && gm) glow.intensity = Mathf.Lerp(0.5f, 6f, gm.total == 0 ? 0 : (float)gm.collected / gm.total);
    }

    void OnTriggerEnter(Collider other)
    {
        if (cleared || !other.GetComponent<PlayerController>()) return;
        var gm = GameManager.Instance;
        if (gm.collected >= gm.total) { cleared = true; gm.Say("クリア! 遺跡が目覚めた。おめでとう!"); }
        else gm.Say($"まだ足りない… あと {gm.total - gm.collected} 個");
    }
}
