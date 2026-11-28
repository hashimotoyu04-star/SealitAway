using System.Collections.Generic;
using UnityEngine;

public class MakePiller : MonoBehaviour{
    [Header("マテリアル参照")]
    [SerializeField] private Material stoneMaterial;
    [SerializeField] private Material torchMaterial;
    [SerializeField] private Material flameMaterial; // 空欄のままでも自動生成されます

    [Header("サイズ設定")]
    [SerializeField] private float Radius = 10f;
    [SerializeField] private float pillerHeight = 8f;
    [SerializeField] private float pillerRaduis = 0.28f;
    [SerializeField] private float torchHeight = 3.5f;

    [Header("石柱の縦溝設定")]
    [SerializeField] private int fluteCount = 18;
    [SerializeField] private float fluteDepth = 0.022f;

    [Header("松明の炎・光設定")]
    [SerializeField] private Color torchLightColor = new Color(1f, 0.5f, 0.15f);
    [SerializeField] private float torchLightRange = 4.5f;
    [SerializeField] private float torchLightIntensity = 2.0f;
    [SerializeField] private float flickerAmount = 0.35f; // 光の揺らめきの強さ

    private List<Light> torchLights = new List<Light>();
    private Material runtimeFlameMat;

    void Start(){
        BuildPiller();
    }

    void Update(){
        // シーン再生時にリストが空なら子オブジェクトからライトを取得
        if (torchLights.Count == 0){
            torchLights.AddRange(GetComponentsInChildren<Light>());
        }

        // 炎に合わせて光の強さをゆらゆら揺らす
        for (int i = 0; i < torchLights.Count; i++){
            if (torchLights[i] != null){
                float noise = Mathf.PerlinNoise(Time.time * 6f, i * 10f);
                torchLights[i].intensity = torchLightIntensity + (noise - 0.5f) * 2f * flickerAmount;
            }
        }
    }

    [ContextMenu("Build Piller")]
    public void BuildPiller(){
        torchLights.Clear();

        for (int i = transform.childCount - 1; i >= 0; i--){
            DestroyImmediate(transform.GetChild(i).gameObject);
        }

        float shaftHeight = pillerHeight - 0.75f;
        Mesh shaftMesh = CreateFlutedShaftMesh(pillerRaduis, shaftHeight, fluteCount, fluteDepth);

        for (int i = 0; i < 8; i++){
            float angleDeg = i * 45f + 22.5f;
            float angleRad = angleDeg * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(angleRad), 0f, Mathf.Cos(angleRad));

            CreatePiller(dir * Radius, angleDeg, $"Piller_{i}", shaftMesh);
        }
    }

    private void CreatePiller(Vector3 pos, float angleDeg, string objName, Mesh shaftMesh){
        GameObject root = new GameObject(objName);
        root.transform.SetParent(transform);
        root.transform.localPosition = pos;
        root.transform.localRotation = Quaternion.Euler(0f, angleDeg, 0f);

        Material mat = stoneMaterial;
        float scaleRatio = pillerRaduis / 0.28f;

        // 1. 土台（ベース）
        CreateFlutePart(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.11f, 0f), new Vector3(0.76f * scaleRatio, 0.22f, 0.76f * scaleRatio), mat);
        CreateFlutePart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.30f, 0f), new Vector3(0.68f * scaleRatio, 0.10f, 0.68f * scaleRatio), mat);
        CreateFlutePart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.43f, 0f), new Vector3(0.60f * scaleRatio, 0.05f, 0.60f * scaleRatio), mat);

        for (int j = 0; j < 4; j++){
            float rad = j * 90f * Mathf.Deg2Rad;
            float dist = 0.31f * scaleRatio;
            Vector3 offset = new Vector3(Mathf.Sin(rad) * dist, 0.31f, Mathf.Cos(rad) * dist);
            GameObject ornament = CreateFlutePart(PrimitiveType.Sphere, root.transform, offset, new Vector3(0.18f * scaleRatio, 0.14f, 0.12f * scaleRatio), mat);
            ornament.transform.localRotation = Quaternion.Euler(0f, j * 90f, 0f);
        }

        // 2. 胴体（縦溝付き石柱）
        GameObject shaft = new GameObject("FluteShaft");
        shaft.transform.SetParent(root.transform);
        shaft.transform.localPosition = new Vector3(0f, 0.48f, 0f);
        shaft.transform.localRotation = Quaternion.identity;

        MeshFilter mf = shaft.AddComponent<MeshFilter>();
        mf.sharedMesh = shaftMesh;
        MeshRenderer mr = shaft.AddComponent<MeshRenderer>();
        if (mat != null){
            mr.sharedMaterial = mat;
        }

        // 3. 柱頭（一番上の飾り）
        float topY = pillerHeight - 0.27f;
        CreateFlutePart(PrimitiveType.Cylinder, root.transform, new Vector3(0f, topY, 0f), new Vector3(0.64f * scaleRatio, 0.07f, 0.64f * scaleRatio), mat);
        CreateFlutePart(PrimitiveType.Cube, root.transform, new Vector3(0f, topY + 0.14f, 0f), new Vector3(0.82f * scaleRatio, 0.16f, 0.82f * scaleRatio), mat);

        // 4. 松明と炎
        CreateTorch(root.transform);
    }

    private void CreateTorch(Transform parent){
        GameObject torchRoot = new GameObject("Torch");
        torchRoot.transform.SetParent(parent);
        torchRoot.transform.localPosition = new Vector3(0f, torchHeight, -pillerRaduis);
        torchRoot.transform.localRotation = Quaternion.identity;

        // 壁掛け金具
        CreateFlutePart(PrimitiveType.Cube, torchRoot.transform, new Vector3(0f, 0f, -0.05f), new Vector3(0.12f, 0.18f, 0.10f), stoneMaterial);

        // 松明の柄（斜めに傾ける）
        GameObject handle = CreateFlutePart(PrimitiveType.Cylinder, torchRoot.transform, new Vector3(0f, 0.18f, -0.18f), new Vector3(0.06f, 0.28f, 0.06f), torchMaterial);
        handle.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);

        // 松明の先端位置（柄の傾きと長さに合わせた先端座標）
        Vector3 tipLocalPos = new Vector3(0f, 0.42f, -0.32f);
        CreateFlameAndLight(torchRoot.transform, tipLocalPos);
    }

    private void CreateFlameAndLight(Transform parent, Vector3 localPos){
        GameObject flameObj = new GameObject("TorchFlame");
        flameObj.transform.SetParent(parent);
        flameObj.transform.localPosition = localPos;
        flameObj.transform.localRotation = Quaternion.identity;

        // 1. 光源（Point Light）の追加
        Light pointLight = flameObj.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = torchLightColor;
        pointLight.range = torchLightRange;
        pointLight.intensity = torchLightIntensity;
        pointLight.shadows = LightShadows.None;
        torchLights.Add(pointLight);

        // 2. 炎のパーティクル設定
        ParticleSystem ps = flameObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startLifetime = 0.55f;
        main.startSpeed = 0.6f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
        main.startColor = new Color(1f, 0.6f, 0.15f, 0.95f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 40;

        var emission = ps.emission;
        emission.rateOverTime = 28f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 12f;
        shape.radius = 0.03f;

        // 上に行くほど小さくなる設定
        var sizeOverLifetime = ps.sizeOverLifetime;
        sizeOverLifetime.enabled = true;
        AnimationCurve sizeCurve = new AnimationCurve();
        sizeCurve.AddKey(0f, 1f);
        sizeCurve.AddKey(1f, 0f);
        sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, sizeCurve);

        // 黄色→オレンジ→赤で消えるグラデーション
        var colorOverLifetime = ps.colorOverLifetime;
        colorOverLifetime.enabled = true;
        Gradient grad = new Gradient();
        grad.SetKeys(
            new GradientColorKey[] {
                new GradientColorKey(new Color(1f, 0.9f, 0.3f), 0.0f),
                new GradientColorKey(new Color(1f, 0.4f, 0.05f), 0.5f),
                new GradientColorKey(new Color(0.6f, 0.1f, 0.0f), 1.0f)
            },
            new GradientAlphaKey[] {
                new GradientAlphaKey(1.0f, 0.0f),
                new GradientAlphaKey(0.8f, 0.6f),
                new GradientAlphaKey(0.0f, 1.0f)
            }
        );
        colorOverLifetime.color = grad;

        // 炎のゆらぎ
        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.15f;
        noise.frequency = 2.0f;

        // パーティクルがピンク色にならないよう標準シェーダーを割り当て
        ParticleSystemRenderer psr = flameObj.GetComponent<ParticleSystemRenderer>();
        psr.sharedMaterial = GetFlameMaterial();
    }

    private Material GetFlameMaterial(){
        if (flameMaterial != null){
            return flameMaterial;
        }
        if (runtimeFlameMat == null){
            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            runtimeFlameMat = new Material(shader);
        }
        return runtimeFlameMat;
    }

    private Mesh CreateFlutedShaftMesh(float radius, float height, int flutes, float depth){
        Mesh mesh = new Mesh();
        mesh.name = "FlutedShaftMesh";

        int segments = Mathf.Max(flutes * 6, 24);
        int vertCount = (segments + 1) * 2;

        Vector3[] vertices = new Vector3[vertCount];
        Vector2[] uvs = new Vector2[vertCount];

        for (int i = 0; i <= segments; i++){
            float t = (float)i / segments;
            float angle = t * Mathf.PI * 2f;

            float groove = Mathf.Abs(Mathf.Sin(angle * flutes * 0.5f));
            float r = radius - depth * groove;

            float x = Mathf.Sin(angle) * r;
            float z = Mathf.Cos(angle) * r;

            vertices[i] = new Vector3(x, 0f, z);
            uvs[i] = new Vector2(t * 4f, 0f);

            vertices[i + segments + 1] = new Vector3(x, height, z);
            uvs[i + segments + 1] = new Vector2(t * 4f, height);
        }

        int[] triangles = new int[segments * 6];
        int triIndex = 0;
        for (int i = 0; i < segments; i++){
            int bottomLeft = i;
            int bottomRight = i + 1;
            int topLeft = i + segments + 1;
            int topRight = i + segments + 2;

            triangles[triIndex++] = bottomLeft;
            triangles[triIndex++] = bottomRight;
            triangles[triIndex++] = topRight;

            triangles[triIndex++] = bottomLeft;
            triangles[triIndex++] = topRight;
            triangles[triIndex++] = topLeft;
        }

        mesh.vertices = vertices;
        mesh.uv = uvs;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        return mesh;
    }

    private GameObject CreateFlutePart(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Material mat){
        GameObject part = GameObject.CreatePrimitive(type);
        part.transform.SetParent(parent);
        part.transform.localPosition = localPos;
        part.transform.localScale = scale;
        DestroyImmediate(part.GetComponent<Collider>());
        if (mat != null){
            part.GetComponent<Renderer>().sharedMaterial = mat;
        }
        return part;
    }
}