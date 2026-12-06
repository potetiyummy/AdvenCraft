using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// メニュー Tools > Build Adventure World でシーンを自動生成
public static class WorldBuilder
{
    static Material Mat(Color c, bool emissive = false)
    {
        var m = new Material(Shader.Find("Standard")) { color = c };
        if (emissive) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 2f); }
        return m;
    }

    [MenuItem("Tools/Build Adventure World")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Random.InitState(12345);

        // 地形
        var td = new TerrainData { heightmapResolution = 257 };
        td.size = new Vector3(200, 20, 200);
        int r = td.heightmapResolution;
        var h = new float[r, r];
        for (int y = 0; y < r; y++)
            for (int x = 0; x < r; x++)
            {
                float nx = x / (float)r, ny = y / (float)r;
                float d = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.5f));
                float hill = Mathf.PerlinNoise(nx * 6f, ny * 6f) * 0.5f + Mathf.PerlinNoise(nx * 14f, ny * 14f) * 0.15f;
                float flat = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.25f, d)); // 中央は平ら
                h[y, x] = Mathf.Lerp(0.15f, 0.15f + hill * 0.8f, flat);
            }
        td.SetHeights(0, 0, h);
        if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
        AssetDatabase.CreateAsset(td, "Assets/Generated/Terrain.asset");
        var tObj = Terrain.CreateTerrainGameObject(td);
        tObj.transform.position = new Vector3(-100, 0, -100);
        tObj.GetComponent<Terrain>().materialTemplate = Mat(new Color(0.3f, 0.55f, 0.25f));
        var terrain = tObj.GetComponent<Terrain>();

        // 島の端の見えない壁(外に出て落ちないように)
        var walls = new GameObject("BoundaryWalls");
        for (int i = 0; i < 4; i++)
        {
            var w = new GameObject("Wall" + i);
            w.transform.SetParent(walls.transform);
            var bc = w.AddComponent<BoxCollider>();
            bool ns = i < 2;
            float sign = (i % 2 == 0) ? 1 : -1;
            bc.size = ns ? new Vector3(210, 100, 4) : new Vector3(4, 100, 210);
            w.transform.position = ns ? new Vector3(0, 40, sign * 99f) : new Vector3(sign * 99f, 40, 0);
        }

        // 光
        var sun = GameObject.Find("Directional Light");
        if (sun)
        {
            sun.name = "Sun";
            sun.transform.rotation = Quaternion.Euler(40, -30, 0);
            var sl = sun.GetComponent<Light>();
            sl.color = new Color(1f, 0.96f, 0.85f); sl.intensity = 1.3f; sl.shadows = LightShadows.Soft;
        }
        // 太陽が見える空(Procedural Skybox。太陽の位置はSunライトに連動)
        var sky = new Material(Shader.Find("Skybox/Procedural"));
        sky.SetFloat("_SunSize", 0.06f);
        sky.SetFloat("_SunSizeConvergence", 5f);
        sky.SetFloat("_AtmosphereThickness", 1.0f);
        RenderSettings.skybox = sky;
        RenderSettings.sun = sun ? sun.GetComponent<Light>() : null;
        AssetDatabase.CreateAsset(sky, "Assets/Generated/Sky.mat");
        RenderSettings.ambientLight = new Color(0.45f, 0.5f, 0.6f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.7f, 0.8f, 0.9f);
        RenderSettings.fogDensity = 0.008f;
        RenderSettings.fogMode = FogMode.ExponentialSquared;

        // 管理
        var gmObj = new GameObject("GameManager");
        var gm = gmObj.AddComponent<GameManager>();

        // 遺跡(中央)
        float cy = terrain.SampleHeight(Vector3.zero);
        var shrine = new GameObject("Shrine");
        shrine.transform.position = new Vector3(0, cy, 0);
        var matStone = Mat(new Color(0.6f, 0.6f, 0.62f));
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI * 2 / 6;
            var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
            p.transform.SetParent(shrine.transform);
            p.transform.localPosition = new Vector3(Mathf.Cos(a) * 5, 3, Mathf.Sin(a) * 5);
            p.transform.localScale = new Vector3(1, 6, 1);
            p.GetComponent<Renderer>().sharedMaterial = matStone;
        }
        var altar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        altar.transform.SetParent(shrine.transform);
        altar.transform.localPosition = new Vector3(0, 0.5f, 0);
        altar.transform.localScale = new Vector3(2.5f, 0.5f, 2.5f);
        altar.GetComponent<Renderer>().sharedMaterial = matStone;
        var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.transform.SetParent(shrine.transform);
        orb.transform.localPosition = new Vector3(0, 2f, 0);
        orb.GetComponent<Renderer>().sharedMaterial = Mat(new Color(0.4f, 0.9f, 1f), true);
        Object.DestroyImmediate(orb.GetComponent<Collider>());
        var lightObj = new GameObject("Glow");
        lightObj.transform.SetParent(shrine.transform);
        lightObj.transform.localPosition = new Vector3(0, 2f, 0);
        var glow = lightObj.AddComponent<Light>();
        glow.type = LightType.Point; glow.range = 25; glow.color = new Color(0.4f, 0.9f, 1f);
        var trig = shrine.AddComponent<SphereCollider>();
        trig.isTrigger = true; trig.radius = 4f; trig.center = new Vector3(0, 1, 0);
        var sh = shrine.AddComponent<Shrine>();
        sh.glow = glow;

        // 木
        var matTrunk = Mat(new Color(0.4f, 0.28f, 0.15f));
        var matLeaf = Mat(new Color(0.15f, 0.45f, 0.2f));
        var trees = new GameObject("Trees");
        for (int i = 0; i < 160; i++)
        {
            var pos = RandomPos(terrain, 14f, 95f);
            var t = new GameObject("Tree"); t.transform.SetParent(trees.transform); t.transform.position = pos;
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.transform.SetParent(t.transform);
            trunk.transform.localPosition = new Vector3(0, 1.5f, 0);
            trunk.transform.localScale = new Vector3(0.6f, 1.5f, 0.6f);
            trunk.GetComponent<Renderer>().sharedMaterial = matTrunk;
            var leaf = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            leaf.transform.SetParent(t.transform);
            float s = Random.Range(2.5f, 4f);
            leaf.transform.localPosition = new Vector3(0, 4f, 0);
            leaf.transform.localScale = new Vector3(s, s * 1.2f, s);
            leaf.GetComponent<Renderer>().sharedMaterial = matLeaf;
            // 葉にも当たり判定を残す(貫通防止)
        }

        // クリスタル
        var matCrystal = Mat(new Color(1f, 0.4f, 0.9f), true);
        int count = 8;
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2 / count + Random.Range(-0.3f, 0.3f);
            float dist = Random.Range(35f, 85f);
            var pos = new Vector3(Mathf.Cos(a) * dist, 0, Mathf.Sin(a) * dist);
            pos.y = terrain.SampleHeight(pos) + 1.2f;
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = "Crystal";
            c.transform.position = pos;
            c.transform.rotation = Quaternion.Euler(45, 0, 45);
            c.transform.localScale = Vector3.one * 0.7f;
            c.GetComponent<Renderer>().sharedMaterial = matCrystal;
            c.GetComponent<Collider>().isTrigger = true;
            var l = new GameObject("L"); l.transform.SetParent(c.transform, false);
            var lt = l.AddComponent<Light>(); lt.range = 6; lt.color = new Color(1f, 0.4f, 0.9f);
            c.AddComponent<Crystal>();
        }
        gm.total = count;

        // プレイヤー
        var player = new GameObject("Player");
        player.transform.position = new Vector3(0, cy + 1.5f, -12);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0, 0.9f, 0);
        player.AddComponent<PlayerController>();
        var mainCam = Camera.main;
        mainCam.transform.SetParent(player.transform);
        mainCam.transform.localPosition = new Vector3(0, 1.6f, 0);
        mainCam.transform.localRotation = Quaternion.identity;
        mainCam.clearFlags = CameraClearFlags.Skybox;
        mainCam.farClipPlane = 300;

        const string path = "Assets/Scenes/Main.unity";
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        EditorSceneManager.SaveScene(scene, path);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        Debug.Log("Adventure world built: " + path);
    }

    static Vector3 RandomPos(Terrain t, float min, float max)
    {
        float a = Random.value * Mathf.PI * 2, d = Random.Range(min, max);
        var p = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
        p.y = t.SampleHeight(p);
        return p;
    }
}
