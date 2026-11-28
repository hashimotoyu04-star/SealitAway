using System.IO;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class MakePedestal : MonoBehaviour
{
    [Header("参照")]
    [SerializeField] private Material stoneMaterial;
    [SerializeField] private Texture2D glyphTexture;
    [SerializeField] private string pedestalLayerName = "Pedestal";

    [Header("配置・サイズ設定")]
    [SerializeField] private Vector3 pedestalPosition = new Vector3(0f, 0f, 1.0f);
    [SerializeField] private float width = 0.75f;
    [SerializeField] private float height = 0.65f;
    [SerializeField] private float depth = 0.75f;

    [Header("上面ライト設定（台座注視時に点灯）")]
    [SerializeField] private Color topLightColor = new Color(0.85f, 0.92f, 1.0f);
    [SerializeField] private float activeLightIntensity = 3.5f;
    [SerializeField] private float idleLightIntensity = 0f;

    [Header("古代文字（石碑面）設定")]
    [SerializeField] private bool textOnTop = true;
    [SerializeField] private Color glyphColor = new Color(0.55f, 0.85f, 1.0f, 1f);
    [SerializeField] private float glyphEmission = 1.2f;

    [Header("古代文字の自動生成・保存設定")]
    [SerializeField] private string saveAssetPath = "Assets/_Project/Textures/AncientGlyph.png";
    [SerializeField] private int gridCount = 10;
    [SerializeField] private int randomSeed = 42;

    private Material runtimeGlyphMat;
    private Light topLight;

    private void Start()
    {
        BuildPedestal();
    }

    private void Update()
    {
        if (topLight == null)
        {
            topLight = GetComponentInChildren<Light>();
        }
        if (topLight == null || GameStateManager.Instance == null) return;

        bool isLooking = GameStateManager.Instance.IsLookingAtPedestal;
        float targetIntensity = isLooking ? activeLightIntensity : idleLightIntensity;
        topLight.intensity = Mathf.Lerp(topLight.intensity, targetIntensity, Time.deltaTime * 15f);
        topLight.enabled = topLight.intensity > 0.01f;
    }

    [ContextMenu("Build Pedestal")]
    public void BuildPedestal()
    {
#if UNITY_EDITOR
        if (glyphTexture == null) GenerateAndSaveGlyphPNG();
#endif
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        GameObject root = new GameObject("Pedestal_Root");
        root.transform.SetParent(transform);
        root.transform.localPosition = pedestalPosition;
        root.transform.localRotation = Quaternion.identity;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "PedestalBody";
        body.transform.SetParent(root.transform);
        body.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
        body.transform.localScale = new Vector3(width, height, depth);

        MeshRenderer bodyMr = body.GetComponent<MeshRenderer>();
        if (stoneMaterial != null) bodyMr.sharedMaterial = stoneMaterial;
        bodyMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        bodyMr.receiveShadows = false;

        if (glyphTexture != null) CreateGlyphFace(root.transform);
        CreateTopLight(root.transform);
        ApplyPedestalLayer(root);
    }

#if UNITY_EDITOR
    [ContextMenu("Regenerate Glyph PNG (文字画像を再生成)")]
    public void GenerateAndSaveGlyphPNG()
    {
        Texture2D tex = GenerateAncientTextTexture(512, gridCount, randomSeed);
        byte[] pngData = tex.EncodeToPNG();
        DestroyImmediate(tex);

        string directory = Path.GetDirectoryName(saveAssetPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllBytes(saveAssetPath, pngData);
        AssetDatabase.Refresh();

        TextureImporter importer = AssetImporter.GetAtPath(saveAssetPath) as TextureImporter;
        if (importer != null)
        {
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }

        glyphTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(saveAssetPath);
        EditorUtility.SetDirty(this);
    }
#endif

    private void CreateTopLight(Transform parent)
    {
        GameObject lightObj = new GameObject("PedestalTopLight");
        lightObj.transform.SetParent(parent);
        lightObj.transform.localPosition = new Vector3(0f, height + 0.85f, 0f);
        lightObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

        topLight = lightObj.AddComponent<Light>();
        topLight.type = LightType.Spot;
        topLight.color = topLightColor;
        topLight.intensity = activeLightIntensity;
        topLight.range = 1.6f;
        topLight.spotAngle = 55f;
        topLight.innerSpotAngle = 35f;
        topLight.shadows = LightShadows.None;

        int layerIndex = LayerMask.NameToLayer(pedestalLayerName);
        if (layerIndex != -1) topLight.cullingMask = 1 << layerIndex;
    }

    private void ApplyPedestalLayer(GameObject target)
    {
        int layerIndex = LayerMask.NameToLayer(pedestalLayerName);
        if (layerIndex == -1)
        {
            Debug.LogWarning($"レイヤー '{pedestalLayerName}' が見つかりません。");
            return;
        }
        SetLayerRecursively(target, layerIndex);
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform) SetLayerRecursively(child.gameObject, layer);
    }

    private void CreateGlyphFace(Transform parent)
    {
        GameObject face = GameObject.CreatePrimitive(PrimitiveType.Quad);
        face.name = "AncientGlyphFace";
        face.transform.SetParent(parent);
        DestroyImmediate(face.GetComponent<Collider>());

        float margin = 0.86f;
        if (textOnTop)
        {
            face.transform.localPosition = new Vector3(0f, height + 0.002f, 0f);
            face.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            face.transform.localScale = new Vector3(width * margin, depth * margin, 1f);
        }
        else
        {
            face.transform.localPosition = new Vector3(0f, height * 0.5f, -depth * 0.5f - 0.002f);
            face.transform.localRotation = Quaternion.identity;
            face.transform.localScale = new Vector3(width * margin, height * margin, 1f);
        }

        MeshRenderer mr = face.GetComponent<MeshRenderer>();
        mr.sharedMaterial = GetGlyphMaterial();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
    }

    private Material GetGlyphMaterial()
    {
        if (runtimeGlyphMat == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            runtimeGlyphMat = new Material(shader);

            if (runtimeGlyphMat.HasProperty("_Surface"))
            {
                runtimeGlyphMat.SetFloat("_Surface", 1f);
                runtimeGlyphMat.SetOverrideTag("RenderType", "Transparent");
                runtimeGlyphMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                runtimeGlyphMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                runtimeGlyphMat.SetInt("_ZWrite", 0);
                runtimeGlyphMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                runtimeGlyphMat.renderQueue = 3000;
            }
            else
            {
                runtimeGlyphMat.SetFloat("_Mode", 3f);
                runtimeGlyphMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                runtimeGlyphMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                runtimeGlyphMat.SetInt("_ZWrite", 0);
                runtimeGlyphMat.EnableKeyword("_ALPHABLEND_ON");
                runtimeGlyphMat.renderQueue = 3000;
            }
            runtimeGlyphMat.EnableKeyword("_EMISSION");
        }

        runtimeGlyphMat.mainTexture = glyphTexture;
        runtimeGlyphMat.SetColor("_EmissionColor", glyphColor * glyphEmission);
        runtimeGlyphMat.color = glyphColor;
        return runtimeGlyphMat;
    }

#if UNITY_EDITOR
    private Texture2D GenerateAncientTextTexture(int texSize, int cells, int seed)
    {
        Texture2D tex = new Texture2D(texSize, texSize, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[texSize * texSize];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.clear;

        Random.State oldState = Random.state;
        Random.InitState(seed);

        int cellSize = texSize / cells;
        int pad = Mathf.Max(4, cellSize / 6);

        for (int gx = 0; gx < cells; gx++)
        {
            for (int gy = 0; gy < cells; gy++)
            {
                int x0 = gx * cellSize + pad;
                int y0 = gy * cellSize + pad;
                int x1 = (gx + 1) * cellSize - pad;
                int y1 = (gy + 1) * cellSize - pad;
                int xm = (x0 + x1) / 2;
                int ym = (y0 + y1) / 2;

                int strokes = Random.Range(3, 6);
                for (int s = 0; s < strokes; s++)
                {
                    switch (Random.Range(0, 8))
                    {
                        case 0: DrawLine(pixels, texSize, x0, y1, x1, y1, 2); break;
                        case 1: DrawLine(pixels, texSize, x0, y0, x1, y0, 2); break;
                        case 2: DrawLine(pixels, texSize, x0, ym, x1, ym, 2); break;
                        case 3: DrawLine(pixels, texSize, x0, y0, x0, y1, 2); break;
                        case 4: DrawLine(pixels, texSize, x1, y0, x1, y1, 2); break;
                        case 5: DrawLine(pixels, texSize, xm, y0, xm, y1, 2); break;
                        case 6: DrawLine(pixels, texSize, x0, y0, x1, y1, 2); break;
                        case 7: DrawLine(pixels, texSize, x0, y1, x1, y0, 2); break;
                    }
                }
            }
        }

        Random.state = oldState;
        tex.SetPixels(pixels);
        tex.Apply();
        return tex;
    }

    private void DrawLine(Color[] pixels, int size, int x0, int y0, int x1, int y1, int thickness)
    {
        int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
        for (int i = 0; i <= steps; i++)
        {
            float t = steps == 0 ? 0f : (float)i / steps;
            int cx = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
            int cy = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));

            for (int dx = -thickness / 2; dx <= thickness / 2; dx++)
            {
                for (int dy = -thickness / 2; dy <= thickness / 2; dy++)
                {
                    int px = cx + dx;
                    int py = cy + dy;
                    if (px >= 0 && px < size && py >= 0 && py < size)
                    {
                        pixels[py * size + px] = Color.white;
                    }
                }
            }
        }
    }
#endif
}