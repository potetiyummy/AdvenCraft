using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// メニュー Tools > Build Adventure World でシーンを自動生成(URP版)
public static class WorldBuilder
{
    const string Gen = "Assets/Generated/";

    // ---- 川の中心線(ワールドX座標。Zに応じて蛇行) ----
    public static float RiverX(float z) => 38f + 14f * Mathf.Sin(z * 0.035f);

    [MenuItem("Tools/Setup Project (Linear)")]
    public static void SetupProject()
    {
        PlayerSettings.colorSpace = ColorSpace.Linear;
        AssetDatabase.SaveAssets();
    }

    // ================= マテリアル =================
    static Material Lit(Color c, float smooth = 0.15f, bool emissive = false)
    {
        var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.SetColor("_BaseColor", c);
        m.SetFloat("_Smoothness", smooth);
        if (emissive) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 3f); }
        return m;
    }

    static Material LitTex(Texture2D tex, Color tint, float smooth, Texture2D normal = null, Vector2? tile = null, float bump = 1f)
    {
        var m = Lit(tint, smooth);
        m.SetTexture("_BaseMap", tex);
        var t = tile ?? Vector2.one;
        m.SetTextureScale("_BaseMap", t);
        if (normal)
        {
            m.SetTexture("_BumpMap", normal); m.SetTextureScale("_BumpMap", t);
            m.SetFloat("_BumpScale", bump); m.EnableKeyword("_NORMALMAP");
        }
        return m;
    }

    static void MakeTransparent(Material m)
    {
        m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0);
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_SrcBlendAlpha", (int)BlendMode.One); m.SetInt("_DstBlendAlpha", (int)BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.SetShaderPassEnabled("ShadowCaster", false);
        m.renderQueue = 3000;
    }

    static T Save<T>(T o, string file) where T : Object { AssetDatabase.CreateAsset(o, Gen + file); return o; }

    // ================= 手続き生成テクスチャ =================
    static float P(float x, float y) => Mathf.PerlinNoise(x + 100f, y + 100f);

    static float TileNoise(float u, float v, float f)   // 継ぎ目なし
    {
        return P(u * f, v * f) * (1 - u) * (1 - v) + P((u - 1) * f, v * f) * u * (1 - v)
             + P(u * f, (v - 1) * f) * (1 - u) * v + P((u - 1) * f, (v - 1) * f) * u * v;
    }

    static float Height(float u, float v, float freq) => TileNoise(u, v, freq) * 0.65f + TileNoise(u, v, freq * 3f) * 0.25f + TileNoise(u, v, freq * 9f) * 0.1f;

    static Texture2D NoiseTex(Color a, Color b, float freq, int size = 256)
    {
        var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                t.SetPixel(x, y, Color.Lerp(a, b, Height(x / (float)size, y / (float)size, freq)));
        t.Apply();
        return t;
    }

    static Texture2D SolidTex(Color c)
    {
        var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
        for (int y = 0; y < 4; y++) for (int x = 0; x < 4; x++) t.SetPixel(x, y, c);
        t.Apply();
        return t;
    }

    // ノイズから法線マップを生成してPNG保存(インポート設定=Normal map)
    static Texture2D NormalTex(string name, float freq, float strength, int size = 256)
    {
        var hgt = new float[size, size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++) hgt[x, y] = Height(x / (float)size, y / (float)size, freq);
        var t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = hgt[(x + 1) % size, y] - hgt[(x - 1 + size) % size, y];
                float dy = hgt[x, (y + 1) % size] - hgt[x, (y - 1 + size) % size];
                var n = new Vector3(-dx * strength, -dy * strength, 1f).normalized;
                t.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
            }
        t.Apply();
        string path = Gen + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.NormalMap;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Texture2D GrassBladeTex()
    {
        int s = 64;
        var t = new Texture2D(s, s, TextureFormat.RGBA32, true);
        var clear = new Color(0, 0, 0, 0);
        for (int y = 0; y < s; y++) for (int x = 0; x < s; x++) t.SetPixel(x, y, clear);
        for (int i = 0; i < 7; i++)
        {
            int x0 = Random.Range(6, s - 6), hgt = Random.Range(28, 62);
            float lean = Random.Range(-0.25f, 0.25f);
            for (int y = 0; y < hgt; y++)
            {
                float k = y / (float)hgt;
                int cx = Mathf.RoundToInt(x0 + lean * y * k);
                int half = Mathf.Max(0, Mathf.RoundToInt((1 - k) * 2.5f));
                var col = Color.Lerp(new Color(0.12f, 0.3f, 0.08f), new Color(0.55f, 0.75f, 0.25f), k);
                for (int dx = -half; dx <= half; dx++)
                    if (cx + dx >= 0 && cx + dx < s) t.SetPixel(cx + dx, y, col);
            }
        }
        t.Apply();
        return t;
    }

    // ================= URPアセット =================
    static void SetProp(SerializedObject so, string name, System.Action<SerializedProperty> set)
    {
        var p = so.FindProperty(name);
        if (p == null) { Debug.LogWarning("URP property not found: " + name); return; }
        set(p);
    }

    static UniversalRenderPipelineAsset MakePipeline(string name, UniversalRendererData rd, int msaa, bool shadows,
        int shadowRes, float shadowDist, int cascades, bool soft, bool hdr, int addLights)
    {
        var a = UniversalRenderPipelineAsset.Create(rd);
        AssetDatabase.CreateAsset(a, Gen + name + ".asset");
        var so = new SerializedObject(a);
        SetProp(so, "m_MSAA", p => p.intValue = msaa);
        SetProp(so, "m_SupportsHDR", p => p.boolValue = hdr);
        SetProp(so, "m_MainLightShadowsSupported", p => p.boolValue = shadows);
        SetProp(so, "m_MainLightShadowmapResolution", p => p.intValue = shadowRes);
        SetProp(so, "m_ShadowDistance", p => p.floatValue = shadowDist);
        SetProp(so, "m_ShadowCascadeCount", p => p.intValue = cascades);
        SetProp(so, "m_SoftShadowsSupported", p => p.boolValue = soft);
        SetProp(so, "m_AdditionalLightsRenderingMode", p => p.intValue = addLights);
        SetProp(so, "m_AdditionalLightsShadowsSupported", p => p.boolValue = false);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(a);
        return a;
    }

    static void AddSSAO(UniversalRendererData rd)
    {
        var ssao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>();
        ssao.name = "SSAO";
        AssetDatabase.AddObjectToAsset(ssao, rd);
        var so = new SerializedObject(rd);
        var feats = so.FindProperty("m_RendererFeatures");
        var map = so.FindProperty("m_RendererFeatureMap");
        feats.arraySize++; feats.GetArrayElementAtIndex(feats.arraySize - 1).objectReferenceValue = ssao;
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(ssao, out string _, out long fid);
        map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = fid;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rd);
    }

    static VolumeProfile MakeProfile()
    {
        var prof = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(prof, Gen + "PostProfile.asset");
        var bloom = prof.Add<Bloom>(true);
        bloom.threshold.Override(0.9f); bloom.intensity.Override(0.6f); bloom.scatter.Override(0.7f);
        var tone = prof.Add<Tonemapping>(true); tone.mode.Override(TonemappingMode.ACES);
        var vig = prof.Add<Vignette>(true); vig.intensity.Override(0.25f); vig.smoothness.Override(0.4f);
        var col = prof.Add<ColorAdjustments>(true);
        col.contrast.Override(10f); col.saturation.Override(10f); col.postExposure.Override(0.2f);
        foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
        EditorUtility.SetDirty(prof);
        return prof;
    }

    static GameObject Prim(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, bool collider = false)
    {
        var g = GameObject.CreatePrimitive(type);
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    // ================= ビルド本体 =================
    [MenuItem("Tools/Build Adventure World")]
    public static void Build()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Random.InitState(12345);
        if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");

        // ----- URPアセット(画質1/2/3) -----
        var rdLow = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(rdLow, Gen + "RendererLow.asset");
        var rdHigh = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(rdHigh, Gen + "RendererHigh.asset");
        AddSSAO(rdHigh);
        var pipelines = new[]
        {
            MakePipeline("URP_Q1", rdLow, 1, false, 1024, 50f, 1, false, false, 1),
            MakePipeline("URP_Q2", rdLow, 2, true, 2048, 80f, 2, true, false, 2),
            MakePipeline("URP_Q3", rdHigh, 4, true, 4096, 150f, 4, true, true, 2),
        };
        GraphicsSettings.defaultRenderPipeline = pipelines[1];
        // ビルドに含まれるよう、各Qualityレベルに画質1/2/3のURPアセットを割り当てる(SSAO等のリソースを残すため)
        int n = QualitySettings.names.Length;
        Debug.Log("Quality levels: " + n);
        for (int i = 0; i < n; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = pipelines[Mathf.Min(i, 2)];
        }
        QualitySettings.SetQualityLevel(Mathf.Min(1, n - 1), false);

        // ----- 地形(川を掘り込む) -----
        var td = new TerrainData { heightmapResolution = 257 };
        td.size = new Vector3(200, 20, 200);
        int r = td.heightmapResolution;
        var h = new float[r, r];
        for (int y = 0; y < r; y++)
            for (int x = 0; x < r; x++)
            {
                float nx = x / (r - 1f), ny = y / (r - 1f);
                float d = Vector2.Distance(new Vector2(nx, ny), new Vector2(0.5f, 0.5f));
                float hill = Mathf.PerlinNoise(nx * 6f, ny * 6f) * 0.5f + Mathf.PerlinNoise(nx * 14f, ny * 14f) * 0.15f;
                float flat = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.25f, d));
                float v = Mathf.Lerp(0.15f, 0.15f + hill * 0.8f, flat);
                float wx = nx * 200f - 100f, wz = ny * 200f - 100f;
                float dist = Mathf.Abs(wx - RiverX(wz));
                float m = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(5f, 14f, dist));
                h[y, x] = Mathf.Lerp(v, 0.04f, m);
            }
        td.SetHeights(0, 0, h);

        // 地形テクスチャ(リアル版=テクスチャ+法線 / シンプル版=単色)
        var texes = new[]
        {
            Save(NoiseTex(new Color(0.16f, 0.34f, 0.09f), new Color(0.36f, 0.55f, 0.18f), 8f), "TexGrass.asset"),
            Save(NoiseTex(new Color(0.33f, 0.32f, 0.31f), new Color(0.6f, 0.58f, 0.55f), 6f), "TexRock.asset"),
            Save(NoiseTex(new Color(0.62f, 0.55f, 0.38f), new Color(0.82f, 0.75f, 0.55f), 10f), "TexSand.asset"),
        };
        var normals = new[] { NormalTex("NrmGrass", 5f, 0.9f), NormalTex("NrmRock", 4f, 2.5f), NormalTex("NrmSand", 6f, 0.6f) };
        var flatCols = new[] { new Color(0.3f, 0.55f, 0.25f), new Color(0.5f, 0.5f, 0.5f), new Color(0.75f, 0.68f, 0.5f) };
        var layersReal = new TerrainLayer[3];
        var layersSimple = new TerrainLayer[3];
        for (int i = 0; i < 3; i++)
        {
            layersReal[i] = Save(new TerrainLayer { diffuseTexture = texes[i], normalMapTexture = normals[i], normalScale = 1f, tileSize = new Vector2(8, 8), smoothness = 0f }, "LayerReal" + i + ".terrainlayer");
            layersSimple[i] = Save(new TerrainLayer { diffuseTexture = Save(SolidTex(flatCols[i]), "TexFlat" + i + ".asset"), tileSize = new Vector2(8, 8), smoothness = 0f }, "LayerSimple" + i + ".terrainlayer");
        }
        td.terrainLayers = layersReal;
        int ar = 256;
        td.alphamapResolution = ar;
        var alpha = new float[ar, ar, 3];
        for (int y = 0; y < ar; y++)
            for (int x = 0; x < ar; x++)
            {
                float nx = x / (ar - 1f), ny = y / (ar - 1f);
                float hh = td.GetInterpolatedHeight(nx, ny), st = td.GetSteepness(nx, ny);
                float jitter = Mathf.PerlinNoise(nx * 40f, ny * 40f) * 0.5f;
                float sand = Mathf.Clamp01((3.9f + jitter - hh) / 0.9f);
                float rock = Mathf.Clamp01((st - 24f) / 10f);
                float grass = Mathf.Max(0.0001f, 1f - sand - rock);
                float sum = grass + rock + sand;
                alpha[y, x, 0] = grass / sum; alpha[y, x, 1] = rock / sum; alpha[y, x, 2] = sand / sum;
            }
        td.SetAlphamaps(0, 0, alpha);

        // 草(品質3で表示)
        var blade = Save(GrassBladeTex(), "TexGrassBlade.asset");
        td.SetDetailResolution(256, 8);
        td.detailPrototypes = new[]
        {
            new DetailPrototype
            {
                usePrototypeMesh = false, prototypeTexture = blade, renderMode = DetailRenderMode.GrassBillboard,
                minWidth = 0.9f, maxWidth = 1.6f, minHeight = 0.6f, maxHeight = 1.2f,
                healthyColor = new Color(0.8f, 1f, 0.7f), dryColor = new Color(0.8f, 0.75f, 0.4f), noiseSpread = 0.4f
            }
        };
        var detail = new int[256, 256];
        for (int y = 0; y < 256; y++)
            for (int x = 0; x < 256; x++)
                detail[y, x] = (alpha[y, x, 0] > 0.8f && Random.value < 0.55f) ? 2 : 0;
        td.SetDetailLayer(0, 0, 0, detail);

        Save(td, "Terrain.asset");
        var tObj = Terrain.CreateTerrainGameObject(td);
        tObj.name = "Terrain";
        tObj.transform.position = new Vector3(-100, 0, -100);
        var terrain = tObj.GetComponent<Terrain>();
        terrain.materialTemplate = Save(new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")), "TerrainLit.mat");

        // ----- 川の水面 -----
        var waterObj = GameObject.CreatePrimitive(PrimitiveType.Plane);
        waterObj.name = "River Water";
        Object.DestroyImmediate(waterObj.GetComponent<Collider>());
        waterObj.transform.position = new Vector3(0, WaterInfo.Level, 0);
        waterObj.transform.localScale = new Vector3(20, 1, 20);
        waterObj.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var waterNoise = Save(NoiseTex(new Color(0.75f, 0.85f, 0.9f), Color.white, 5f), "TexWater.asset");
        var waterNormal = NormalTex("NrmWater", 8f, 5f);
        var waterSimple = Lit(new Color(0.2f, 0.5f, 0.8f, 0.85f), 0.1f); MakeTransparent(waterSimple); Save(waterSimple, "WaterSimple.mat");
        var waterReal = LitTex(waterNoise, new Color(0.1f, 0.36f, 0.5f, 0.6f), 0.95f, waterNormal, new Vector2(40, 40), 0.8f);
        MakeTransparent(waterReal); Save(waterReal, "WaterReal.mat");

        // ----- 島の端の見えない壁 -----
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

        // ----- 太陽・月・空 -----
        var sunObj = GameObject.Find("Directional Light");
        sunObj.name = "Sun";
        var sunLight = sunObj.GetComponent<Light>();
        sunLight.intensity = 1.3f;
        var moonObj = new GameObject("Moon");
        var moon = moonObj.AddComponent<Light>();
        moon.type = LightType.Directional; moon.color = new Color(0.55f, 0.65f, 1f); moon.intensity = 0f; moon.shadows = LightShadows.None;
        var sky = Save(new Material(Shader.Find("Skybox/Procedural")), "Sky.mat");
        sky.SetFloat("_SunSize", 0.06f);
        sky.SetFloat("_SunSizeConvergence", 5f);
        sky.SetFloat("_AtmosphereThickness", 1.0f);
        RenderSettings.skybox = sky;
        RenderSettings.sun = sunLight;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.7f, 0.8f, 0.9f);
        RenderSettings.fogDensity = 0.008f;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        var dn = new GameObject("DayNightCycle").AddComponent<DayNightCycle>();
        dn.sun = sunLight; dn.moon = moon;

        // ----- 後処理(品質3のみカメラ側で有効化) -----
        var volObj = new GameObject("PostProcessing");
        var vol = volObj.AddComponent<Volume>();
        vol.isGlobal = true; vol.sharedProfile = MakeProfile();

        // ----- 管理 -----
        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.gameObject.AddComponent<ScreenshotRunner>();
        var qm = new GameObject("QualityManager").AddComponent<QualityManager>();
        qm.pipelines = pipelines; qm.terrain = terrain; qm.layersSimple = layersSimple; qm.layersReal = layersReal;
        qm.water = waterObj.GetComponent<Renderer>(); qm.waterSimple = waterSimple; qm.waterReal = waterReal;
        qm.sun = sunLight;
        qm.water.sharedMaterial = waterSimple;

        // ----- 遺跡(中央) -----
        float cy = terrain.SampleHeight(Vector3.zero);
        var shrine = new GameObject("Shrine");
        shrine.transform.position = new Vector3(0, cy, 0);
        var stoneTex = Save(NoiseTex(new Color(0.5f, 0.5f, 0.52f), new Color(0.72f, 0.72f, 0.74f), 5f), "TexStone.asset");
        var stoneNrm = NormalTex("NrmStone", 5f, 6f);
        var matStone = LitTex(stoneTex, Color.white, 0.2f, stoneNrm, new Vector2(1, 2));
        var pillarRenderers = new Renderer[6];
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.PI * 2 / 6;
            pillarRenderers[i] = Prim(PrimitiveType.Cube, shrine.transform, new Vector3(Mathf.Cos(a) * 5, 3, Mathf.Sin(a) * 5), new Vector3(1, 6, 1), matStone, true).GetComponent<Renderer>();
        }
        Prim(PrimitiveType.Cylinder, shrine.transform, new Vector3(0, 0.5f, 0), new Vector3(2.5f, 0.5f, 2.5f), matStone, true);
        var orbMat = Lit(new Color(0.4f, 0.9f, 1f), 0.9f, true);
        var orbObj = Prim(PrimitiveType.Sphere, shrine.transform, new Vector3(0, 2f, 0), Vector3.one, orbMat);
        var lightObj = new GameObject("Glow");
        lightObj.transform.SetParent(shrine.transform);
        lightObj.transform.localPosition = new Vector3(0, 2f, 0);
        var glow = lightObj.AddComponent<Light>();
        glow.type = LightType.Point; glow.range = 25; glow.color = new Color(0.4f, 0.9f, 1f); glow.shadows = LightShadows.None;
        var trig = shrine.AddComponent<SphereCollider>();
        trig.isTrigger = true; trig.radius = 4f; trig.center = new Vector3(0, 1, 0);
        var shrineComp = shrine.AddComponent<Shrine>();
        shrineComp.glow = glow; shrineComp.orb = orbObj.transform; shrineComp.pillars = pillarRenderers; shrineComp.spiritMat = orbMat;

        // 光の門(儀式のあとに出現)と、新ステージ「星の庭」
        Vector3 gardenOrigin = new Vector3(400, 60, 0);
        float portalZ = 11f;
        var portalPos = new Vector3(0, terrain.SampleHeight(new Vector3(0, 0, portalZ)), portalZ);
        var islandArrival = new Vector3(0, terrain.SampleHeight(new Vector3(0, 0, portalZ + 6f)) + 1.5f, portalZ + 6f);
        var portal = BuildPortal("Portal To Garden", portalPos, new Color(0.4f, 0.9f, 1f));
        portal.SetActive(false);
        var pcomp = portal.AddComponent<Portal>();
        pcomp.toGarden = true; pcomp.target = gardenOrigin + new Vector3(0, 1.5f, 6f); pcomp.yaw = 0f;
        shrineComp.portal = portal;
        BuildGarden(gardenOrigin, islandArrival, gm);

        // 夜空の星(夜だけ表示)
        var starsObj = new GameObject("Stars");
        var starMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")); starMat.SetColor("_BaseColor", Color.white);
        for (int i = 0; i < 350; i++)
        {
            var dir = Random.onUnitSphere; dir.y = Mathf.Abs(dir.y) * 0.9f + 0.05f; dir.Normalize();
            Prim(PrimitiveType.Sphere, starsObj.transform, dir * 100f, Vector3.one * Random.Range(0.4f, 0.9f), starMat);
        }
        dn.stars = starsObj.transform;

        // ----- 木(シンプル版/リアル版を品質で切替) -----
        var barkTex = Save(NoiseTex(new Color(0.2f, 0.13f, 0.07f), new Color(0.45f, 0.32f, 0.2f), 4f), "TexBark.asset");
        var barkNrm = NormalTex("NrmBark", 4f, 8f);
        var leafTex = Save(NoiseTex(new Color(0.12f, 0.32f, 0.1f), new Color(0.3f, 0.55f, 0.18f), 12f), "TexLeaf.asset");
        var leafNrm = NormalTex("NrmLeaf", 14f, 6f);
        var matTrunk = Lit(new Color(0.4f, 0.28f, 0.15f), 0.05f);
        var matLeaf = Lit(new Color(0.15f, 0.45f, 0.2f), 0.05f);
        var matBark = LitTex(barkTex, Color.white, 0.1f, barkNrm, new Vector2(1, 3), 1.2f);
        var leafMats = new[]
        {
            LitTex(leafTex, new Color(0.7f, 0.85f, 0.7f), 0.2f, leafNrm, new Vector2(3, 3)),
            LitTex(leafTex, new Color(0.9f, 1f, 0.8f), 0.2f, leafNrm, new Vector2(3, 3)),
            LitTex(leafTex, new Color(1f, 1f, 0.75f), 0.2f, leafNrm, new Vector2(3, 3)),
        };
        var trees = new GameObject("Trees");
        int made = 0, tries = 0;
        while (made < 160 && tries++ < 2000)
        {
            var pos = RandomPos(terrain, 14f, 95f);
            if (Mathf.Abs(pos.x - RiverX(pos.z)) < 15f) continue;
            made++;
            var t = new GameObject("Tree"); t.transform.SetParent(trees.transform); t.transform.position = pos;
            t.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360f), 0);
            float s = Random.Range(2.5f, 4f);
            var cap = t.AddComponent<CapsuleCollider>(); cap.center = new Vector3(0, 2, 0); cap.height = 4; cap.radius = 0.35f;
            var sph = t.AddComponent<SphereCollider>(); sph.center = new Vector3(0, 4.2f, 0); sph.radius = s * 0.5f;

            var simple = new GameObject("Simple"); simple.transform.SetParent(t.transform, false);
            Prim(PrimitiveType.Cylinder, simple.transform, new Vector3(0, 1.5f, 0), new Vector3(0.6f, 1.5f, 0.6f), matTrunk);
            Prim(PrimitiveType.Sphere, simple.transform, new Vector3(0, 4f, 0), new Vector3(s, s * 1.2f, s), matLeaf);

            var real = new GameObject("Real"); real.transform.SetParent(t.transform, false);
            Prim(PrimitiveType.Cylinder, real.transform, new Vector3(0, 1.0f, 0), new Vector3(0.7f, 1.0f, 0.7f), matBark);
            Prim(PrimitiveType.Cylinder, real.transform, new Vector3(0, 2.7f, 0), new Vector3(0.45f, 0.8f, 0.45f), matBark);
            for (int b = 0; b < 3; b++)
            {
                var br = Prim(PrimitiveType.Cylinder, real.transform, new Vector3(0, 3f, 0), new Vector3(0.12f, 0.9f, 0.12f), matBark);
                br.transform.localRotation = Quaternion.Euler(Random.Range(25f, 50f), b * 120f + Random.Range(-20f, 20f), 0);
                br.transform.localPosition += br.transform.up * 0.7f;
            }
            for (int l = 0; l < 9; l++)
            {
                float ls = s * Random.Range(0.4f, 0.65f);
                var off = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.2f, 1.2f), Random.Range(-1f, 1f)) * s * 0.38f;
                Prim(PrimitiveType.Sphere, real.transform, new Vector3(0, 4.1f, 0) + off,
                     new Vector3(ls, ls * Random.Range(0.8f, 1.1f), ls), leafMats[Random.Range(0, 3)]);
            }
            var qv = t.AddComponent<QualityVariant>(); qv.simple = simple; qv.real = real;
        }

        // ----- クリスタル -----
        var matCrystal = Lit(new Color(1f, 0.4f, 0.9f), 0.9f, true);
        int count = 8;
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2 / count + Random.Range(-0.3f, 0.3f);
            float dist = Random.Range(35f, 85f);
            var pos = new Vector3(Mathf.Cos(a) * dist, 0, Mathf.Sin(a) * dist);
            float rx = RiverX(pos.z);
            if (Mathf.Abs(pos.x - rx) < 10f) pos.x = rx + (pos.x >= rx ? 16f : -16f);
            pos.x = Mathf.Clamp(pos.x, -90f, 90f);
            pos.y = Mathf.Max(terrain.SampleHeight(pos), WaterInfo.Level) + 1.2f;
            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = "Crystal";
            c.transform.position = pos;
            c.transform.rotation = Quaternion.Euler(45, 0, 45);
            c.transform.localScale = Vector3.one * 0.7f;
            c.GetComponent<Renderer>().sharedMaterial = matCrystal;
            c.GetComponent<Collider>().isTrigger = true;
            var l = new GameObject("L"); l.transform.SetParent(c.transform, false);
            var lt = l.AddComponent<Light>(); lt.range = 6; lt.color = new Color(1f, 0.4f, 0.9f); lt.shadows = LightShadows.None;
            c.AddComponent<Crystal>();
        }
        gm.total = count;

        // ----- プレイヤー -----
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
        var camData = mainCam.GetUniversalAdditionalCameraData();
        camData.renderPostProcessing = false;

        const string path = "Assets/Scenes/Main.unity";
        if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
        EditorSceneManager.SaveScene(scene, path);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        AssetDatabase.SaveAssets();
        Debug.Log("Adventure world built: " + path);
    }

    // 弱めに発光するマテリアル(星の庭の足場パネル用。強すぎると白飛びする)
    static Material Soft(Color c, float k = 0.9f)
    {
        var m = Lit(c * 0.5f, 0.4f);
        m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * k);
        return m;
    }

    // 光の門(リング+光る面+トリガー)。root原点が足元
    static GameObject BuildPortal(string name, Vector3 pos, Color color)
    {
        var root = new GameObject(name);
        root.transform.position = pos;
        var mat = Soft(color, 1.4f);
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI * 2 / 16;
            var c = Prim(PrimitiveType.Cube, root.transform, new Vector3(Mathf.Cos(a) * 2.2f, 2.6f + Mathf.Sin(a) * 2.2f, 0), new Vector3(0.5f, 0.5f, 0.5f), mat);
            c.transform.localRotation = Quaternion.Euler(0, 0, a * Mathf.Rad2Deg + 45f);
        }
        var discMat = Soft(color, 0.7f);
        var disc = Prim(PrimitiveType.Cylinder, root.transform, new Vector3(0, 2.6f, 0), new Vector3(4.2f, 0.04f, 4.2f), discMat);
        disc.transform.localRotation = Quaternion.Euler(90, 0, 0);
        var lightObj = new GameObject("Light"); lightObj.transform.SetParent(root.transform, false);
        lightObj.transform.localPosition = new Vector3(0, 2.6f, 1f);
        var l = lightObj.AddComponent<Light>(); l.type = LightType.Point; l.range = 14; l.intensity = 4; l.color = color; l.shadows = LightShadows.None;
        var bc = root.AddComponent<BoxCollider>();
        bc.isTrigger = true; bc.size = new Vector3(3.6f, 4.8f, 1.6f); bc.center = new Vector3(0, 2.4f, 0);
        return root;
    }

    // 新ステージ「星の庭」: 夜空に浮かぶ光る足場を登り、頂の塔を目指す
    static void BuildGarden(Vector3 origin, Vector3 islandArrival, GameManager gm)
    {
        var root = new GameObject("Star Garden");
        root.transform.position = origin;
        var stone = Lit(new Color(0.16f, 0.17f, 0.24f), 0.3f);
        var panels = new[] { Soft(new Color(0.3f, 0.7f, 1f)), Soft(new Color(0.7f, 0.4f, 1f)), Soft(new Color(0.3f, 1f, 0.8f)) };
        var starMat = Lit(new Color(1f, 0.85f, 0.3f), 0.9f, true);

        void Platform(Vector3 center, Vector3 size, int i, bool light)
        {
            var p = Prim(PrimitiveType.Cube, root.transform, center - new Vector3(0, size.y / 2, 0) - origin, size, stone, true);
            Prim(PrimitiveType.Cube, root.transform, center - origin + new Vector3(0, 0.03f, 0), new Vector3(size.x - 0.8f, 0.06f, size.z - 0.8f), panels[i % 3]);
            if (light)
            {
                var lo = new GameObject("L"); lo.transform.SetParent(root.transform, false);
                lo.transform.position = center + Vector3.up * 3f;
                var lt = lo.AddComponent<Light>(); lt.range = 14; lt.intensity = 2.5f; lt.color = new Color(0.6f, 0.8f, 1f); lt.shadows = LightShadows.None;
            }
        }

        // 出発の大きな足場(上面が origin の高さ)
        Platform(origin, new Vector3(24, 2, 24), 0, true);

        // 螺旋状に上る足場(段差1m・隙間3m)
        var pos = origin;
        int starCount = 0;
        for (int i = 1; i <= 12; i++)
        {
            float a = i * 0.28f;
            float dist = i == 1 ? 19f : 11f;
            pos += new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * dist + Vector3.up * 1f;
            Platform(pos, new Vector3(8, 1, 8), i, i % 3 == 0);
            if (i == 3 || i == 5 || i == 7 || i == 9 || i == 11 || i == 12)
            {
                var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
                s.name = "Star Shard"; s.transform.SetParent(root.transform);
                s.transform.position = pos + Vector3.up * 1.6f;
                s.transform.rotation = Quaternion.Euler(45, 0, 45); s.transform.localScale = Vector3.one * 0.7f;
                s.GetComponent<Renderer>().sharedMaterial = starMat;
                s.GetComponent<Collider>().isTrigger = true;
                s.AddComponent<Crystal>().star = true;
                starCount++;
            }
        }
        gm.starTotal = starCount;

        // 頂の広場・星の塔・帰りの門
        float ta = 13 * 0.28f;
        var top = pos + new Vector3(Mathf.Sin(ta), 0, Mathf.Cos(ta)) * 17f + Vector3.up * 1f;
        Platform(top, new Vector3(20, 1, 20), 13, true);
        var tower = Prim(PrimitiveType.Cube, root.transform, top - origin + new Vector3(0, 4f, 0), new Vector3(1.6f, 8f, 1.6f), starMat);
        tower.transform.localRotation = Quaternion.Euler(0, 45, 0);
        var trig = new GameObject("Obelisk"); trig.transform.SetParent(root.transform, false);
        trig.transform.position = top + Vector3.up * 3f;
        var tb = trig.AddComponent<BoxCollider>(); tb.isTrigger = true; tb.size = new Vector3(6, 8, 6);
        trig.AddComponent<Obelisk>();

        var back = BuildPortal("Portal To Island", top + new Vector3(7f, 0, 0), new Color(1f, 0.8f, 0.4f));
        back.transform.SetParent(root.transform, true);
        var bp = back.AddComponent<Portal>();
        bp.toGarden = false; bp.target = islandArrival; bp.yaw = 0f;
    }

    static Vector3 RandomPos(Terrain t, float min, float max)
    {
        float a = Random.value * Mathf.PI * 2, d = Random.Range(min, max);
        var p = new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d);
        p.y = t.SampleHeight(p);
        return p;
    }
}
