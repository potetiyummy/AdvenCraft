using System;
using UnityEngine;

// グラフィック品質 1:シンプル・影なし / 2:シンプル・影あり / 3:リアル・影あり
public class QualityManager : MonoBehaviour
{
    public static event Action<int> Changed;
    const string Key = "GraphicsLevel";
    static int level = -1;
    public static int Level
    {
        get { if (level < 0) level = Mathf.Clamp(PlayerPrefs.GetInt(Key, 2), 1, 3); return level; }
    }

    public Terrain terrain;
    public Material terrainSimple, terrainReal;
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
        if (waterRealInst) waterRealInst.mainTextureOffset = new Vector2(Time.time * 0.004f, -Time.time * 0.03f);
    }

    public void Apply(int l)
    {
        level = Mathf.Clamp(l, 1, 3);
        PlayerPrefs.SetInt(Key, level);
        bool shadows = level >= 2, real = level == 3;

        QualitySettings.shadows = shadows ? ShadowQuality.All : ShadowQuality.Disable;
        QualitySettings.shadowResolution = real ? ShadowResolution.VeryHigh : ShadowResolution.Medium;
        QualitySettings.shadowDistance = real ? 150f : 70f;
        QualitySettings.antiAliasing = real ? 4 : (level == 2 ? 2 : 0);
        QualitySettings.anisotropicFiltering = real ? AnisotropicFiltering.ForceEnable : AnisotropicFiltering.Disable;
        QualitySettings.pixelLightCount = real ? 8 : 2;
        if (sun) sun.shadows = shadows ? LightShadows.Soft : LightShadows.None;

        if (terrain)
        {
            terrain.materialTemplate = real ? terrainReal : terrainSimple;
            terrain.detailObjectDistance = real ? 90f : 0f;   // 草
            terrain.heightmapPixelError = real ? 5f : 30f;
        }
        if (water) water.sharedMaterial = real ? waterRealInst : waterSimple;
        if (Camera.main) Camera.main.allowHDR = real;

        Changed?.Invoke(level);
    }
}
