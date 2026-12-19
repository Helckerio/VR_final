using System.IO;
using UnityEngine;
using UnityEditor;

public class BuildRitualCrystalKey
{
    private const string MatFolder = "Assets/RitualKey_Materials";

    [MenuItem("Tools/一鍵生成「古銅發光水晶」機械秘鑰")]
    public static void GenerateKey()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            EditorUtility.DisplayDialog("找不到 URP Shader", "找不到 Universal Render Pipeline/Lit，請確認目前為 URP 專案。", "確定");
            return;
        }

        if (!AssetDatabase.IsValidFolder(MatFolder))
        {
            AssetDatabase.CreateFolder("Assets", "RitualKey_Materials");
        }

        // 1. 建立材質球
        Material bronzeMat = CreateMaterial("M_Key_AntiqueBronze", urpLit, new Color(0.38f, 0.28f, 0.18f), 0.38f, 0.85f);
        Material brassMat = CreateMaterial("M_Key_OrnateBrass", urpLit, new Color(0.72f, 0.54f, 0.22f), 0.55f, 0.92f);
        Material darkMetalMat = CreateMaterial("M_Key_DarkMetal", urpLit, new Color(0.14f, 0.14f, 0.16f), 0.40f, 0.75f);
        Material copperWireMat = CreateMaterial("M_Key_CopperWire", urpLit, new Color(0.62f, 0.32f, 0.18f), 0.45f, 0.88f);

        // 幽藍/青綠發光水晶材質 (高 Emission)
        Color crystalColor = new Color(0.18f, 0.76f, 1.0f);
        Material crystalMat = CreateMaterial("M_Key_GlowingCrystal", urpLit, crystalColor, 0.85f, 0.1f);
        crystalMat.SetColor("_EmissionColor", crystalColor * 4.5f);
        crystalMat.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(crystalMat);

        AssetDatabase.SaveAssets();

        // 2. 建立鑰匙根物件 (整體尺寸約 32cm x 13cm)
        GameObject keyRoot = new GameObject("RitualCrystalKey_Item");
        Undo.RegisterCreatedObjectUndo(keyRoot, "Generate Ritual Crystal Key");

        // 建立朝向統一的子層 (讓 Grab / 插槽判定更直覺)
        GameObject keyMesh = new GameObject("Key_Model");
        keyMesh.transform.SetParent(keyRoot.transform, false);

        // 3. 製作握柄區 (Bow - 齒輪與發光水晶核心)
        Transform bowGroup = CreateGroup("01_Bow_Handle", keyMesh.transform);
        bowGroup.localPosition = new Vector3(0f, 0.12f, 0f);

        // 外部古銅齒輪圈 (12個齒輪瓣拼成環狀)
        Transform cogRing = CreateGroup("CogRing_Outer", bowGroup);
        float radius = 0.052f;
        for (int i = 0; i < 12; i++)
        {
            float angle = i * (360f / 12f) * Mathf.Deg2Rad;
            Vector3 pos = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
            CreateBox($"Teeth_{i}", cogRing, pos, new Vector3(0.012f, 0.012f, 0.014f), Quaternion.Euler(0f, 0f, i * 30f), bronzeMat, false);
        }

        // 內外側雙層機械環
        CreateCylinder("Ring_Outer", cogRing, Vector3.zero, new Vector3(0.105f, 0.008f, 0.105f), Quaternion.Euler(90f, 0f, 0f), bronzeMat, false);
        CreateCylinder("Ring_Inner_Rim", cogRing, Vector3.zero, new Vector3(0.082f, 0.012f, 0.082f), Quaternion.Euler(90f, 0f, 0f), brassMat, false);

        // 哥德式固定十字架 / 機械支架
        CreateBox("Strut_H", bowGroup, Vector3.zero, new Vector3(0.085f, 0.012f, 0.012f), Quaternion.identity, brassMat, false);
        CreateBox("Strut_V", bowGroup, Vector3.zero, new Vector3(0.012f, 0.085f, 0.012f), Quaternion.identity, brassMat, false);

        // 發光水晶核心 (Crystal Core)
        GameObject crystalObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        crystalObj.name = "Crystal_Core";
        crystalObj.transform.SetParent(bowGroup, false);
        crystalObj.transform.localPosition = Vector3.zero;
        crystalObj.transform.localScale = new Vector3(0.024f, 0.026f, 0.024f);
        crystalObj.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        crystalObj.GetComponent<MeshRenderer>().sharedMaterial = crystalMat;
        Object.DestroyImmediate(crystalObj.GetComponent<Collider>());

        // 水晶上下尖角與棱柱
        CreateConeCap("Crystal_Tip_F", bowGroup, new Vector3(0f, 0f, 0.026f), new Vector3(0.022f, 0.022f, 0.022f), Quaternion.Euler(0f, 0f, 45f), crystalMat);
        CreateConeCap("Crystal_Tip_B", bowGroup, new Vector3(0f, 0f, -0.026f), new Vector3(0.022f, 0.022f, -0.022f), Quaternion.Euler(0f, 0f, 45f), crystalMat);

        // 水晶機械環與導線
        CreateCylinder("Crystal_Cage_Rim", bowGroup, Vector3.zero, new Vector3(0.034f, 0.005f, 0.034f), Quaternion.Euler(90f, 0f, 0f), brassMat, false);
        CreateBox("Cage_Clamp1", bowGroup, new Vector3(0.014f, 0f, 0f), new Vector3(0.004f, 0.012f, 0.045f), Quaternion.identity, darkMetalMat, false);
        CreateBox("Cage_Clamp2", bowGroup, new Vector3(-0.014f, 0f, 0f), new Vector3(0.004f, 0.012f, 0.045f), Quaternion.identity, darkMetalMat, false);

        // 水晶內置點光源 (發出幽藍色光芒)
        GameObject lightObj = new GameObject("Crystal_PointLight");
        lightObj.transform.SetParent(bowGroup, false);
        lightObj.transform.localPosition = Vector3.zero;
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = crystalColor;
        light.intensity = 2.2f;
        light.range = 1.6f;
        light.shadows = LightShadows.None;

        // 4. 握柄與鑰身銜接點 (Collar)
        Transform neckGroup = CreateGroup("02_Neck", keyMesh.transform);
        CreateCylinder("Neck_Base", neckGroup, new Vector3(0f, 0.065f, 0f), new Vector3(0.028f, 0.015f, 0.028f), Quaternion.identity, bronzeMat, false);
        CreateCylinder("Neck_Ring_Brass", neckGroup, new Vector3(0f, 0.052f, 0f), new Vector3(0.032f, 0.006f, 0.032f), Quaternion.identity, brassMat, false);
        CreateCylinder("Neck_Detail", neckGroup, new Vector3(0f, 0.045f, 0f), new Vector3(0.022f, 0.012f, 0.022f), Quaternion.identity, darkMetalMat, false);

        // 5. 鑰身 (Shaft / Stem - 機械刻紋主軸)
        Transform shaftGroup = CreateGroup("03_Shaft", keyMesh.transform);
        CreateCylinder("Main_Stem", shaftGroup, new Vector3(0f, -0.055f, 0f), new Vector3(0.015f, 0.11f, 0.015f), Quaternion.identity, bronzeMat, false);

        // 機械纏繞導線 / 裝飾肋條
        for (int i = 0; i < 4; i++)
        {
            float yPos = 0.02f - (i * 0.045f);
            CreateCylinder($"Stem_Rib_{i}", shaftGroup, new Vector3(0f, yPos, 0f), new Vector3(0.019f, 0.004f, 0.019f), Quaternion.identity, brassMat, false);
        }
        // 鑰身中央螺旋銅線圈
        CreateCylinder("Copper_Coil", shaftGroup, new Vector3(0f, -0.055f, 0f), new Vector3(0.017f, 0.035f, 0.017f), Quaternion.identity, copperWireMat, false);

        // 6. 鑰齒區 (Bit - 齒輪機械儀式扣)
        Transform bitGroup = CreateGroup("04_Bit_Teeth", keyMesh.transform);
        bitGroup.localPosition = new Vector3(0f, -0.16f, 0f);

        CreateCylinder("Bit_EndCap", bitGroup, new Vector3(0f, 0.025f, 0f), new Vector3(0.022f, 0.008f, 0.022f), Quaternion.identity, brassMat, false);
        CreateCylinder("Bit_Tip", bitGroup, new Vector3(0f, 0.01f, 0f), new Vector3(0.016f, 0.012f, 0.016f), Quaternion.identity, darkMetalMat, false);

        // 機械齒牙 (朝向 -X 延伸)
        CreateBox("Bit_Flange_Base", bitGroup, new Vector3(-0.022f, 0.032f, 0f), new Vector3(0.028f, 0.045f, 0.008f), Quaternion.identity, bronzeMat, false);
        CreateBox("Bit_Tooth_Upper", bitGroup, new Vector3(-0.036f, 0.044f, 0f), new Vector3(0.012f, 0.008f, 0.008f), Quaternion.identity, brassMat, false);
        CreateBox("Bit_Tooth_Lower", bitGroup, new Vector3(-0.036f, 0.022f, 0f), new Vector3(0.014f, 0.010f, 0.008f), Quaternion.identity, brassMat, false);
        CreateBox("Bit_Center_Groove", bitGroup, new Vector3(-0.022f, 0.032f, 0.005f), new Vector3(0.016f, 0.006f, 0.002f), Quaternion.identity, darkMetalMat, false);

        // 7. 物理碰撞與互動設定 (設定 Box Collider 包裹整把鑰匙，方便抓取)
        BoxCollider collider = keyRoot.AddComponent<BoxCollider>();
        collider.center = new Vector3(-0.008f, -0.01f, 0f);
        collider.size = new Vector3(0.125f, 0.36f, 0.075f);

        Rigidbody rb = keyRoot.AddComponent<Rigidbody>();
        rb.isKinematic = true; // 預設為靜態或待抓取

        // 標記為 Grabable / Item
        keyRoot.tag = "Respawn"; // 可視專案腳本改為自訂 Tag

        Selection.activeGameObject = keyRoot;

        EditorUtility.DisplayDialog(
            "「古銅發光水晶」秘鑰生成完成！",
            "已在場景中生成 32cm 機械儀式秘鑰！\n\n" +
            "🌟 亮點功能：\n" +
            "1. 內置發光水晶（帶 URP Emission）與點光源，暗處非常醒目！\n" +
            "2. 整合古銅、黃銅、銅導線與多面體水晶。\n" +
            "3. 已附加 Box Collider 與 Rigidbody。\n\n" +
            "可以直接拖曳到關卡中當作鑰匙，或製作成 Prefab 重複使用！",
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

    private static GameObject CreateConeCap(string name, Transform parent, Vector3 localPos, Vector3 scale, Quaternion localRot, Material mat)
    {
        // 用旋轉45度的立方體切出水晶尖角
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = scale;
        obj.transform.localRotation = localRot;
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        return obj.transform;
    }
}