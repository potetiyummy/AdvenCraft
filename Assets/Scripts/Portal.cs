using UnityEngine;

// 光の門。入ると島 ⇔ 星の庭 を行き来する
public class Portal : MonoBehaviour
{
    public Vector3 target;
    public float yaw;
    public bool toGarden;
    static float savedHour = 9f;

    void OnTriggerEnter(Collider other)
    {
        var pc = other.GetComponent<PlayerController>();
        if (!pc) return;
        var gm = GameManager.Instance;
        if (toGarden)
        {
            savedHour = DayNightCycle.Hour;
            DayNightCycle.Hour = 22.5f;       // 星の庭は夜
            DayNightCycle.Locked = true;
            gm.inGarden = true;
            gm.Say("星の庭 — 光る足場をたどって、頂の星の塔を目指そう");
        }
        else
        {
            DayNightCycle.Locked = false;
            DayNightCycle.Hour = savedHour;
            gm.inGarden = false;
            gm.Say("島へ戻ってきた");
        }
        GameManager.Flash = 1f;
        pc.Teleport(target, yaw);
    }
}
