using UnityEngine;

// 収集状況・HUD・ポーズメニュー(画質設定)を管理
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public int total;
    public int collected;
    float messageTimer;
    string message = "クリスタルを全部集めて、中央の遺跡へ向かおう";

    void Awake() { Instance = this; messageTimer = 6f; }

    public void Collect()
    {
        collected++;
        Say(collected >= total ? "全て集めた! 遺跡の光に向かおう" : $"クリスタル {collected}/{total}");
    }

    public void Say(string m) { message = m; messageTimer = 4f; }

    void Update() { if (messageTimer > 0) messageTimer -= Time.unscaledDeltaTime; }

    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(20, 16, 400, 36), $"◆ {collected} / {total}", style);
        int h = Mathf.FloorToInt(DayNightCycle.Hour), m = Mathf.FloorToInt((DayNightCycle.Hour - h) * 60f);
        GUI.Label(new Rect(Screen.width - 160, 16, 150, 36), $"{h:00}:{m:00}", style);
        if (messageTimer > 0)
        {
            var c = new GUIStyle(style) { alignment = TextAnchor.UpperCenter };
            GUI.Label(new Rect(0, 60, Screen.width, 40), message, c);
        }
        if (!PlayerController.Paused) { GUI.Label(new Rect(Screen.width / 2 - 4, Screen.height / 2 - 10, 20, 20), "+"); return; }

        // ポーズメニュー
        float w = 420, hgt = 340, x = (Screen.width - w) / 2, y = (Screen.height - hgt) / 2;
        GUI.Box(new Rect(x, y, w, hgt), "");
        var title = new GUIStyle(style) { alignment = TextAnchor.MiddleCenter, fontSize = 26 };
        GUI.Label(new Rect(x, y + 10, w, 40), "メニュー", title);
        var btn = new GUIStyle(GUI.skin.button) { fontSize = 18 };
        GUI.Label(new Rect(x + 20, y + 60, w - 40, 30), "グラフィック品質 (キー 1/2/3 でも変更可)", new GUIStyle(GUI.skin.label) { fontSize = 16 });
        string[] names = { "1  シンプル・影なし", "2  シンプル・影あり", "3  リアル・影あり" };
        for (int i = 0; i < 3; i++)
        {
            bool cur = QualityManager.Level == i + 1;
            GUI.backgroundColor = cur ? new Color(0.5f, 0.9f, 1f) : Color.white;
            if (GUI.Button(new Rect(x + 20, y + 95 + i * 45, w - 40, 38), (cur ? "● " : "○ ") + names[i], btn))
                FindFirstObjectByType<QualityManager>().Apply(i + 1);
        }
        GUI.backgroundColor = Color.white;
        if (GUI.Button(new Rect(x + 20, y + 240, w - 40, 38), "ゲームに戻る (Esc)", btn)) PlayerController.SetPaused(false);
        if (GUI.Button(new Rect(x + 20, y + 285, w - 40, 38), "終了", btn)) Application.Quit();
    }
}
