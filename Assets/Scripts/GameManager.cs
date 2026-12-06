using UnityEngine;

// 収集状況とHUD(OnGUI)を管理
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

    void Update() { if (messageTimer > 0) messageTimer -= Time.deltaTime; }

    void OnGUI()
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 22, fontStyle = FontStyle.Bold };
        style.normal.textColor = Color.white;
        GUI.Label(new Rect(20, 16, 400, 36), $"◆ {collected} / {total}", style);
        if (messageTimer > 0)
        {
            var c = new GUIStyle(style) { alignment = TextAnchor.UpperCenter };
            GUI.Label(new Rect(0, 60, Screen.width, 40), message, c);
        }
        GUI.Label(new Rect(Screen.width / 2 - 4, Screen.height / 2 - 10, 20, 20), "+");
    }
}
