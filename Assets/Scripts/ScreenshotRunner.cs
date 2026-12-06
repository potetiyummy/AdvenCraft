using System.Collections;
using System.IO;
using UnityEngine;

// 動作確認用: 起動引数 -shotdir <フォルダ> を付けると、画質1/2/3(昼・夜)のスクショを保存して終了する
public class ScreenshotRunner : MonoBehaviour
{
    IEnumerator Start()
    {
        var args = System.Environment.GetCommandLineArgs();
        int i = System.Array.IndexOf(args, "-shotdir");
        if (i < 0 || i + 1 >= args.Length) yield break;
        string dir = args[i + 1];
        GameManager.HideMenu = true;
        int hi = System.Array.IndexOf(args, "-shothour");
        float[] hours = hi >= 0 ? new[] { float.Parse(args[hi + 1]) } : new[] { 12f };
        Directory.CreateDirectory(dir); Debug.Log("ShotRunner start " + dir);

        var player = FindFirstObjectByType<PlayerController>();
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
