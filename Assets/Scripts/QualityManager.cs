using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// グラフィック品質 1:シンプル・影なし / 2:シンプル・影あり / 3:リアル・影あり
// URPアセットを画質ごとに差し替え、見た目(地形テクスチャ・水・木・後処理)を切り替える
public class QualityManager : MonoBehaviour
{
    public static event Action<int> Changed;
    const string Key = "GraphicsLevel";
    static int level = -1;
    public static int Level
    {
        get { if (level < 0) level = Mathf.Clamp(PlayerPrefs.GetInt(Key, 2), 1, 3); return level; }
    }

    public UniversalRenderPipelineAsset[] pipelines;   // [0]=品質1 [1]=品質2 [2]=品質3
    public Terrain terrain;
    public TerrainLayer[] layersSimple, layersReal;
    public Renderer water;
    public Material waterSimple, waterReal;
    public Light sun;

    Material waterRealInst;

    void Awake() { waterRealInst = new Material(waterReal); }

    void Start() { Apply(Level); }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1)) Apply(1);
        if (Input.GetKeyDown(KeyCode.Alpha2)) Apply(2);
        if (Input.GetKeyDown(KeyCode.Alpha3)) Apply(3);
        // リアル水面は流れるように見せる
        if (waterRealInst)
        {
            var o = new Vector2(Time.time * 0.004f, -Time.time * 0.03f);
            waterRealInst.SetTextureOffset("_BaseMap", o);
            waterRealInst.SetTextureOffset("_BumpMap", o * 1.7f);
        }
    }

    public void Apply(int l)
    {
        level = Mathf.Clamp(l, 1, 3);
        PlayerPrefs.SetInt(Key, level);
        bool shadows = level >= 2, real = level == 3;

        if (pipelines != null && pipelines.Length >= level) QualitySettings.renderPipeline = pipelines[level - 1];
        if (sun) sun.shadows = shadows ? LightShadows.Soft : LightShadows.None;

        if (terrain)
        {
            terrain.terrainData.terrainLayers = real ? layersReal : layersSimple;
            terrain.detailObjectDistance = real ? 90f : 0f;   // 草
            terrain.heightmapPixelError = real ? 5f : 30f;
        }
        if (water) water.sharedMaterial = real ? waterRealInst : waterSimple;

        var cam = Camera.main;
        if (cam)
        {
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = real;
            data.renderShadows = shadows;
            data.antialiasing = real ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
            data.antialiasingQuality = AntialiasingQuality.High;
            data.renderPostProcessing = real;
        }

        Changed?.Invoke(level);
    }
}
