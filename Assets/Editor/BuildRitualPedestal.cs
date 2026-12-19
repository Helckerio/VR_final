using UnityEngine;
using UnityEditor;

public class BuildRitualPedestal
{
    private const string MatFolder = "Assets/RitualPedestal_Materials";

    [MenuItem("Tools/一鍵生成「哥德機械感應底座」(Pedestal)")]
    public static void GeneratePedestal()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            EditorUtility.DisplayDialog("找不到 URP Shader", "找不到 Universal Render Pipeline/Lit，請確認目前為 URP 專案。", "確定");
            return;
        }

        if (!AssetDatabase.IsValidFolder(MatFolder))
        {
            AssetDatabase.CreateFolder("Assets", "RitualPedestal_Materials");
        }

        // 1. 建立與秘鑰風格呼應的 URP 材質
        Material stoneDarkMat = CreateMaterial("M_Pedestal_DarkStone", urpLit, new Color(0.20f, 0.21f, 0.24f), 0.18f, 0.10f);
        Material stoneMidMat = CreateMaterial("M_Pedestal_MidStone", urpLit, new Color(0.32f, 0.33f, 0.36f), 0.22f, 0.08f);
        Material bronzeMat = CreateMaterial("M_Pedestal_AntiqueBronze", urpLit, new Color(0.38f, 0.28f, 0.18f), 0.38f, 0.85f);
        Material brassMat = CreateMaterial("M_Pedestal_OrnateBrass", urpLit, new Color(0.72f, 0.54f, 0.22f), 0.55f, 0.92f);

        // 與秘鑰水晶呼應的幽藍色感應光環 (Emission)
        Color glowColor = new Color(0.18f, 0.76f, 1.0f);
        Material glowMat = CreateMaterial("M_Pedestal_GlowRing", urpLit, glowColor, 0.8f, 0.1f);
        glowMat.SetColor("_EmissionColor", glowColor * 3.8f);
        glowMat.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(glowMat);

        AssetDatabase.SaveAssets();

        // 2. 建立底座根物件 (底部精準在 Y = 0，總高約 1.05m)
        GameObject root = new GameObject("RitualPedestal");
        Undo.RegisterCreatedObjectUndo(root, "Generate Ritual Pedestal");

        Transform baseGroup = CreateGroup("01_Base", root.transform);
        Transform shaftGroup = CreateGroup("02_PillarShaft", root.transform);
        Transform topGroup = CreateGroup("03_AltarTop", root.transform);

        // 3. 階梯式基座
        CreateBox("Base_BottomTier", baseGroup, new Vector3(0f, 0.06f, 0f), new Vector3(0.86f, 0.12f, 0.86f), Quaternion.identity, stoneDarkMat, false);
        CreateBox("Base_MidTier", baseGroup, new Vector3(0f, 0.17f, 0f), new Vector3(0.68f, 0.10f, 0.68f), Quaternion.identity, stoneMidMat, false);
        CreateBox("Base_BronzeTrim", baseGroup, new Vector3(0f, 0.235f, 0f), new Vector3(0.56f, 0.03f, 0.56f), Quaternion.identity, bronzeMat, false);

        // 4. 柱身與四角黃銅機械支柱
        CreateBox("Pillar_Core", shaftGroup, new Vector3(0f, 0.59f, 0f), new Vector3(0.38f, 0.68f, 0.38f), Quaternion.identity, stoneDarkMat, false);

        float cornerOffset = 0.20f;
        Vector2[] corners =
        {
            new Vector2(-cornerOffset, -cornerOffset),
            new Vector2(cornerOffset, -cornerOffset),
            new Vector2(-cornerOffset, cornerOffset),
            new Vector2(cornerOffset, cornerOffset)
        };
        for (int i = 0; i < corners.Length; i++)
        {
            CreateCylinder($"CornerStrut_{i + 1}", shaftGroup, new Vector3(corners[i].x, 0.59f, corners[i].y), new Vector3(0.055f, 0.34f, 0.055f), Quaternion.identity, brassMat, false);
        }

        // 柱身中央發光能源環
        CreateBox("Pillar_GlowBand", shaftGroup, new Vector3(0f, 0.59f, 0f), new Vector3(0.41f, 0.045f, 0.41f), Quaternion.identity, glowMat, false);
        CreateBox("Pillar_MidTrim_Low", shaftGroup, new Vector3(0f, 0.55f, 0f), new Vector3(0.44f, 0.025f, 0.44f), Quaternion.identity, bronzeMat, false);
        CreateBox("Pillar_MidTrim_High", shaftGroup, new Vector3(0f, 0.63f, 0f), new Vector3(0.44f, 0.025f, 0.44f), Quaternion.identity, bronzeMat, false);

        // 5. 頂部祭壇台面與齒輪感應槽
        CreateBox("Top_StoneSlab", topGroup, new Vector3(0f, 0.96f, 0f), new Vector3(0.62f, 0.08f, 0.62f), Quaternion.identity, stoneMidMat, false);
        CreateBox("Top_BronzeRim", topGroup, new Vector3(0f, 1.015f, 0f), new Vector3(0.54f, 0.03f, 0.54f), Quaternion.identity, bronzeMat, false);

        // 頂部發光圓形感應槽
        CreateCylinder("Top_SensorPlate", topGroup, new Vector3(0f, 1.032f, 0f), new Vector3(0.32f, 0.008f, 0.32f), Quaternion.identity, stoneDarkMat, false);
        CreateCylinder("Top_SensorGlowRing", topGroup, new Vector3(0f, 1.036f, 0f), new Vector3(0.24f, 0.006f, 0.24f), Quaternion.identity, glowMat, false);
        CreateCylinder("Top_SensorCore", topGroup, new Vector3(0f, 1.038f, 0f), new Vector3(0.14f, 0.006f, 0.14f), Quaternion.identity, brassMat, false);

        // 頂部 8 瓣小齒輪裝飾
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * 0.18f, 1.04f, Mathf.Sin(angle) * 0.18f);
            CreateBox($"Top_GearTooth_{i}", topGroup, pos, new Vector3(0.035f, 0.016f, 0.035f), Quaternion.Euler(0f, -i * 45f, 0f), brassMat, false);
        }

        // 6. 底座上方幽藍色點光源（讓玩家在暗處一眼看到放置點）
        GameObject lightObj = new GameObject("Pedestal_PointLight");
        lightObj.transform.SetParent(topGroup, false);
        lightObj.transform.localPosition = new Vector3(0f, 1.32f, 0f);
        Light pointLight = lightObj.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = glowColor;
        pointLight.intensity = 3.2f;
        pointLight.range = 3.5f;
        pointLight.shadows = LightShadows.None;

        // 7. 鑰匙放置定位點 (KeySnapPoint)
        GameObject snapPoint = new GameObject("KeySnapPoint");
        snapPoint.transform.SetParent(root.transform, false);
        snapPoint.transform.localPosition = new Vector3(0f, 1.24f, 0f);
        snapPoint.transform.localRotation = Quaternion.identity;

        // 8. 整體實體碰撞體（防止玩家穿過底座）
        BoxCollider solidCol = root.AddComponent<BoxCollider>();
        solidCol.center = new Vector3(0f, 0.52f, 0f);
        solidCol.size = new Vector3(0.68f, 1.04f, 0.68f);

        // 9. 互動感應區子物件（稍微比底座大一圈，方便 Raycast 或 Trigger 判定）
        GameObject triggerZone = new GameObject("InteractTriggerZone");
        triggerZone.transform.SetParent(root.transform, false);
        BoxCollider trigCol = triggerZone.AddComponent<BoxCollider>();
        trigCol.isTrigger = true;
        trigCol.center = new Vector3(0f, 1.05f, 0f);
        trigCol.size = new Vector3(1.1f, 1.2f, 1.1f);

        Selection.activeGameObject = root;

        EditorUtility.DisplayDialog(
            "「哥德機械感應底座」生成完成！",
            "已在場景中生成 1.05m 高的感應底座 (RitualPedestal)！\n\n" +
            "內含：\n" +
            "• 幽藍色發光感應環與點光源（與秘鑰完全搭套）\n" +
            "• KeySnapPoint：鑰匙放上時的對齊參考點\n" +
            "• InteractTriggerZone：已勾選 Is Trigger 的互動感應區\n\n" +
            "直接把它擺在第一、二關的出口門旁就能用囉！",
            "太棒了"
        );
    }

    private static Material CreateMaterial(string name, Shader shader, Color color, float smoothness, float metallic)
    {
        string path = $"{MatFolder}/{name}.mat";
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
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Quaternion localRot, Material mat, bool keepCollider)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = scale;
        obj.transform.localRotation = localRot;
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    private static GameObject CreateCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Quaternion localRot, Material mat, bool keepCollider)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = scale;
        obj.transform.localRotation = localRot;
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        if (!keepCollider) Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        return obj.transform;
    }
}