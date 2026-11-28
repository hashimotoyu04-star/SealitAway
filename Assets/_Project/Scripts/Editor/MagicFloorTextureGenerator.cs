using System.IO;
using UnityEditor;
using UnityEngine;

public class MagicFloorTextureGenerator
{
    [MenuItem("Tools/Generate Magic Circle Texture")]
    public static void Generate()
    {
        int size = 1024;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
        float maxR = size * 0.48f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 p = new Vector2(x, y) - center;
                float dist = p.magnitude / maxR; // 0(中心) ～ 1(外周)
                float angle = Mathf.Atan2(p.y, p.x); // -PI ～ PI

                if (dist > 1.0f)
                {
                    tex.SetPixel(x, y, Color.black);
                    continue;
                }

                float glow = 0f;

                // 1. 同心円の光のリング（複数）
                float[] rings = { 0.18f, 0.36f, 0.52f, 0.68f, 0.85f, 0.96f };
                float[] widths = { 0.015f, 0.012f, 0.022f, 0.014f, 0.025f, 0.010f };
                for (int i = 0; i < rings.Length; i++)
                {
                    float d = Mathf.Abs(dist - rings[i]);
                    if (d < widths[i])
                    {
                        glow = Mathf.Max(glow, 1f - (d / widths[i]));
                    }
                }

                // 2. 放射状の石の目地・幾何学ライン
                float spoke12 = Mathf.Abs(Mathf.Sin(angle * 6f));
                if (dist > 0.18f && dist < 0.85f && spoke12 < 0.03f)
                {
                    glow = Mathf.Max(glow, 0.75f);
                }

                // 3. ルーン文字風の装飾パターン（リングの間）
                if ((dist > 0.38f && dist < 0.50f) || (dist > 0.70f && dist < 0.83f))
                {
                    float runeWave = Mathf.Sin(angle * 24f) * Mathf.Cos(dist * 90f);
                    if (runeWave > 0.45f)
                    {
                        glow = Mathf.Max(glow, 0.9f);
                    }
                }

                // 4. 中心の太陽のような強い輝き
                if (dist < 0.16f)
                {
                    glow = Mathf.Max(glow, 1f - (dist / 0.16f));
                }

                // 黒背景に白のグレースケールで出力（色はマテリアルのEmissionで自由に変更可能）
                tex.SetPixel(x, y, new Color(glow, glow, glow, 1f));
            }
        }

        tex.Apply();
        byte[] pngData = tex.EncodeToPNG();
        string path = "Assets/MagicCircle_Tex.png";
        File.WriteAllBytes(path, pngData);
        AssetDatabase.Refresh();
        Debug.Log("魔法陣テクスチャを生成しました: " + path);
    }
}