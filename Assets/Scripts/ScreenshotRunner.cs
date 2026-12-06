using System.Collections;
using System.IO;
using UnityEngine;

// 動作確認用: 起動引数 -shotdir <フォルダ> を付けると、画質1/2/3(昼・夜)のスクショを保存して終了する
public class ScreenshotRunner : MonoBehaviour
{
    IEnumerator Snap(string dir, string name)
    {
        yield return new WaitForEndOfFrame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG());
        Destroy(tex);
        Debug.Log("ShotRunner saved " + name);
    }

    // 儀式 → 門 → 星の庭 を自動で通して撮影する
    IEnumerator RitualTour(string dir, PlayerController player)
    {
        Debug.Log("Tour begin");
        var gm = GameManager.Instance;
        var shrine = FindFirstObjectByType<Shrine>();
        gm.collected = gm.total;
        QualityManager qm = FindFirstObjectByType<QualityManager>();
        qm.Apply(3);
        DayNightCycle.Hour = 12f;
        float y = Terrain.activeTerrain.SampleHeight(new Vector3(0, 0, -11)) + 1.5f;
        player.Teleport(new Vector3(0, y, -11), 0f);
        Debug.Log("Tour teleported ts=" + Time.timeScale);
        yield return new WaitForSecondsRealtime(1.5f);
        Debug.Log("Tour ritual start");
        shrine.BeginRitual();
        yield return new WaitForSecondsRealtime(4f);
        yield return Snap(dir, "r1_ritual");
        float guard = Time.realtimeSinceStartup + 90f;
        while (!shrine.IsDone && Time.realtimeSinceStartup < guard) yield return null;
        yield return Snap(dir, "r2_flash");
        yield return new WaitForSecondsRealtime(1f);
        float pz = 11f;
        player.Teleport(new Vector3(0, Terrain.activeTerrain.SampleHeight(new Vector3(0, 0, -3)) + 1.5f, -3), 0f);
        yield return new WaitForSecondsRealtime(1f);
        yield return Snap(dir, "r3a_portal_far");
        player.Teleport(new Vector3(0, Terrain.activeTerrain.SampleHeight(new Vector3(0, 0, pz - 7)) + 1.5f, pz - 7), 0f);
        yield return new WaitForSecondsRealtime(1f);
        yield return Snap(dir, "r3_portal");
        // 門へ歩いて入る(CharacterController.Moveでトリガーを発火させる)
        var cc = player.GetComponent<CharacterController>();
        for (int f = 0; f < 90 && !gm.inGarden; f++) { cc.Move(Vector3.forward * 0.3f); yield return null; }
        guard = Time.realtimeSinceStartup + 20f;
        while (!gm.inGarden && Time.realtimeSinceStartup < guard) yield return null;
        yield return new WaitForSecondsRealtime(2f);
        yield return Snap(dir, "g1_garden");
        var shard = FindFirstObjectByType<Obelisk>();
        if (shard)
        {
            var top = shard.transform.position + new Vector3(0, -1.5f, -6f);
            player.Teleport(top, 0f);
            yield return new WaitForSecondsRealtime(2f);
            yield return Snap(dir, "g2_top");
        }
    }

    IEnumerator Start()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-shotdir");
        if (i < 0 || i + 1 >= args.Length) yield break;
        string dir = args[i + 1];
        GameManager.HideMenu = true;
        Application.runInBackground = true;   // 非フォーカスでも止まらないように
        int hi = System.Array.IndexOf(args, "-shothour");
        float[] hours = hi >= 0 ? new[] { float.Parse(args[hi + 1]) } : new[] { 12f };
        Directory.CreateDirectory(dir); Debug.Log("ShotRunner start " + dir);

        var player = FindFirstObjectByType<PlayerController>();
        if (System.Array.IndexOf(args, "-shotritual") >= 0)
        {
            yield return RitualTour(dir, player);
            Application.Quit();
            yield break;
        }
        var cc = player.GetComponent<CharacterController>();
        cc.enabled = false;
        float x = 24f, z = 0f;
        player.transform.position = new Vector3(x, Terrain.activeTerrain.SampleHeight(new Vector3(x, 0, z)) + 0.2f, z);
        player.transform.rotation = Quaternion.Euler(0, 75f, 0);
        cc.enabled = true;
        yield return new WaitForSecondsRealtime(1f);

        foreach (float hour in hours)
            for (int level = 1; level <= 3; level++)
            {
                DayNightCycle.Hour = hour;
                FindFirstObjectByType<QualityManager>().Apply(level);
                yield return new WaitForSecondsRealtime(2f);
                yield return new WaitForEndOfFrame();
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, $"h{hour:00}_q{level}.png"), tex.EncodeToPNG()); Debug.Log("ShotRunner saved q" + level);
                Destroy(tex);
            }
        Application.Quit();
    }
}
