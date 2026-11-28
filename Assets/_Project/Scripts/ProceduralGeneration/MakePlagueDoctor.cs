using System.Collections.Generic;
using UnityEngine;

public class MakePlagueDoctor : MonoBehaviour{
    public enum HandPropType{
        Lantern,
        Staff,
        Both,
        None
    }

    [Header("サイズ設定")]
    [SerializeField] private float totalHeight = 1.95f;
    [SerializeField] private float lowerBottomRadius = 0.54f; // ロングコート裾の半径
    [SerializeField] private float lowerTopRadius = 0.34f;    // ウエスト付近の半径
    [SerializeField] private float upperBottomRadius = 0.34f; // 上半身下部の半径
    [SerializeField] private float upperTopRadius = 0.22f;    // 首・襟元の半径

    [Header("仮面・くちばし・モンスターの目設定")]
    [SerializeField] private float maskRoundness = 1.08f;     // 仮面の丸み・膨らみ具合
    [SerializeField] private float maskCoverage = 0.62f;      // 顔を覆う範囲（0.5〜0.75がおすすめ）
    [SerializeField] private float beakLength = 0.26f;        // くちばしの長さ
    [SerializeField] private float beakBaseRadius = 0.056f;   // くちばし根本の半径
    [SerializeField] private float beakDroop = 0.095f;       // 先端が下へ垂れる量
    [SerializeField] private float eyeSize = 0.034f;          // 目・ゴーグル枠のサイズ
    [SerializeField] private float eyeAngleX = 0.36f;         // 目の左右の広がり具合
    [SerializeField] private float eyeSurfaceOffset = 0.012f; // 仮面表面から前へ出す量
    [SerializeField] private bool eyeGlow = true;             // 暗闇で薄く光らせるか
    [SerializeField] private Color eyeGlowColor = new Color(0.55f, 0.85f, 1.0f, 1f);
    [SerializeField] private float eyeGlowIntensity = 0.65f;  // 薄く光らせる強さ

    [Header("持ち物・装飾設定")]
    [SerializeField] private HandPropType handProp = HandPropType.Both;
    [SerializeField] private bool showButtons = true;
    [SerializeField] private bool showBelt = true;
    [SerializeField] private bool showShoulderCape = true;
    [SerializeField] private Color lanternGlowColor = new Color(1.0f, 0.72f, 0.32f, 1f);
    [SerializeField] private float lanternEmissionIntensity = 1.6f;

    [Header("Material")]
    [SerializeField] private Color coatColor = new Color(0.08f, 0.08f, 0.09f, 1f);
    [SerializeField] private float coatSmoothness = 0.65f; // つるっとした黒コート・帽子のツヤ
    [SerializeField] private Color maskColor = new Color(0.88f, 0.87f, 0.85f, 1f); // 白っぽい仮面・くちばし
    [SerializeField] private float maskSmoothness = 0.35f;
    [SerializeField] private Color eyeSocketColor = new Color(0.015f, 0.015f, 0.02f, 1f);
    [SerializeField] private Color goggleFrameColor = new Color(0.20f, 0.17f, 0.14f, 1f);
    [SerializeField] private Color goldColor = new Color(0.76f, 0.58f, 0.22f, 1f);
    [SerializeField] private float goldSmoothness = 0.75f;
    [SerializeField] private float goldMetallic = 0.8f;

    private Material coatMat;
    private Material maskMat;
    private Material eyeSocketMat;
    private Material goggleFrameMat;
    private Material monsterEyeMat;
    private Material goldMat;
    private Material lanternGlassMat;

    void Start(){
        BuildPlagueDoctor();
    }

    [ContextMenu("Build Plague Doctor")]
    public void BuildPlagueDoctor(){
        for (int i = transform.childCount - 1; i >= 0; i--){
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        BuildMaterials();

        GameObject root = new GameObject("PlagueDoctor_Root");
        root.transform.SetParent(transform);
        root.transform.localPosition = Vector3.zero;
        root.transform.localRotation = Quaternion.identity;

        float lowerHeight = totalHeight * 0.48f;
        float upperHeight = totalHeight * 0.24f;
        float headRadius = Mathf.Max(0.15f, upperTopRadius * 0.75f);

        // 1. 下半身（裾が広がるロングコート）
        CreateFrustumObject(
            "Coat_Lower_Frustum",
            root.transform,
            Vector3.zero,
            lowerBottomRadius,
            lowerTopRadius,
            lowerHeight,
            coatMat
        );

        // 2. 上半身（コート上部）
        Vector3 upperPos = new Vector3(0f, lowerHeight, 0f);
        CreateFrustumObject(
            "Coat_Upper_Frustum",
            root.transform,
            upperPos,
            upperBottomRadius,
            upperTopRadius,
            upperHeight,
            coatMat
        );

        // 立ち襟
        CreatePrimitivePart(
            "Collar_Stand",
            PrimitiveType.Cylinder,
            root.transform,
            new Vector3(0f, lowerHeight + upperHeight + 0.03f, 0f),
            Quaternion.identity,
            new Vector3(upperTopRadius * 1.45f, 0.06f, upperTopRadius * 1.45f),
            coatMat
        );

        // 肩のケープ
        if (showShoulderCape){
            CreateFrustumObject(
                "Shoulder_Cape",
                root.transform,
                new Vector3(0f, lowerHeight + upperHeight * 0.52f, 0f),
                upperBottomRadius * 1.48f,
                upperTopRadius * 1.15f,
                upperHeight * 0.45f,
                coatMat
            );
        }

        // ウエストベルト
        if (showBelt){
            float beltY = lowerHeight - 0.05f;
            float beltRadius = Mathf.Lerp(lowerBottomRadius, lowerTopRadius, 0.85f) * 1.03f;
            CreatePrimitivePart(
                "Waist_Belt",
                PrimitiveType.Cylinder,
                root.transform,
                new Vector3(0f, beltY, 0f),
                Quaternion.identity,
                new Vector3(beltRadius * 2f, 0.09f, beltRadius * 2f),
                coatMat
            );
        }

        // 前面の金ボタン列
        if (showButtons){
            int buttonCount = 6;
            for (int i = 0; i < buttonCount; i++){
                float t = (float)i / (buttonCount - 1);
                float y = Mathf.Lerp(lowerHeight * 0.35f, lowerHeight + upperHeight * 0.82f, t);
                float radiusAtY = y < lowerHeight
                    ? Mathf.Lerp(lowerBottomRadius, lowerTopRadius, y / lowerHeight)
                    : Mathf.Lerp(upperBottomRadius, upperTopRadius, (y - lowerHeight) / upperHeight);
                float zFront = radiusAtY + 0.01f;

                CreatePrimitivePart(
                    $"Coat_Button_L_{i}",
                    PrimitiveType.Sphere,
                    root.transform,
                    new Vector3(-0.045f, y, zFront),
                    Quaternion.identity,
                    Vector3.one * 0.028f,
                    goldMat
                );
                CreatePrimitivePart(
                    $"Coat_Button_R_{i}",
                    PrimitiveType.Sphere,
                    root.transform,
                    new Vector3(0.045f, y, zFront),
                    Quaternion.identity,
                    Vector3.one * 0.028f,
                    goldMat
                );
            }
        }

        // 3. 頭部・丸みのある仮面・垂れるくちばし・モンスターの目・帽子
        Vector3 headCenter = new Vector3(0f, lowerHeight + upperHeight + headRadius * 0.92f, 0.02f);
        Transform headRoot = new GameObject("Head_Root").transform;
        headRoot.SetParent(root.transform);
        headRoot.localPosition = headCenter;
        headRoot.localRotation = Quaternion.identity;

        // 黒いフード・頭部のベース
        CreatePrimitivePart(
            "Head_Hood",
            PrimitiveType.Sphere,
            headRoot,
            new Vector3(0f, 0.01f, -0.015f),
            Quaternion.identity,
            Vector3.one * (headRadius * 1.92f),
            coatMat
        );

        // 丸みを帯びたシェル状の仮面
        float maskRadius = headRadius * 1.02f * Mathf.Max(0.85f, maskRoundness);
        CreateRoundedMaskShell(
            "Mask_Shell",
            headRoot,
            new Vector3(0f, -0.005f, 0.005f),
            maskRadius,
            Mathf.Clamp(maskCoverage, 0.45f, 0.8f),
            maskMat
        );

        // 鳥のように先端へ行くほど下へ垂れるくちばし
        CreateCurvedBeak(
            "Mask_Beak",
            headRoot,
            new Vector3(0f, -0.035f, maskRadius * 0.98f),
            beakBaseRadius,
            beakLength,
            beakDroop,
            maskMat
        );

        // ゴーグル枠＋暗闇で薄く光るモンスターの目（仮面曲面に沿って外へ配置）
        float activeEyeSize = Mathf.Max(0.015f, eyeSize);
        float surfaceRadius = maskRadius * 1.04f + Mathf.Max(0f, eyeSurfaceOffset);

        Vector3 leftEyePos = new Vector3(
            -Mathf.Sin(eyeAngleX) * surfaceRadius,
            headRadius * 0.14f,
            Mathf.Cos(eyeAngleX) * surfaceRadius
        );
        Vector3 rightEyePos = new Vector3(
            Mathf.Sin(eyeAngleX) * surfaceRadius,
            headRadius * 0.14f,
            Mathf.Cos(eyeAngleX) * surfaceRadius
        );

        CreateMonsterEye("Eye_Left", headRoot, leftEyePos, activeEyeSize, -eyeAngleX * Mathf.Rad2Deg * 0.65f);
        CreateMonsterEye("Eye_Right", headRoot, rightEyePos, activeEyeSize, eyeAngleX * Mathf.Rad2Deg * 0.65f);

        // ツバ広帽
        float hatBaseY = headRadius * 0.72f;
        CreatePrimitivePart(
            "Hat_Brim",
            PrimitiveType.Cylinder,
            headRoot,
            new Vector3(0f, hatBaseY, 0f),
            Quaternion.Euler(3f, 0f, 0f),
            new Vector3(headRadius * 3.3f, 0.022f, headRadius * 3.3f),
            coatMat
        );
        CreateFrustumObject(
            "Hat_Crown",
            headRoot,
            new Vector3(0f, hatBaseY + 0.01f, -0.01f),
            headRadius * 0.92f,
            headRadius * 0.72f,
            headRadius * 0.85f,
            coatMat
        );

        // 4. 右手の杖 / 左手のランタン
        if (handProp == HandPropType.Staff || handProp == HandPropType.Both){
            CreateStaff(root.transform, new Vector3(-(lowerTopRadius + 0.18f), 0f, 0.24f), totalHeight * 0.98f);
        }
        if (handProp == HandPropType.Lantern || handProp == HandPropType.Both){
            CreateLantern(root.transform, new Vector3(lowerTopRadius + 0.18f, lowerHeight * 0.72f, 0.24f));
        }
    }

#if UNITY_EDITOR
    [ContextMenu("Save Mesh & Material Assets")]
    public void SaveMeshAndMaterialAssets(){
        string folderPath = "Assets/_Project/Generated/PlagueDoctorAssets";
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/_Project")){
            UnityEditor.AssetDatabase.CreateFolder("Assets", "_Project");
        }
        if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/_Project/Generated")){
            UnityEditor.AssetDatabase.CreateFolder("Assets/_Project", "Generated");
        }
        if (!UnityEditor.AssetDatabase.IsValidFolder(folderPath)){
            UnityEditor.AssetDatabase.CreateFolder("Assets/_Project/Generated", "PlagueDoctorAssets");
        }

        var savedMeshes = new Dictionary<Mesh, Mesh>();
        var savedMaterials = new Dictionary<Material, Material>();

        foreach (var mf in GetComponentsInChildren<MeshFilter>(true)){
            if (mf.sharedMesh == null) continue;
            if (UnityEditor.AssetDatabase.Contains(mf.sharedMesh)) continue;

            if (!savedMeshes.TryGetValue(mf.sharedMesh, out Mesh assetMesh)){
                assetMesh = Object.Instantiate(mf.sharedMesh);
                assetMesh.name = string.IsNullOrEmpty(mf.sharedMesh.name) ? mf.gameObject.name + "_Mesh" : mf.sharedMesh.name;
                string meshPath = UnityEditor.AssetDatabase.GenerateUniqueAssetPath($"{folderPath}/{assetMesh.name}.asset");
                UnityEditor.AssetDatabase.CreateAsset(assetMesh, meshPath);
                savedMeshes[mf.sharedMesh] = assetMesh;
            }
            mf.sharedMesh = assetMesh;
        }

        foreach (var mr in GetComponentsInChildren<MeshRenderer>(true)){
            var mats = mr.sharedMaterials;
            bool changed = false;

            for (int i = 0; i < mats.Length; i++){
                Material m = mats[i];
                if (m == null) continue;
                if (UnityEditor.AssetDatabase.Contains(m)) continue;

                if (!savedMaterials.TryGetValue(m, out Material assetMat)){
                    assetMat = new Material(m);
                    assetMat.name = string.IsNullOrEmpty(m.name) ? mr.gameObject.name + "_Mat" : m.name;
                    string matPath = UnityEditor.AssetDatabase.GenerateUniqueAssetPath($"{folderPath}/{assetMat.name}.mat");
                    UnityEditor.AssetDatabase.CreateAsset(assetMat, matPath);
                    savedMaterials[m] = assetMat;
                }
                mats[i] = assetMat;
                changed = true;
            }

            if (changed){
                mr.sharedMaterials = mats;
            }
        }

        UnityEditor.AssetDatabase.SaveAssets();
        UnityEditor.AssetDatabase.Refresh();
        Debug.Log("メッシュとマテリアルをアセットとして保存しました: " + folderPath);
    }
#endif

    private void CreateRoundedMaskShell(string name, Transform parent, Vector3 localPos, float radius, float coverage, Material mat){
        GameObject maskObj = new GameObject(name);
        maskObj.transform.SetParent(parent);
        maskObj.transform.localPosition = localPos;
        maskObj.transform.localRotation = Quaternion.identity;

        MeshFilter mf = maskObj.AddComponent<MeshFilter>();
        MeshRenderer mr = maskObj.AddComponent<MeshRenderer>();
        mf.sharedMesh = BuildRoundedMaskShellMesh(radius, coverage, 24, 24);
        if (mat != null){
            mr.sharedMaterial = mat;
        }
    }

    private Mesh BuildRoundedMaskShellMesh(float radius, float coverage, int latSegments, int lonSegments){
        Mesh mesh = new Mesh();
        mesh.name = "RoundedMaskShellMesh";

        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        float maxAngle = Mathf.PI * coverage;

        for (int i = 0; i <= latSegments; i++){
            float v = (float)i / latSegments;
            float phi = (v - 0.5f) * maxAngle;
            float jawTaper = phi > 0f ? Mathf.Lerp(1f, 0.74f, phi / (maxAngle * 0.5f)) : 1f;

            for (int j = 0; j <= lonSegments; j++){
                float u = (float)j / lonSegments;
                float theta = (u - 0.5f) * (maxAngle * 1.1f);

                float cosPhi = Mathf.Cos(phi);
                float sinPhi = Mathf.Sin(phi);
                float cosTheta = Mathf.Cos(theta);
                float sinTheta = Mathf.Sin(theta);

                float x = radius * cosPhi * sinTheta * jawTaper;
                float y = -radius * sinPhi * 1.06f;
                float z = radius * cosPhi * cosTheta * 1.04f;

                vertices.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2(u, 1f - v));
            }
        }

        int stride = lonSegments + 1;
        for (int i = 0; i < latSegments; i++){
            for (int j = 0; j < lonSegments; j++){
                int a = i * stride + j;
                int b = a + 1;
                int c = (i + 1) * stride + j;
                int d = c + 1;

                triangles.Add(a);
                triangles.Add(c);
                triangles.Add(b);

                triangles.Add(b);
                triangles.Add(c);
                triangles.Add(d);
            }
        }

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void CreateCurvedBeak(string name, Transform parent, Vector3 localPos, float baseRadius, float length, float droop, Material mat){
        GameObject beak = new GameObject(name);
        beak.transform.SetParent(parent);
        beak.transform.localPosition = localPos;
        beak.transform.localRotation = Quaternion.identity;

        MeshFilter mf = beak.AddComponent<MeshFilter>();
        MeshRenderer mr = beak.AddComponent<MeshRenderer>();
        mf.sharedMesh = BuildCurvedBeakMesh(baseRadius, length, droop, 18, 24);
        if (mat != null){
            mr.sharedMaterial = mat;
        }
    }

    private Mesh BuildCurvedBeakMesh(float baseRadius, float length, float droop, int lengthSegments, int radialSegments){
        Mesh mesh = new Mesh();
        mesh.name = "CurvedBeakMesh";

        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        for (int s = 0; s <= lengthSegments; s++){
            float t = (float)s / lengthSegments;
            float z = t * length;

            float curveY = -Mathf.Pow(t, 1.65f) * droop;
            float radiusAtT = Mathf.Lerp(baseRadius, 0.002f, Mathf.Pow(t, 1.15f));
            float rx = radiusAtT * 0.94f;
            float ry = radiusAtT * 1.14f;

            for (int r = 0; r <= radialSegments; r++){
                float u = (float)r / radialSegments;
                float angle = u * Mathf.PI * 2f;
                float x = Mathf.Cos(angle) * rx;
                float y = curveY + Mathf.Sin(angle) * ry;

                vertices.Add(new Vector3(x, y, z));
                uvs.Add(new Vector2(u, t));
            }
        }

        int ringStride = radialSegments + 1;
        for (int s = 0; s < lengthSegments; s++){
            for (int r = 0; r < radialSegments; r++){
                int i0 = s * ringStride + r;
                int i1 = i0 + 1;
                int i2 = (s + 1) * ringStride + r;
                int i3 = i2 + 1;

                triangles.Add(i0);
                triangles.Add(i1);
                triangles.Add(i2);

                triangles.Add(i1);
                triangles.Add(i3);
                triangles.Add(i2);
            }
        }

        int baseCenterIdx = vertices.Count;
        vertices.Add(Vector3.zero);
        uvs.Add(new Vector2(0.5f, 0f));
        for (int r = 0; r < radialSegments; r++){
            triangles.Add(baseCenterIdx);
            triangles.Add(r + 1);
            triangles.Add(r);
        }

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void CreateMonsterEye(string name, Transform parent, Vector3 localPos, float radius, float yawAngle){
        GameObject eye = new GameObject(name);
        eye.transform.SetParent(parent);
        eye.transform.localPosition = localPos;
        eye.transform.localRotation = Quaternion.Euler(90f, yawAngle, 0f);

        CreatePrimitivePart(
            name + "_Socket",
            PrimitiveType.Cylinder,
            eye.transform,
            new Vector3(0f, 0.002f, 0f),
            Quaternion.identity,
            new Vector3(radius * 2.05f, 0.014f, radius * 2.05f),
            eyeSocketMat
        );

        CreateFrustumObject(
            name + "_Frame",
            eye.transform,
            new Vector3(0f, -0.004f, 0f),
            radius * 1.24f,
            radius * 1.08f,
            0.036f,
            goggleFrameMat
        );

        CreatePrimitivePart(
            name + "_Glow",
            PrimitiveType.Sphere,
            eye.transform,
            new Vector3(0f, 0.008f, 0f),
            Quaternion.identity,
            new Vector3(radius * 1.15f, 0.022f, radius * 1.15f),
            monsterEyeMat
        );
    }

    private void CreateLantern(Transform parent, Vector3 pos){
        GameObject lantern = new GameObject("Lantern");
        lantern.transform.SetParent(parent);
        lantern.transform.localPosition = pos;
        lantern.transform.localRotation = Quaternion.identity;

        CreatePrimitivePart(
            "Lantern_Handle",
            PrimitiveType.Cylinder,
            lantern.transform,
            new Vector3(0f, 0.23f, 0f),
            Quaternion.identity,
            new Vector3(0.06f, 0.08f, 0.06f),
            goldMat
        );

        CreateFrustumObject(
            "Lantern_Cap",
            lantern.transform,
            new Vector3(0f, 0.14f, 0f),
            0.13f,
            0.05f,
            0.08f,
            coatMat
        );

        CreatePrimitivePart(
            "Lantern_Glass",
            PrimitiveType.Cylinder,
            lantern.transform,
            new Vector3(0f, 0.03f, 0f),
            Quaternion.identity,
            new Vector3(0.17f, 0.20f, 0.17f),
            lanternGlassMat
        );

        CreatePrimitivePart(
            "Lantern_Base",
            PrimitiveType.Cylinder,
            lantern.transform,
            new Vector3(0f, -0.08f, 0f),
            Quaternion.identity,
            new Vector3(0.19f, 0.03f, 0.19f),
            coatMat
        );
    }

    private void CreateStaff(Transform parent, Vector3 basePos, float height){
        GameObject staff = new GameObject("Staff");
        staff.transform.SetParent(parent);
        staff.transform.localPosition = basePos;
        staff.transform.localRotation = Quaternion.identity;

        CreatePrimitivePart(
            "Staff_Shaft",
            PrimitiveType.Cylinder,
            staff.transform,
            new Vector3(0f, height * 0.5f, 0f),
            Quaternion.identity,
            new Vector3(0.038f, height, 0.038f),
            coatMat
        );

        CreatePrimitivePart(
            "Staff_GoldNeck",
            PrimitiveType.Cylinder,
            staff.transform,
            new Vector3(0f, height - 0.08f, 0f),
            Quaternion.identity,
            new Vector3(0.052f, 0.16f, 0.052f),
            goldMat
        );

        CreatePrimitivePart(
            "Staff_TopOrnament",
            PrimitiveType.Sphere,
            staff.transform,
            new Vector3(0f, height + 0.03f, 0f),
            Quaternion.identity,
            Vector3.one * 0.095f,
            goldMat
        );
    }

    private GameObject CreatePrimitivePart(string name, PrimitiveType type, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale, Material mat){
        GameObject obj = GameObject.CreatePrimitive(type);
        obj.name = name;
        obj.transform.SetParent(parent);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = localRot;
        obj.transform.localScale = scale;

        Collider col = obj.GetComponent<Collider>();
        if (col != null){
            DestroyImmediate(col);
        }

        Renderer r = obj.GetComponent<Renderer>();
        if (r != null && mat != null){
            r.sharedMaterial = mat;
        }
        return obj;
    }

    private GameObject CreateFrustumObject(string name, Transform parent, Vector3 localPos, float bottomRadius, float topRadius, float height, Material mat){
        return CreateFrustumObject(name, parent, localPos, Quaternion.identity, bottomRadius, topRadius, height, mat);
    }

    private GameObject CreateFrustumObject(string name, Transform parent, Vector3 localPos, Quaternion localRot, float bottomRadius, float topRadius, float height, Material mat){
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent);
        obj.transform.localPosition = localPos;
        obj.transform.localRotation = localRot;

        MeshFilter mf = obj.AddComponent<MeshFilter>();
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();
        mf.sharedMesh = BuildFrustumMesh(bottomRadius, topRadius, height, 28);
        if (mat != null){
            mr.sharedMaterial = mat;
        }
        return obj;
    }

    private Mesh BuildFrustumMesh(float bottomRadius, float topRadius, float height, int segments){
        Mesh mesh = new Mesh();
        mesh.name = "FrustumMesh";

        List<Vector3> vertices = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> triangles = new List<int>();

        int sideStart = vertices.Count;
        for (int i = 0; i <= segments; i++){
            float u = (float)i / segments;
            float angle = u * Mathf.PI * 2f;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            vertices.Add(new Vector3(cos * bottomRadius, 0f, sin * bottomRadius));
            uvs.Add(new Vector2(u, 0f));

            vertices.Add(new Vector3(cos * topRadius, height, sin * topRadius));
            uvs.Add(new Vector2(u, 1f));
        }

        for (int i = 0; i < segments; i++){
            int b0 = sideStart + i * 2;
            int t0 = b0 + 1;
            int b1 = sideStart + (i + 1) * 2;
            int t1 = b1 + 1;

            triangles.Add(b0);
            triangles.Add(t0);
            triangles.Add(b1);

            triangles.Add(b1);
            triangles.Add(t0);
            triangles.Add(t1);
        }

        if (topRadius > 0.0001f){
            int topCenter = vertices.Count;
            vertices.Add(new Vector3(0f, height, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            int ringStart = vertices.Count;
            for (int i = 0; i <= segments; i++){
                float u = (float)i / segments;
                float angle = u * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                vertices.Add(new Vector3(cos * topRadius, height, sin * topRadius));
                uvs.Add(new Vector2(0.5f + cos * 0.5f, 0.5f + sin * 0.5f));
            }

            for (int i = 0; i < segments; i++){
                triangles.Add(topCenter);
                triangles.Add(ringStart + i + 1);
                triangles.Add(ringStart + i);
            }
        }

        if (bottomRadius > 0.0001f){
            int botCenter = vertices.Count;
            vertices.Add(new Vector3(0f, 0f, 0f));
            uvs.Add(new Vector2(0.5f, 0.5f));

            int ringStart = vertices.Count;
            for (int i = 0; i <= segments; i++){
                float u = (float)i / segments;
                float angle = u * Mathf.PI * 2f;
                float cos = Mathf.Cos(angle);
                float sin = Mathf.Sin(angle);
                vertices.Add(new Vector3(cos * bottomRadius, 0f, sin * bottomRadius));
                uvs.Add(new Vector2(0.5f + cos * 0.5f, 0.5f + sin * 0.5f));
            }

            for (int i = 0; i < segments; i++){
                triangles.Add(botCenter);
                triangles.Add(ringStart + i);
                triangles.Add(ringStart + i + 1);
            }
        }

        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void BuildMaterials(){
        coatMat = CreateLitMaterial("Plague_Coat_Mat", coatColor, coatSmoothness, 0.08f, Color.black, 0f);
        maskMat = CreateLitMaterial("Plague_Mask_Mat", maskColor, maskSmoothness, 0.0f, Color.black, 0f);
        eyeSocketMat = CreateLitMaterial("Plague_EyeSocket_Mat", eyeSocketColor, 0.15f, 0.0f, Color.black, 0f);
        goggleFrameMat = CreateLitMaterial("Plague_GoggleFrame_Mat", goggleFrameColor, 0.45f, 0.3f, Color.black, 0f);

        float emission = eyeGlow ? eyeGlowIntensity : 0f;
        Color eyeBase = eyeGlow ? eyeGlowColor * 0.25f : new Color(0.05f, 0.06f, 0.07f, 1f);
        monsterEyeMat = CreateLitMaterial("Plague_MonsterEye_Mat", eyeBase, 0.25f, 0.0f, eyeGlowColor, emission);

        goldMat = CreateLitMaterial("Plague_Gold_Mat", goldColor, goldSmoothness, goldMetallic, Color.black, 0f);
        lanternGlassMat = CreateLitMaterial("Plague_LanternGlass_Mat", lanternGlowColor, 0.85f, 0.0f, lanternGlowColor, lanternEmissionIntensity);
    }

    private Material CreateLitMaterial(string matName, Color baseColor, float smoothness, float metallic, Color emissionCol, float emissionIntensity){
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null){
            shader = Shader.Find("Standard");
        }

        Material mat = new Material(shader);
        mat.name = matName;

        if (mat.HasProperty("_BaseColor")){
            mat.SetColor("_BaseColor", baseColor);
        }
        if (mat.HasProperty("_Color")){
            mat.SetColor("_Color", baseColor);
        }

        if (mat.HasProperty("_Smoothness")){
            mat.SetFloat("_Smoothness", smoothness);
        }
        if (mat.HasProperty("_Glossiness")){
            mat.SetFloat("_Glossiness", smoothness);
        }

        if (mat.HasProperty("_Metallic")){
            mat.SetFloat("_Metallic", metallic);
        }

        if (emissionIntensity > 0.001f){
            mat.EnableKeyword("_EMISSION");
            if (mat.HasProperty("_EmissionColor")){
                mat.SetColor("_EmissionColor", emissionCol * emissionIntensity);
            }
        }

        return mat;
    }
}