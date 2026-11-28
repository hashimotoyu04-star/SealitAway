using UnityEditor;
using UnityEngine;

public class CircularCobblestoneBuilder
{
    [MenuItem("Tools/Build 3D Circular Cobblestone Floor")]
    public static void Build()
    {
        // 既存のオブジェクトがあれば誤って重複しないよう確認
        GameObject root = new GameObject("CircularCobblestoneFloor");
        Undo.RegisterCreatedObjectUndo(root, "Build Circular Cobblestone Floor");

        // 設定パラメータ
        int totalRings = 16;          // 全体のリング数（増やすほど遠くまで石畳が広がる）
        int glowRingCount = 4;        // 内側から何リング目まで隙間を光らせるか（ここが光の境界になる）
        float startRadius = 0.27f;    // 一番内側の石の開始半径
        float ringThickness = 0.44f;  // 1リングあたりの石の奥行き
        float ringGap = 0.032f;       // リング間の目地幅
        float stoneGap = 0.032f;      // 石同士の横の目地幅
        float stoneHeight = 0.045f;

        float maxOuterRadius = startRadius + totalRings * (ringThickness + ringGap);
        float glowOuterRadius = startRadius + glowRingCount * (ringThickness + ringGap) - (ringGap * 0.5f);

        // 1. 外側全体をカバーする「光らない暗い目地（土・モルタル）」のベース円盤
        GameObject darkBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        darkBase.name = "DarkGrooveBase";
        darkBase.transform.SetParent(root.transform);
        darkBase.transform.localPosition = new Vector3(0f, 0.004f, 0f);
        darkBase.transform.localScale = new Vector3(maxOuterRadius * 2f, 0.004f, maxOuterRadius * 2f);
        Object.DestroyImmediate(darkBase.GetComponent<Collider>());

        Material darkGrooveMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (darkGrooveMat.shader == null) darkGrooveMat = new Material(Shader.Find("Standard"));
        darkGrooveMat.name = "DarkGroove_Mat";
        darkGrooveMat.color = new Color(0.08f, 0.09f, 0.10f); // 光らない暗い目地の色
        darkGrooveMat.SetFloat("_Smoothness", 0.1f);
        darkBase.GetComponent<Renderer>().sharedMaterial = darkGrooveMat;

        // 2. 一定範囲内（glowRingCount の内側）だけ光るベース円盤
        GameObject glowBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        glowBase.name = "GlowGrooveBase";
        glowBase.transform.SetParent(root.transform);
        glowBase.transform.localPosition = new Vector3(0f, 0.006f, 0f); // DarkGrooveBaseより2mmだけ上に配置
        glowBase.transform.localScale = new Vector3(glowOuterRadius * 2f, 0.005f, glowOuterRadius * 2f);
        Object.DestroyImmediate(glowBase.GetComponent<Collider>());

        Material glowMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (glowMat.shader == null) glowMat = new Material(Shader.Find("Standard"));
        glowMat.name = "GrooveGlow_Mat";
        glowMat.color = new Color(1f, 0.75f, 0.3f);
        glowMat.EnableKeyword("_EMISSION");
        glowMat.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.25f) * 3.5f);
        glowBase.GetComponent<Renderer>().sharedMaterial = glowMat;

        // 3. 石畳用のマテリアル
        Material stoneMat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        if (stoneMat.shader == null) stoneMat = new Material(Shader.Find("Standard"));
        stoneMat.name = "CircularStone_Mat";
        stoneMat.color = new Color(0.28f, 0.31f, 0.33f);
        stoneMat.SetFloat("_Smoothness", 0.25f);

        // 4. 中心の丸い要石（キーストーン）
        GameObject centerStone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        centerStone.name = "CenterKeystone";
        centerStone.transform.SetParent(root.transform);
        centerStone.transform.localPosition = new Vector3(0f, 0.025f, 0f);
        float centerDiameter = (startRadius - ringGap) * 2f;
        centerStone.transform.localScale = new Vector3(centerDiameter, 0.025f, centerDiameter);
        centerStone.GetComponent<Renderer>().sharedMaterial = stoneMat;
        Object.DestroyImmediate(centerStone.GetComponent<Collider>());

        // 5. 内側から外側まで同心円状に扇形（台形）石板を敷き詰める
        for (int r = 0; r < totalRings; r++)
        {
            GameObject ringParent = new GameObject($"StoneRing_{r + 1}");
            ringParent.transform.SetParent(root.transform);

            float rIn = startRadius + r * (ringThickness + ringGap);
            float rOut = rIn + ringThickness;
            float midRadius = (rIn + rOut) * 0.5f;

            // どのリングでも石の横幅がおおよそ均一（約0.42m前後）になるよう個数を自動計算
            float circumference = 2f * Mathf.PI * midRadius;
            int count = Mathf.Max(8, Mathf.RoundToInt(circumference / 0.44f));
            float sectorAngleRad = (2f * Mathf.PI) / count;

            float innerHalfWidth = Mathf.Max(0.02f, (rIn * sectorAngleRad - stoneGap) * 0.5f);
            float outerHalfWidth = Mathf.Max(0.03f, (rOut * sectorAngleRad - stoneGap) * 0.5f);

            Mesh wedgeMesh = CreateWedgeStoneMesh(innerHalfWidth, outerHalfWidth, ringThickness, stoneHeight, 0.008f);
            wedgeMesh.name = $"WedgeStoneMesh_Ring{r + 1}";

            for (int i = 0; i < count; i++)
            {
                float angleDeg = (360f / count) * (i + (r % 2 == 0 ? 0f : 0.5f));
                float angleRad = angleDeg * Mathf.Deg2Rad;

                GameObject stone = new GameObject($"Stone_{r + 1}_{i + 1}");
                stone.transform.SetParent(ringParent.transform);

                MeshFilter mf = stone.AddComponent<MeshFilter>();
                mf.sharedMesh = wedgeMesh;
                MeshRenderer mr = stone.AddComponent<MeshRenderer>();
                mr.sharedMaterial = stoneMat;

                float heightJitter = Random.Range(-0.003f, 0.003f);
                float tiltX = Random.Range(-1.0f, 1.0f);
                float tiltZ = Random.Range(-1.0f, 1.0f);

                Vector3 pos = new Vector3(Mathf.Sin(angleRad) * midRadius, heightJitter, Mathf.Cos(angleRad) * midRadius);
                stone.transform.localPosition = pos;
                stone.transform.localRotation = Quaternion.Euler(tiltX, angleDeg, tiltZ);
            }
        }

        // 6. プレイヤー歩行用のフラットな当たり判定
        BoxCollider floorCollider = root.AddComponent<BoxCollider>();
        floorCollider.center = new Vector3(0f, 0.02f, 0f);
        floorCollider.size = new Vector3(maxOuterRadius * 2f, 0.04f, maxOuterRadius * 2f);

        Selection.activeGameObject = root;
        Debug.Log($"円形石畳フロアを生成しました（全{totalRings}リング中、内側{glowRingCount}リングが発光）");
    }

    private static Mesh CreateWedgeStoneMesh(float innerHalfW, float outerHalfW, float depth, float height, float bevel)
    {
        float halfD = depth * 0.5f;
        float topY = height;
        float midY = height - bevel;

        Vector3[] v = new Vector3[12];
        v[0] = new Vector3(-innerHalfW, 0f, -halfD);
        v[1] = new Vector3( innerHalfW, 0f, -halfD);
        v[2] = new Vector3( outerHalfW, 0f,  halfD);
        v[3] = new Vector3(-outerHalfW, 0f,  halfD);

        v[4] = new Vector3(-innerHalfW, midY, -halfD);
        v[5] = new Vector3( innerHalfW, midY, -halfD);
        v[6] = new Vector3( outerHalfW, midY,  halfD);
        v[7] = new Vector3(-outerHalfW, midY,  halfD);

        float bIn = Mathf.Min(bevel, innerHalfW * 0.3f);
        float bOut = Mathf.Min(bevel, outerHalfW * 0.3f);
        float bD = Mathf.Min(bevel, halfD * 0.3f);
        v[8]  = new Vector3(-innerHalfW + bIn,  topY, -halfD + bD);
        v[9]  = new Vector3( innerHalfW - bIn,  topY, -halfD + bD);
        v[10] = new Vector3( outerHalfW - bOut, topY,  halfD - bD);
        v[11] = new Vector3(-outerHalfW + bOut, topY,  halfD - bD);

        int[] tris = new int[]
        {
            8, 11, 10,  8, 10, 9,
            4, 8, 9,    4, 9, 5,
            5, 9, 10,   5, 10, 6,
            6, 10, 11,  6, 11, 7,
            7, 11, 8,   7, 8, 4,
            0, 4, 5,    0, 5, 1,
            1, 5, 6,    1, 6, 2,
            2, 6, 7,    2, 7, 3,
            3, 7, 4,    3, 4, 0,
            0, 1, 2,    0, 2, 3
        };

        Vector2[] uvs = new Vector2[12];
        for (int i = 0; i < 12; i++)
        {
            uvs[i] = new Vector2(v[i].x + 0.5f, v[i].z + 0.5f);
        }

        Mesh mesh = new Mesh();
        mesh.vertices = v;
        mesh.triangles = tris;
        mesh.uv = uvs;
        mesh.RecalculateNormals();
        return mesh;
    }
}