using UnityEngine;

// 太陽(と月)を動かす昼夜サイクル。dayLength秒で1日(24時間)
public class DayNightCycle : MonoBehaviour
{
    public Light sun, moon;
    public float dayLength = 300f;
    public float startHour = 9f;
    public static float Hour;
    public static bool Locked;        // 星の庭では時間を止める(夜のまま)
    public Transform stars;           // 夜に見える星空

    static readonly Color DayAmbient = new Color(0.5f, 0.55f, 0.65f);
    static readonly Color NightAmbient = new Color(0.05f, 0.06f, 0.12f);
    static readonly Color DayFog = new Color(0.7f, 0.8f, 0.9f);
    static readonly Color NightFog = new Color(0.02f, 0.03f, 0.06f);
    float giTimer;

    void Start() { Hour = startHour; RenderSettings.sun = sun; }

    void Update()
    {
        // Tキー長押しで早送り(約8秒で1日)
        float speed = (!PlayerController.Paused && Input.GetKey(KeyCode.T)) ? 40f : 1f;
        if (!Locked) Hour = (Hour + Time.deltaTime * speed / dayLength * 24f) % 24f;

        // 6時=日の出(水平) 12時=真上 18時=日没
        float ang = (Hour - 6f) / 24f * 360f;
        sun.transform.rotation = Quaternion.Euler(ang, -30f, 0f);
        float elev = -sun.transform.forward.y;          // 太陽の高さ(-1〜1)
        float day = Mathf.Clamp01(elev * 3f + 0.25f);   // 昼の度合い

        sun.intensity = Mathf.Clamp01(elev * 4f) * 1.3f;
        sun.color = Color.Lerp(new Color(1f, 0.5f, 0.25f), new Color(1f, 0.96f, 0.85f), Mathf.Clamp01(elev * 3f));
        sun.enabled = sun.intensity > 0.01f;

        if (moon)
        {
            moon.transform.rotation = Quaternion.LookRotation(-sun.transform.forward);
            moon.intensity = Mathf.Clamp01(-elev * 4f) * 0.25f;
            moon.enabled = moon.intensity > 0.01f;
        }

        RenderSettings.fogColor = Color.Lerp(NightFog, DayFog, day);
        if (stars && Camera.main)
        {
            stars.gameObject.SetActive(day < 0.3f);
            stars.position = Camera.main.transform.position;
        }
        if (QualityManager.Level >= 3)
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.ambientIntensity = Mathf.Lerp(0.15f, 1f, day);
            giTimer += Time.deltaTime;
            if (giTimer > 1f) { giTimer = 0; DynamicGI.UpdateEnvironment(); }
        }
        else
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Color.Lerp(NightAmbient, DayAmbient, day);
        }
    }
}
