using System.Collections;
using UnityEngine;

// 中央の遺跡。クリスタルを全部集めてEキーで「儀式」を行うと、光の門が開く
public class Shrine : MonoBehaviour
{
    public Light glow;
    public Transform orb;
    public Renderer[] pillars;
    public Material spiritMat;
    public GameObject portal;

    bool near, running, done;

    void Update()
    {
        var gm = GameManager.Instance;
        if (!gm) return;
        if (!running && !done && glow)
            glow.intensity = Mathf.Lerp(0.5f, 6f, gm.total == 0 ? 0 : (float)gm.collected / gm.total);

        bool ready = near && !running && !done && gm.collected >= gm.total;
        gm.prompt = ready ? "[E]  儀式を始める" : "";
        if (ready && Input.GetKeyDown(KeyCode.E)) StartCoroutine(Ritual());
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.GetComponent<PlayerController>()) return;
        near = true;
        var gm = GameManager.Instance;
        if (done) return;
        if (gm.collected < gm.total) gm.Say($"まだ足りない… あと {gm.total - gm.collected} 個");
        else gm.Say("遺跡が共鳴している… Eキーで儀式を始めよう");
    }

    void OnTriggerExit(Collider other)
    {
        if (other.GetComponent<PlayerController>()) near = false;
    }

    public bool IsDone => done;

    public void BeginRitual() { if (!running && !done) StartCoroutine(Ritual()); }

    IEnumerator Ritual()
    {
        var gm = GameManager.Instance;
        running = true;
        PlayerController.InputLocked = true;
        gm.prompt = "";
        gm.Say("儀式が始まった…");

        // 集めたクリスタルの魂が遺跡の中心へ集まる
        const int n = 8;
        var spirits = new Transform[n];
        for (int i = 0; i < n; i++)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(s.GetComponent<Collider>());
            s.transform.localScale = Vector3.one * 0.45f;
            s.GetComponent<Renderer>().sharedMaterial = spiritMat;
            spirits[i] = s.transform;
        }

        const float T = 7f;
        float t = 0;
        Vector3 orbStart = orb.localPosition;
        while (t < T)
        {
            t += Time.deltaTime;
            float k = t / T, e = Mathf.SmoothStep(0, 1, k);
            orb.localPosition = orbStart + Vector3.up * 3f * e;
            orb.Rotate(0, 150f * Time.deltaTime, 0);
            glow.intensity = Mathf.Lerp(3f, 16f, k);
            float pulse = 0.7f + 0.3f * Mathf.Sin(Time.time * 8f);
            foreach (var r in pillars)
            {
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", new Color(0.3f, 0.9f, 1f) * (k * 1.6f * pulse));
            }
            PlayerController.Shake = k * 0.8f;
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n + k * 5f;
                float rad = Mathf.Lerp(9f, 0.3f, e);
                Vector3 center = transform.position + Vector3.up * Mathf.Lerp(1.5f, 2f + 3f * e, e);
                spirits[i].position = center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * rad;
            }
            yield return null;
        }

        foreach (var s in spirits) Destroy(s.gameObject);
        PlayerController.Shake = 0;
        GameManager.Flash = 1f;
        glow.intensity = 8f;

        // 光の門が現れる
        portal.SetActive(true);
        float g = 0;
        while (g < 2f)
        {
            g += Time.deltaTime;
            portal.transform.localScale = Vector3.one * Mathf.SmoothStep(0, 1, g / 2f);
            yield return null;
        }
        gm.Say("光の門が開いた! 門へ進もう");
        PlayerController.InputLocked = false;
        running = false;
        done = true;
    }
}
