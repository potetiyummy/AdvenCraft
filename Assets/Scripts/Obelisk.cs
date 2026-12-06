using UnityEngine;

// 星の庭の頂にある塔。星のかけらを全部集めて触れるとステージクリア
public class Obelisk : MonoBehaviour
{
    bool cleared;

    void OnTriggerEnter(Collider other)
    {
        if (cleared || !other.GetComponent<PlayerController>()) return;
        var gm = GameManager.Instance;
        if (gm.stars >= gm.starTotal)
        {
            cleared = true;
            GameManager.Flash = 1f;
            gm.Say("星が目覚めた… 星の庭クリア! (つづく)");
        }
        else gm.Say($"星のかけらが足りない… あと {gm.starTotal - gm.stars} 個");
    }
}
