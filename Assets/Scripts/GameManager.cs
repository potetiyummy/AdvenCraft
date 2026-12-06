using UnityEngine;

// 収集状況・HUD・ポーズメニュー(画質設定)を管理
public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public static bool HideMenu;   // 撮影用
    bool confirmQuit;
    public int stars, starTotal;      // 星の庭の「星のかけら」
    public bool inGarden;
    public string prompt = "";        // 画面下の操作ヒント
    public static float Flash;        // 白フラッシュ(0〜1)

    public void CollectStar()
    {
        stars++;
        Say(stars >= starTotal ? "星のかけらが揃った! 頂の塔へ" : $"星のかけら {stars}/{starTotal}");
    }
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

    void Update()
    {
        if (messageTimer > 0) messageTimer -= Time.unscaledDeltaTime;
        Flash = Mathf.Max(0, Flash - Time.unscaledDeltaTime * 0.8f);
    }

    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(20, 16, 400, 36), $"◆ {collected} / {total}", style);
        int h = Mathf.FloorToInt(DayNightCycle.Hour), m = Mathf.FloorToInt((DayNightCycle.Hour - h) * 60f);
        GUI.Label(new Rect(Screen.width - 160, 16, 150, 36), $"{h:00}:{m:00}", style);
        if (inGarden) GUI.Label(new Rect(20, 48, 400, 36), $"★ {stars} / {starTotal}", style);
        if (!string.IsNullOrEmpty(prompt) && !PlayerController.Paused)
            GUI.Label(new Rect(0, Screen.height - 120, Screen.width, 40), prompt, new GUIStyle(style) { alignment = TextAnchor.UpperCenter, fontSize = 26 });
        if (Flash > 0.01f)
        {
            GUI.color = new Color(1, 1, 1, Flash);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        if (messageTimer > 0)
        {
            var c = new GUIStyle(style) { alignment = TextAnchor.UpperCenter };
            GUI.Label(new Rect(0, 60, Screen.width, 40), message, c);
        }
        if (!PlayerController.Paused || HideMenu) { confirmQuit = false; GUI.Label(new Rect(Screen.width / 2 - 4, Screen.height / 2 - 10, 20, 20), "+"); return; }

        // ポーズメニュー
        float w = 420, hgt = 400, x = (Screen.width - w) / 2, y = (Screen.height - hgt) / 2;

        // 終了の確認ダイアログ
        if (confirmQuit)
        {
            float dw = 420, dh = 170, dx = (Screen.width - dw) / 2, dy = (Screen.height - dh) / 2;
            GUI.Box(new Rect(dx, dy, dw, dh), "");
            var q = new GUIStyle(style) { alignment = TextAnchor.MiddleCenter, fontSize = 22, wordWrap = true };
            GUI.Label(new Rect(dx, dy + 15, dw, 60), $"{Application.productName} を終了しますか?", q);
            var b = new GUIStyle(GUI.skin.button) { fontSize = 18 };
            if (GUI.Button(new Rect(dx + 30, dy + 100, 160, 42), "はい", b)) Application.Quit();
            if (GUI.Button(new Rect(dx + dw - 190, dy + 100, 160, 42), "いいえ", b)) confirmQuit = false;
            return;
        }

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
        int hh = Mathf.FloorToInt(DayNightCycle.Hour), mm = Mathf.FloorToInt((DayNightCycle.Hour - hh) * 60f);
        GUI.Label(new Rect(x + 20, y + 235, w - 40, 26), $"時刻 {hh:00}:{mm:00}  (プレイ中は T 長押しで早送り)", new GUIStyle(GUI.skin.label) { fontSize = 16 });
        DayNightCycle.Hour = GUI.HorizontalSlider(new Rect(x + 25, y + 268, w - 50, 20), DayNightCycle.Hour, 0f, 23.99f);
        if (GUI.Button(new Rect(x + 20, y + 300, w - 40, 38), "ゲームに戻る (Esc)", btn)) PlayerController.SetPaused(false);
        if (GUI.Button(new Rect(x + 20, y + 345, w - 40, 38), "終了", btn)) confirmQuit = true;
    }
}
