using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public class BuildEndingForestAndCar
{
    private const string MatFolder = "Assets/EndingForest_Materials";
    private const string TexFolder = "Assets/EndingForest_Materials/Textures";

    [MenuItem("Tools/一鍵生成結局場景 (深夜迷霧森林 + 柏油馬路 + 3D轎車)")]
    public static void GenerateEndingScene()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            EditorUtility.DisplayDialog("找不到 URP Shader", "找不到 Universal Render Pipeline/Lit，請確認目前為 URP 專案。", "確定");
            return;
        }

        EnsureFolders();

        GameObject existing = GameObject.Find("Ending_ForestAndHighway");
        if (existing != null)
        {
            if (!EditorUtility.DisplayDialog("重新生成結局場景", "場景中已存在 Ending_ForestAndHighway，是否刪除並重建？", "重新生成", "取消"))
            {
                return;
            }
            Undo.DestroyObjectImmediate(existing);
        }

        // 1. 生成程序化貼圖與原生 URP 材質
        Texture2D grassTex = CreateForestGroundTexture("ForestGround.png");
        Texture2D dirtTex = CreateDirtPathTexture("ForestDirtPath.png");
        Texture2D asphaltTex = CreateAsphaltRoadTexture("HighwayAsphalt.png");
        AssetDatabase.Refresh();

        Material forestGroundMat = CreateUrpMaterial("M_End_ForestGround", urpLit, new Color(0.24f, 0.30f, 0.22f), grassTex, new Vector2(18f, 18f), 0.12f, 0f);
        Material dirtPathMat = CreateUrpMaterial("M_End_DirtPath", urpLit, new Color(0.36f, 0.28f, 0.20f), dirtTex, new Vector2(2f, 10f), 0.15f, 0f);
        Material asphaltMat = CreateUrpMaterial("M_End_AsphaltRoad", urpLit, new Color(0.85f, 0.85f, 0.88f), asphaltTex, new Vector2(14f, 1f), 0.32f, 0.05f);
        Material barkMat = CreateUrpMaterial("M_End_TreeBark", urpLit, new Color(0.22f, 0.16f, 0.11f), null, Vector2.one, 0.1f, 0f);
        Material leavesDarkMat = CreateUrpMaterial("M_End_PineDark", urpLit, new Color(0.09f, 0.20f, 0.12f), null, Vector2.one, 0.12f, 0f);
        Material leavesMidMat = CreateUrpMaterial("M_End_PineMid", urpLit, new Color(0.13f, 0.26f, 0.15f), null, Vector2.one, 0.15f, 0f);
        Material rockMat = CreateUrpMaterial("M_End_Rock", urpLit, new Color(0.26f, 0.27f, 0.29f), null, Vector2.one, 0.18f, 0.05f);
        Material metalPostMat = CreateUrpMaterial("M_End_MetalPost", urpLit, new Color(0.22f, 0.24f, 0.27f), null, Vector2.one, 0.45f, 0.7f);
        Material concreteExitMat = CreateUrpMaterial("M_End_ExitWall", urpLit, new Color(0.28f, 0.32f, 0.38f), null, Vector2.one, 0.2f, 0.1f);

        // 車體材質
        Material carBodyMat = CreateUrpMaterial("M_End_CarBody", urpLit, new Color(0.12f, 0.14f, 0.18f), null, Vector2.one, 0.78f, 0.65f);
        Material carGlassMat = CreateUrpMaterial("M_End_CarGlass", urpLit, new Color(0.06f, 0.09f, 0.12f), null, Vector2.one, 0.92f, 0.3f);
        Material tireMat = CreateUrpMaterial("M_End_CarTire", urpLit, new Color(0.07f, 0.07f, 0.08f), null, Vector2.one, 0.2f, 0f);
        Material rimMat = CreateUrpMaterial("M_End_CarRim", urpLit, new Color(0.70f, 0.72f, 0.75f), null, Vector2.one, 0.8f, 0.85f);

        // 自發光材質（路燈、車頭燈、車尾燈、身後的藍光逃生門）
        Material streetLampGlow = CreateEmissiveMaterial("M_End_StreetLampGlow", urpLit, new Color(1.0f, 0.80f, 0.46f), 4.0f);
        Material headlightGlow = CreateEmissiveMaterial("M_End_HeadlightGlow", urpLit, new Color(1.0f, 0.97f, 0.88f), 8.0f);
        Material taillightGlow = CreateEmissiveMaterial("M_End_TaillightGlow", urpLit, new Color(1.0f, 0.12f, 0.08f), 4.5f);
        Material exitBlueGlow = CreateEmissiveMaterial("M_End_ExitBlueDoor", urpLit, new Color(0.28f, 0.68f, 1.0f), 3.0f);

        // 2. 建立根節點
        GameObject root = new GameObject("Ending_ForestAndHighway");
        Undo.RegisterCreatedObjectUndo(root, "Generate Ending Forest and Car");

        Transform groundGroup = CreateGroup("01_Ground_And_Road", root.transform);
        Transform exitGateGroup = CreateGroup("02_Facility_ExitBackWall", root.transform);
        Transform forestGroup = CreateGroup("03_Forest_Trees_And_Rocks", root.transform);
        Transform roadPropsGroup = CreateGroup("04_Road_Lamps_And_Rails", root.transform);
        Transform markersGroup = CreateGroup("05_Reference_Markers", root.transform);

        // 3. 大範圍森林地面（表面在 Y = 0）與林間泥土小徑
        CreateBox("Forest_TerrainFloor", groundGroup, new Vector3(0f, -0.25f, 30f), new Vector3(160f, 0.5f, 110f), forestGroundMat, true);
        CreateBox("Forest_DirtTrail", groundGroup, new Vector3(0f, 0.01f, 20.5f), new Vector3(4.6f, 0.04f, 41f), dirtPathMat, false);

        // 雙向柏油公路（橫跨 X = -80 ~ +80，路面 Z = 41 ~ 51，微高於泥土）
        CreateBox("Highway_Asphalt", groundGroup, new Vector3(0f, 0.025f, 46f), new Vector3(160f, 0.05f, 10f), asphaltMat, true);

        // 兩側隱形空氣牆（防止玩家跑進無限森林迷路，引導沿小徑直走上馬路）
        CreateInvisibleWall("Boundary_West", groundGroup, new Vector3(-7.5f, 2.5f, 20f), new Vector3(0.5f, 5f, 42f));
        CreateInvisibleWall("Boundary_East", groundGroup, new Vector3(7.5f, 2.5f, 20f), new Vector3(0.5f, 5f, 42f));
        CreateInvisibleWall("Boundary_Back", groundGroup, new Vector3(0f, 2.5f, -2.5f), new Vector3(16f, 5f, 0.5f));

        // 4. 玩家身後的第三關「藍色逃生門出口」（銜接上一段劇情！）
        CreateBox("Bunker_ConcreteFacade", exitGateGroup, new Vector3(0f, 2.4f, -1.5f), new Vector3(9.0f, 4.8f, 2.2f), concreteExitMat, true);
        CreateBox("Bunker_ExitGlowDoor", exitGateGroup, new Vector3(0f, 1.8f, -0.35f), new Vector3(3.4f, 3.4f, 0.14f), exitBlueGlow, false);
        CreatePointLight("Bunker_BlueLight", exitGateGroup, new Vector3(0f, 2.6f, 1.2f), new Color(0.30f, 0.68f, 1.0f), 14f, 10f);

        // 5. 隨機但固定種子的茂密深夜針葉林（小徑兩側與馬路對面）
        System.Random rng = new System.Random(20261219);
        for (int i = 0; i < 110; i++)
        {
            float tx = (float)(rng.NextDouble() * 84.0 - 42.0);
            float tz = (float)(rng.NextDouble() * 76.0 - 6.0);

            // 避開小徑中央 (|x| < 3.6, z < 41) 與柏油公路帶 (z 介於 39.2 ~ 53.2) 與起點碉堡
            if (Mathf.Abs(tx) < 3.6f && tz < 41f) continue;
            if (tz > 38.8f && tz < 53.5f) continue;
            if (Mathf.Abs(tx) < 6.5f && tz < 2.5f) continue;

            float scale = (float)(0.85 + rng.NextDouble() * 0.75);
            Material leaf = (i % 2 == 0) ? leavesDarkMat : leavesMidMat;
            BuildPineTree($"PineTree_{i}", forestGroup, new Vector3(tx, 0f, tz), scale, barkMat, leaf);
        }

        // 小徑兩側固定幾棵引導視線的大樹與石頭
        float[] guideZ = { 6f, 14f, 22f, 30f, 36f };
        foreach (float gz in guideZ)
        {
            BuildPineTree($"PathTree_L_{gz}", forestGroup, new Vector3(-4.6f, 0f, gz), 1.25f, barkMat, leavesDarkMat);
            BuildPineTree($"PathTree_R_{gz}", forestGroup, new Vector3(4.6f, 0f, gz + 1.5f), 1.3f, barkMat, leavesMidMat);
            CreateRock($"PathRock_L_{gz}", forestGroup, new Vector3(-3.2f, 0.25f, gz + 2f), new Vector3(0.9f, 0.55f, 0.8f), rockMat);
            CreateRock($"PathRock_R_{gz}", forestGroup, new Vector3(3.3f, 0.22f, gz - 1.5f), new Vector3(0.8f, 0.48f, 0.9f), rockMat);
        }

        // 6. 柏油馬路護欄與深夜橘黃路燈（在森林裡遠遠就能看到路燈，超有希望感！）
        CreateBox("Guardrail_North", roadPropsGroup, new Vector3(0f, 0.65f, 51.4f), new Vector3(120f, 0.26f, 0.14f), metalPostMat, true);
        CreateBox("Guardrail_South_Left", roadPropsGroup, new Vector3(-34f, 0.65f, 40.6f), new Vector3(60f, 0.26f, 0.14f), metalPostMat, true);
        CreateBox("Guardrail_South_Right", roadPropsGroup, new Vector3(34f, 0.65f, 40.6f), new Vector3(60f, 0.26f, 0.14f), metalPostMat, true);

        float[] lampX = { -32f, -14f, 4f, 22f, 40f };
        for (int i = 0; i < lampX.Length; i++)
        {
            BuildStreetLamp($"StreetLamp_{i + 1}", roadPropsGroup, new Vector3(lampX[i], 0f, 51.6f), metalPostMat, streetLampGlow);
        }

        // 7. 建立 3D 轎車（停在右側遠方 X = 60，面向 -X 準備高速衝撞！）
        GameObject carObj = Build3DCar("EndingCar_Sedan", root.transform, carBodyMat, carGlassMat, tireMat, rimMat, headlightGlow, taillightGlow);
        carObj.transform.position = new Vector3(60f, 0f, 44.5f);
        carObj.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
        carObj.SetActive(false); // 踩上柏油路瞬間才衝出來

        // 8. 建立柏油路上的「撞擊觸發區」並自動綁定 EndingCarCrashSequence 腳本
        GameObject crashTrigger = new GameObject("CarCrashTrigger");
        crashTrigger.transform.SetParent(root.transform, false);
        crashTrigger.transform.position = new Vector3(0f, 1.5f, 44.5f);
        BoxCollider trigCol = crashTrigger.AddComponent<BoxCollider>();
        trigCol.isTrigger = true;
        trigCol.size = new Vector3(18f, 3.5f, 5.0f);

        EndingCarCrashSequence seq = crashTrigger.AddComponent<EndingCarCrashSequence>();
        seq.carTransform = carObj.transform;

        // 9. 參考起點標記
        GameObject playerMarker = new GameObject("Ref_PlayerStart (放這裡，面向 +Z 走向森林與馬路)");
        playerMarker.transform.SetParent(markersGroup, false);
        playerMarker.transform.position = new Vector3(0f, 0f, 2.0f);

        // 10. 深夜月光與濃郁冷藍夜霧設定
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.06f, 0.08f, 0.13f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.03f, 0.045f, 0.08f);
        RenderSettings.fogDensity = 0.036f;

        // 調整或建立微弱冷月光（Directional Light）
        Light dirLight = null;
        foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional)
            {
                dirLight = l;
                break;
            }
        }
        if (dirLight != null)
        {
            Undo.RecordObject(dirLight.gameObject, "Configure Moonlight");
            dirLight.gameObject.SetActive(true);
            dirLight.color = new Color(0.45f, 0.58f, 0.85f);
            dirLight.intensity = 0.35f;
            dirLight.transform.rotation = Quaternion.Euler(42f, -35f, 0f);
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = root;

        EditorUtility.DisplayDialog(
            "結局場景（深夜森林＋柏油路＋3D 轎車）生成完成！",
            "已自動建立深夜迷霧森林、路燈柏油路、3D 轎車與車禍觸發器！\n\n" +
            "接下來只要 3 步就能試玩結局：\n" +
            "1. 刪掉多餘的 Main Camera，把你的 Player 放到 Ref_PlayerStart (0, 0, 2) 面向 +Z。\n" +
            "2. 把下載好的喇叭煞車／撞擊音效拖進 CarCrashTrigger 的腳本欄位（選填）。\n" +
            "3. 把這關存成 EndingScene 加進 Build Profiles，並把第三關 ExitTrigger 的 Next Scene Name 改成它！",
            "超帥！"
        );
    }

    private static GameObject Build3DCar(
        string name,
        Transform parent,
        Material bodyMat,
        Material glassMat,
        Material tireMat,
        Material rimMat,
        Material headlightMat,
        Material taillightMat)
    {
        GameObject car = new GameObject(name);
        car.transform.SetParent(parent, false);

        // 車身底座與引擎蓋（車頭朝局部 +Z）
        CreateBox("Chassis_Lower", car.transform, new Vector3(0f, 0.62f, 0f), new Vector3(1.92f, 0.56f, 4.35f), bodyMat, true);
        CreateBox("Bumper_Front", car.transform, new Vector3(0f, 0.44f, 2.20f), new Vector3(1.94f, 0.28f, 0.20f), tireMat, false);
        CreateBox("Bumper_Rear", car.transform, new Vector3(0f, 0.44f, -2.20f), new Vector3(1.94f, 0.28f, 0.20f), tireMat, false);

        // 車頂座艙與前後傾斜擋風玻璃
        CreateBox("Cabin_Roof", car.transform, new Vector3(0f, 1.15f, -0.22f), new Vector3(1.66f, 0.54f, 2.05f), bodyMat, false);
        CreateBox("SideWindows", car.transform, new Vector3(0f, 1.14f, -0.22f), new Vector3(1.69f, 0.40f, 1.85f), glassMat, false);

        GameObject frontGlass = CreateBox("Windshield_Front", car.transform, new Vector3(0f, 1.10f, 0.94f), new Vector3(1.58f, 0.58f, 0.08f), glassMat, false);
        frontGlass.transform.localRotation = Quaternion.Euler(-30f, 0f, 0f);

        GameObject rearGlass = CreateBox("Windshield_Rear", car.transform, new Vector3(0f, 1.10f, -1.36f), new Vector3(1.58f, 0.56f, 0.08f), glassMat, false);
        rearGlass.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);

        // 四顆輪胎與輪框
        Vector3[] wheelPos =
        {
            new Vector3(-0.92f, 0.36f, 1.35f),
            new Vector3(0.92f, 0.36f, 1.35f),
            new Vector3(-0.92f, 0.36f, -1.35f),
            new Vector3(0.92f, 0.36f, -1.35f)
        };
        for (int i = 0; i < wheelPos.Length; i++)
        {
            GameObject tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tire.name = $"Wheel_{i + 1}";
            tire.transform.SetParent(car.transform, false);
            tire.transform.localPosition = wheelPos[i];
            tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            tire.transform.localScale = new Vector3(0.72f, 0.14f, 0.72f);
            tire.GetComponent<MeshRenderer>().sharedMaterial = tireMat;
            Object.DestroyImmediate(tire.GetComponent<Collider>());

            GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rim.name = $"Rim_{i + 1}";
            rim.transform.SetParent(tire.transform, false);
            rim.transform.localPosition = Vector3.zero;
            rim.transform.localScale = new Vector3(0.58f, 1.05f, 0.58f);
            rim.GetComponent<MeshRenderer>().sharedMaterial = rimMat;
            Object.DestroyImmediate(rim.GetComponent<Collider>());
        }

        // 左右刺眼車頭燈（發光燈罩 + 高強度 URP SpotLight 光束）
        float[] headX = { -0.66f, 0.66f };
        for (int i = 0; i < headX.Length; i++)
        {
            CreateBox($"Headlight_Mesh_{i}", car.transform, new Vector3(headX[i], 0.68f, 2.18f), new Vector3(0.38f, 0.18f, 0.08f), headlightMat, false);

            GameObject spotObj = new GameObject($"Headlight_Beam_{i}");
            spotObj.transform.SetParent(car.transform, false);
            spotObj.transform.localPosition = new Vector3(headX[i], 0.70f, 2.28f);
            spotObj.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);
            Light spot = spotObj.AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.color = new Color(1.0f, 0.96f, 0.85f);
            spot.intensity = 320f;
            spot.range = 60f;
            spot.spotAngle = 58f;
            spot.innerSpotAngle = 28f;
            spot.shadows = LightShadows.None;
        }

        // 左右紅色車尾燈
        CreateBox("Taillight_L", car.transform, new Vector3(-0.68f, 0.68f, -2.18f), new Vector3(0.38f, 0.16f, 0.08f), taillightMat, false);
        CreateBox("Taillight_R", car.transform, new Vector3(0.68f, 0.68f, -2.18f), new Vector3(0.38f, 0.16f, 0.08f), taillightMat, false);

        return car;
    }

    private static void BuildPineTree(string name, Transform parent, Vector3 pos, float scale, Material barkMat, Material leafMat)
    {
        GameObject tree = new GameObject(name);
        tree.transform.SetParent(parent, false);
        tree.transform.position = pos;
        tree.transform.localScale = Vector3.one * scale;

        GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk";
        trunk.transform.SetParent(tree.transform, false);
        trunk.transform.localPosition = new Vector3(0f, 1.6f, 0f);
        trunk.transform.localScale = new Vector3(0.45f, 1.6f, 0.45f);
        trunk.GetComponent<MeshRenderer>().sharedMaterial = barkMat;
        trunk.isStatic = true;

        // 三層交錯松樹冠
        CreateBox("Foliage_Low", tree.transform, new Vector3(0f, 3.0f, 0f), new Vector3(2.8f, 1.7f, 2.8f), leafMat, false).transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
        CreateBox("Foliage_Mid", tree.transform, new Vector3(0f, 4.4f, 0f), new Vector3(2.1f, 1.5f, 2.1f), leafMat, false).transform.localRotation = Quaternion.Euler(0f, 55f, 0f);
        CreateBox("Foliage_Top", tree.transform, new Vector3(0f, 5.6f, 0f), new Vector3(1.2f, 1.3f, 1.2f), leafMat, false).transform.localRotation = Quaternion.Euler(0f, 10f, 0f);
    }

    private static void BuildStreetLamp(string name, Transform parent, Vector3 basePos, Material poleMat, Material glowMat)
    {
        Transform g = CreateGroup(name, parent);
        g.position = basePos;

        CreateBox("Pole", g, new Vector3(0f, 3.2f, 0f), new Vector3(0.18f, 6.4f, 0.18f), poleMat, true);
        CreateBox("Arm", g, new Vector3(0f, 6.3f, -1.1f), new Vector3(0.14f, 0.14f, 2.3f), poleMat, false);
        CreateBox("LampHead", g, new Vector3(0f, 6.18f, -2.1f), new Vector3(0.48f, 0.14f, 0.85f), glowMat, false);

        GameObject lightObj = new GameObject("StreetSpotLight");
        lightObj.transform.SetParent(g, false);
        lightObj.transform.localPosition = new Vector3(0f, 6.0f, -2.1f);
        lightObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Spot;
        l.color = new Color(1.0f, 0.78f, 0.45f);
        l.intensity = 95f;
        l.range = 18f;
        l.spotAngle = 92f;
        l.shadows = LightShadows.None;
    }

    private static void CreateRock(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject r = GameObject.CreatePrimitive(PrimitiveType.Cube);
        r.name = name;
        r.transform.SetParent(parent, false);
        r.transform.position = pos;
        r.transform.localScale = scale;
        r.transform.rotation = Quaternion.Euler(12f, pos.z * 17f, -8f);
        r.GetComponent<MeshRenderer>().sharedMaterial = mat;
        r.isStatic = true;
    }

    private static void CreateInvisibleWall(string name, Transform parent, Vector3 pos, Vector3 size)
    {
        GameObject w = new GameObject(name);
        w.transform.SetParent(parent, false);
        w.transform.position = pos;
        BoxCollider col = w.AddComponent<BoxCollider>();
        col.size = size;
    }

    private static void CreatePointLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range)
    {
        GameObject o = new GameObject(name);
        o.transform.SetParent(parent, false);
        o.transform.position = pos;
        Light l = o.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = LightShadows.None;
    }

    private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = scale;
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!keepCollider)
        {
            Collider col = obj.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
        return obj;
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject o = new GameObject(name);
        o.transform.SetParent(parent, false);
        return o.transform;
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(MatFolder))
        {
            AssetDatabase.CreateFolder("Assets", "EndingForest_Materials");
        }
        if (!AssetDatabase.IsValidFolder(TexFolder))
        {
            AssetDatabase.CreateFolder(MatFolder, "Textures");
        }
    }

    private static Material CreateUrpMaterial(string matName, Shader shader, Color color, Texture2D tex, Vector2 tiling, float smoothness, float metallic)
    {
        string path = $"{MatFolder}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        mat.shader = shader;
        mat.SetColor("_BaseColor", color);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", metallic);
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", tiling);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateEmissiveMaterial(string matName, Shader shader, Color color, float mult)
    {
        Material mat = CreateUrpMaterial(matName, shader, color, null, Vector2.one, 0.3f, 0f);
        mat.SetColor("_EmissionColor", color * mult);
        mat.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Texture2D CreateForestGroundTexture(string fileName)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.12f, y * 0.12f) * 0.35f + Mathf.PerlinNoise(x * 0.35f, y * 0.35f) * 0.15f;
                tex.SetPixel(x, y, new Color(0.45f + n * 0.4f, 0.62f + n * 0.5f, 0.42f + n * 0.3f));
            }
        }
        return SavePng(tex, fileName);
    }

    private static Texture2D CreateDirtPathTexture(string fileName)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n = Mathf.PerlinNoise(x * 0.15f + 9f, y * 0.15f + 4f) * 0.3f;
                tex.SetPixel(x, y, new Color(0.62f + n, 0.54f + n * 0.85f, 0.44f + n * 0.7f));
            }
        }
        return SavePng(tex, fileName);
    }

    private static Texture2D CreateAsphaltRoadTexture(string fileName)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        for (int y = 0; y < size; y++)
        {
            bool whiteEdge = (y >= 10 && y <= 17) || (y >= size - 18 && y <= size - 11);
            bool centerBand = (y >= size / 2 - 4 && y <= size / 2 + 4);

            for (int x = 0; x < size; x++)
            {
                float grit = Mathf.PerlinNoise(x * 0.45f, y * 0.45f) * 0.10f;
                bool yellowDash = centerBand && ((x % 128) < 68);

                if (yellowDash)
                {
                    tex.SetPixel(x, y, new Color(0.88f, 0.72f, 0.16f));
                }
                else if (whiteEdge)
                {
                    tex.SetPixel(x, y, new Color(0.85f, 0.85f, 0.85f));
                }
                else
                {
                    float v = 0.14f + grit;
                    tex.SetPixel(x, y, new Color(v, v, v * 1.05f));
                }
            }
        }
        return SavePng(tex, fileName);
    }

    private static Texture2D SavePng(Texture2D tex, string fileName)
    {
        tex.Apply();
        string fullPath = Path.Combine(Application.dataPath, "EndingForest_Materials/Textures", fileName);
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        string assetPath = $"{TexFolder}/{fileName}";
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }
}