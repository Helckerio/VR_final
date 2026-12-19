using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public class BuildLevel2Mansion
{
    private const string MatFolder = "Assets/Level2_Mansion_Materials";
    private const string TexFolder = "Assets/Level2_Mansion_Materials/Textures";

    private const float WallHeight = 4.2f;
    private const float WallThick = 0.4f;
    private const float DoorHeight = 3.2f;

    [MenuItem("Tools/一鍵生成第二關 3D 場景 (惡靈宅邸)")]
    public static void GenerateMansion()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            EditorUtility.DisplayDialog("找不到 URP Shader", "找不到 Universal Render Pipeline/Lit，請確認目前為 URP 專案。", "確定");
            return;
        }

        EnsureFolders();

        // 若場上已有先前生成的宅邸，先詢問是否重建
        GameObject existing = GameObject.Find("Level2_HauntedMansion");
        if (existing != null)
        {
            if (!EditorUtility.DisplayDialog("重新生成場景", "場景中已存在 Level2_HauntedMansion，是否刪除舊的並重新生成？", "重新生成", "取消"))
            {
                return;
            }
            Undo.DestroyObjectImmediate(existing);
        }

        // 1. 生成程序化貼圖與原生 URP 材質
        Texture2D floorTex = CreateWoodPlankTexture("FloorWood.png");
        Texture2D wallTex = CreateWallpaperTexture("MansionWallpaper.png");
        Texture2D stoneTex = CreateStoneTexture("GothicStone.png");
        Texture2D carpetTex = CreateCarpetTexture("CrimsonCarpet.png");
        AssetDatabase.Refresh();

        Material floorMat = CreateUrpMaterial("M_Mansion_Floor", urpLit, new Color(0.38f, 0.27f, 0.19f), floorTex, new Vector2(10f, 10f), 0.25f);
        Material wallMat = CreateUrpMaterial("M_Mansion_Wall", urpLit, new Color(0.55f, 0.50f, 0.46f), wallTex, new Vector2(2f, 1f), 0.15f);
        Material ceilingMat = CreateUrpMaterial("M_Mansion_Ceiling", urpLit, new Color(0.16f, 0.14f, 0.13f), stoneTex, new Vector2(8f, 8f), 0.1f);
        Material woodDarkMat = CreateUrpMaterial("M_Mansion_DarkWood", urpLit, new Color(0.22f, 0.14f, 0.09f), floorTex, new Vector2(1f, 1f), 0.3f);
        Material stoneMat = CreateUrpMaterial("M_Mansion_Stone", urpLit, new Color(0.42f, 0.41f, 0.44f), stoneTex, new Vector2(1f, 2f), 0.2f);
        Material carpetMat = CreateUrpMaterial("M_Mansion_Carpet", urpLit, new Color(0.48f, 0.08f, 0.10f), carpetTex, new Vector2(1f, 4f), 0.1f);
        Material fabricMat = CreateUrpMaterial("M_Mansion_Fabric", urpLit, new Color(0.26f, 0.12f, 0.14f), carpetTex, new Vector2(2f, 2f), 0.15f);
        Material artMat = CreateUrpMaterial("M_Mansion_Painting", urpLit, new Color(0.16f, 0.18f, 0.20f), stoneTex, new Vector2(1f, 1f), 0.25f);
        Material warmBulbMat = CreateEmissiveMaterial("M_Lamp_Warm", urpLit, new Color(1.0f, 0.78f, 0.45f), 2.5f);
        Material exitBulbMat = CreateEmissiveMaterial("M_Lamp_Exit", urpLit, new Color(0.45f, 0.95f, 0.80f), 2.5f);

        // 2. 建立場景根節點與分類
        GameObject root = new GameObject("Level2_HauntedMansion");
        Undo.RegisterCreatedObjectUndo(root, "Generate Level 2 Haunted Mansion");

        Transform structure = CreateGroup("01_Structure", root.transform);
        Transform decor = CreateGroup("02_Decor_And_Pillars", root.transform);
        Transform furniture = CreateGroup("03_Furniture", root.transform);
        Transform lighting = CreateGroup("04_Lighting", root.transform);
        Transform markers = CreateGroup("05_Reference_Markers", root.transform);

        // 3. 地板與天花板 (32m x 32m，地板上表面精準在 Y = 0)
        CreateBox("Floor_Main", structure, new Vector3(0f, -0.2f, 0f), new Vector3(32.4f, 0.4f, 32.4f), floorMat, true);
        CreateBox("Ceiling_Main", structure, new Vector3(0f, WallHeight + 0.2f, 0f), new Vector3(32.4f, 0.4f, 32.4f), ceilingMat, true);

        // 4. 外牆 (X = ±16, Z = ±16)
        CreateBox("Wall_Outer_West", structure, new Vector3(-16f, WallHeight * 0.5f, 0f), new Vector3(WallThick, WallHeight, 32.4f), wallMat, true);
        CreateBox("Wall_Outer_East", structure, new Vector3(16f, WallHeight * 0.5f, 0f), new Vector3(WallThick, WallHeight, 32.4f), wallMat, true);
        CreateBox("Wall_Outer_South", structure, new Vector3(0f, WallHeight * 0.5f, -16f), new Vector3(31.6f, WallHeight, WallThick), wallMat, true);
        CreateBox("Wall_Outer_North", structure, new Vector3(0f, WallHeight * 0.5f, 16f), new Vector3(31.6f, WallHeight, WallThick), wallMat, true);

        // 5. 內牆與寬大門框 (所有門洞皆寬 3.0m~4.4m、高 3.2m，怪物絕不卡牆)
        // 左右縱向主牆 (X = -7 與 X = +7)，各開 4 個 3m 寬連通門
        float[] wingDoorZ = { -12.5f, -4.0f, 4.5f, 12.5f };
        float[] wingDoorW = { 3.0f, 3.0f, 3.0f, 3.0f };
        BuildWallWithDoors("Wall_Inner_West", structure, true, -7f, -15.8f, 15.8f, wingDoorZ, wingDoorW, wallMat, woodDarkMat);
        BuildWallWithDoors("Wall_Inner_East", structure, true, 7f, -15.8f, 15.8f, wingDoorZ, wingDoorW, wallMat, woodDarkMat);

        // 中央大廳南/北拱門牆 (Z = -9 與 Z = +9)，各開 4.4m 寬大門
        BuildWallWithDoors("Wall_Hall_South", structure, false, -9f, -6.8f, 6.8f, new[] { 0f }, new[] { 4.4f }, wallMat, woodDarkMat);
        BuildWallWithDoors("Wall_Hall_North", structure, false, 9f, -6.8f, 6.8f, new[] { 0f }, new[] { 4.4f }, wallMat, woodDarkMat);

        // 西翼與東翼前後房隔間牆 (Z = 0)，各開 3.0m 寬連通門
        BuildWallWithDoors("Wall_West_Divider", structure, false, 0f, -15.8f, -7.2f, new[] { -11.5f }, new[] { 3.0f }, wallMat, woodDarkMat);
        BuildWallWithDoors("Wall_East_Divider", structure, false, 0f, 7.2f, 15.8f, new[] { 11.5f }, new[] { 3.0f }, wallMat, woodDarkMat);

        // 天花板木橫樑 (純裝飾無碰撞)
        for (float z = -12f; z <= 12f; z += 6f)
        {
            CreateBox($"CeilingBeam_Z{z}", decor, new Vector3(0f, WallHeight - 0.18f, z), new Vector3(31.5f, 0.36f, 0.35f), woodDarkMat, false);
        }

        // 6. 中央大廳四根哥德式石柱與長紅毯
        Vector2[] pillarCoords =
        {
            new Vector2(-3.8f, -4.5f),
            new Vector2(3.8f, -4.5f),
            new Vector2(-3.8f, 4.5f),
            new Vector2(3.8f, 4.5f)
        };
        for (int i = 0; i < pillarCoords.Length; i++)
        {
            BuildGothicPillar($"Pillar_{i + 1}", decor, new Vector3(pillarCoords[i].x, 0f, pillarCoords[i].y), stoneMat, woodDarkMat);
        }

        // 地毯 (無碰撞體，防止角色或 NavMesh 絆腳)
        CreateBox("Carpet_MainHall", decor, new Vector3(0f, 0.015f, 0f), new Vector3(3.2f, 0.03f, 29.0f), carpetMat, false);
        CreateBox("Carpet_WestCross", decor, new Vector3(-11.5f, 0.015f, 0f), new Vector3(2.4f, 0.03f, 26.0f), carpetMat, false);
        CreateBox("Carpet_EastCross", decor, new Vector3(11.5f, 0.015f, 0f), new Vector3(2.4f, 0.03f, 26.0f), carpetMat, false);

        // 北方終點裝飾門框（方便你把出口門跟底座擺在這裡）
        BuildExitFrame("Exit_GrandDoorFrame", decor, new Vector3(0f, 0f, 15.68f), woodDarkMat, stoneMat);

        // 7. 各區域家具擺設（皆預留 >= 2.3m 逃跑通道）
        // --- 南方起點玄關 ---
        BuildTable("Foyer_Console_L", furniture, new Vector3(-4.2f, 0f, -15.2f), new Vector3(2.0f, 0.9f, 0.7f), woodDarkMat);
        BuildTable("Foyer_Console_R", furniture, new Vector3(4.2f, 0f, -15.2f), new Vector3(2.0f, 0.9f, 0.7f), woodDarkMat);

        // --- 中央大廳展示長桌 ---
        BuildTable("Hall_CenterTable", furniture, new Vector3(0f, 0f, 0f), new Vector3(2.2f, 0.95f, 3.8f), woodDarkMat);

        // --- 西南書房 (SW Library) ---
        BuildBookshelf("SW_Shelf_Wall1", furniture, new Vector3(-15.35f, 0f, -12.0f), 90f, woodDarkMat, fabricMat);
        BuildBookshelf("SW_Shelf_Wall2", furniture, new Vector3(-15.35f, 0f, -8.0f), 90f, woodDarkMat, fabricMat);
        BuildBookshelf("SW_Shelf_Wall3", furniture, new Vector3(-15.35f, 0f, -4.0f), 90f, woodDarkMat, fabricMat);
        // 中央雙面書櫃島（極佳的甩開鬼怪視線遮蔽物）
        CreateBox("SW_Bookshelf_Island", furniture, new Vector3(-11.5f, 1.45f, -8.2f), new Vector3(0.9f, 2.9f, 4.0f), woodDarkMat, true);
        BuildTable("SW_StudyDesk", furniture, new Vector3(-11.5f, 0f, -14.8f), new Vector3(2.4f, 0.85f, 1.0f), woodDarkMat);

        // --- 西北餐廳 (NW Dining Hall) ---
        BuildTable("NW_BanquetTable", furniture, new Vector3(-11.8f, 0f, 8.2f), new Vector3(1.6f, 0.9f, 6.2f), woodDarkMat);
        float[] chairZ = { 6.2f, 8.2f, 10.2f };
        for (int i = 0; i < chairZ.Length; i++)
        {
            BuildChair($"NW_Chair_L{i + 1}", furniture, new Vector3(-12.95f, 0f, chairZ[i]), 85f + i * 7f, woodDarkMat, fabricMat);
            BuildChair($"NW_Chair_R{i + 1}", furniture, new Vector3(-10.65f, 0f, chairZ[i]), -95f - i * 5f, woodDarkMat, fabricMat);
        }
        CreateBox("NW_Sideboard", furniture, new Vector3(-11.8f, 0.55f, 15.2f), new Vector3(3.0f, 1.1f, 0.8f), woodDarkMat, true);

        // --- 東南畫廊 (SE Gallery) ---
        BuildPainting("SE_Painting_1", decor, new Vector3(15.74f, 2.2f, -12.0f), -90f, 2.4f, 1.5f, woodDarkMat, artMat);
        BuildPainting("SE_Painting_2", decor, new Vector3(15.74f, 2.2f, -8.0f), -90f, 2.4f, 1.5f, woodDarkMat, artMat);
        BuildPainting("SE_Painting_3", decor, new Vector3(15.74f, 2.2f, -4.0f), -90f, 2.4f, 1.5f, woodDarkMat, artMat);
        // 中央隔間屏風（遮蔽視線用）
        CreateBox("SE_Gallery_Divider", furniture, new Vector3(11.5f, 1.4f, -8.2f), new Vector3(0.45f, 2.8f, 4.2f), wallMat, true);
        BuildPainting("SE_Divider_Art_W", decor, new Vector3(11.24f, 1.9f, -8.2f), -90f, 2.0f, 1.3f, woodDarkMat, artMat);
        BuildPainting("SE_Divider_Art_E", decor, new Vector3(11.76f, 1.9f, -8.2f), 90f, 2.0f, 1.3f, woodDarkMat, artMat);
        CreateBox("SE_Bench", furniture, new Vector3(11.5f, 0.28f, -15.0f), new Vector3(2.6f, 0.56f, 0.7f), fabricMat, true);

        // --- 東北臥室與儲藏室 (NE Quarters & Storage) ---
        BuildBed("NE_Bed", furniture, new Vector3(13.8f, 0f, 13.6f), woodDarkMat, fabricMat);
        CreateBox("NE_Wardrobe", furniture, new Vector3(15.2f, 1.45f, 6.5f), new Vector3(0.9f, 2.9f, 2.2f), woodDarkMat, true);
        // 中央儲藏木箱堆（繞柱躲鬼用）
        CreateBox("NE_Crate_Main1", furniture, new Vector3(11.2f, 0.65f, 7.2f), new Vector3(1.3f, 1.3f, 1.3f), woodDarkMat, true);
        CreateBox("NE_Crate_Main2", furniture, new Vector3(11.2f, 0.55f, 8.6f), new Vector3(1.1f, 1.1f, 1.1f), woodDarkMat, true);
        CreateBox("NE_Crate_Top", furniture, new Vector3(11.2f, 1.72f, 7.5f), new Vector3(0.85f, 0.85f, 0.85f), woodDarkMat, true);
        CreateBox("NE_Crate_Corner", furniture, new Vector3(14.7f, 0.55f, 1.8f), new Vector3(1.1f, 1.1f, 1.1f), woodDarkMat, true);

        // 8. 恐怖氛圍吊燈與 URP 點光源
        Color warmHorror = new Color(1.0f, 0.66f, 0.36f);
        Color exitEerie = new Color(0.45f, 0.90f, 0.76f);

        BuildHangingLamp("Lamp_Foyer", lighting, new Vector3(0f, WallHeight, -12.5f), warmHorror, 22f, 13f, true, woodDarkMat, warmBulbMat);
        BuildHangingLamp("Lamp_MainHall_Center", lighting, new Vector3(0f, WallHeight, 0f), warmHorror, 28f, 16f, true, woodDarkMat, warmBulbMat);
        BuildHangingLamp("Lamp_NorthExit", lighting, new Vector3(0f, WallHeight, 13.0f), exitEerie, 24f, 13f, false, woodDarkMat, exitBulbMat);

        BuildHangingLamp("Lamp_SW_Library", lighting, new Vector3(-11.5f, WallHeight, -8.2f), warmHorror, 20f, 14f, false, woodDarkMat, warmBulbMat);
        BuildHangingLamp("Lamp_NW_Dining", lighting, new Vector3(-11.5f, WallHeight, 8.2f), warmHorror, 20f, 14f, false, woodDarkMat, warmBulbMat);
        BuildHangingLamp("Lamp_SE_Gallery", lighting, new Vector3(11.5f, WallHeight, -8.2f), warmHorror, 20f, 14f, false, woodDarkMat, warmBulbMat);
        BuildHangingLamp("Lamp_NE_Bedroom", lighting, new Vector3(11.5f, WallHeight, 8.2f), warmHorror, 20f, 14f, false, woodDarkMat, warmBulbMat);

        // 9. 放置純參考空座標（不含任何腳本與碰撞，方便你擺放主角、鬼怪與出口）
        CreateMarker("Ref_PlayerStart (南方起點)", markers, new Vector3(0f, 0f, -13.2f));
        CreateMarker("Ref_GhostStart (中央大廳北側)", markers, new Vector3(0f, 0f, 6.2f));
        CreateMarker("Ref_ExitDoorSpot (北方出口區)", markers, new Vector3(0f, 0f, 14.5f));

        // 10. 調整環境暗度與霧氣，並暫時關閉預設太陽光讓恐怖氣氛立刻出現
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.06f, 0.06f, 0.09f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.03f, 0.03f, 0.05f);
        RenderSettings.fogDensity = 0.032f;

        Light[] sceneLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (Light l in sceneLights)
        {
            if (l.type == LightType.Directional && l.gameObject.activeInHierarchy)
            {
                Undo.RecordObject(l.gameObject, "Disable Directional Light for Horror Mood");
                l.gameObject.SetActive(false);
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = root;

        EditorUtility.DisplayDialog(
            "第二關《惡靈宅邸》生成完成！",
            "已自動建立 32m x 32m 惡靈宅邸場景與 URP 材質。\n\n" +
            "接下來只要：\n" +
            "1. 選取 Level2_HauntedMansion 加上 NavMesh Surface 並按 Bake。\n" +
            "2. 放入你的 Player、鬼怪、鑰匙與出口門。\n" +
            "3. 按 Ctrl + S 儲存場景！\n\n" +
            "(提示：已幫你先隱藏原本的 Directional Light 以營造陰暗氛圍)",
            "太棒了"
        );
    }

    private static void BuildWallWithDoors(
        string groupName,
        Transform parent,
        bool alongZ,
        float fixedCoord,
        float start,
        float end,
        float[] doorCenters,
        float[] doorWidths,
        Material wallMat,
        Material frameMat)
    {
        Transform group = CreateGroup(groupName, parent);
        float cursor = start;

        for (int i = 0; i < doorCenters.Length; i++)
        {
            float openStart = doorCenters[i] - doorWidths[i] * 0.5f;
            float openEnd = doorCenters[i] + doorWidths[i] * 0.5f;

            // 門洞前的實心牆段
            if (openStart > cursor + 0.05f)
            {
                float segLen = openStart - cursor;
                float segMid = (cursor + openStart) * 0.5f;
                Vector3 pos = alongZ
                    ? new Vector3(fixedCoord, WallHeight * 0.5f, segMid)
                    : new Vector3(segMid, WallHeight * 0.5f, fixedCoord);
                Vector3 size = alongZ
                    ? new Vector3(WallThick, WallHeight, segLen)
                    : new Vector3(segLen, WallHeight, WallThick);
                CreateBox($"Seg_{i}", group, pos, size, wallMat, true);
            }

            // 門洞上方門楣牆
            float lintelH = WallHeight - DoorHeight;
            Vector3 lintelPos = alongZ
                ? new Vector3(fixedCoord, DoorHeight + lintelH * 0.5f, doorCenters[i])
                : new Vector3(doorCenters[i], DoorHeight + lintelH * 0.5f, fixedCoord);
            Vector3 lintelSize = alongZ
                ? new Vector3(WallThick, lintelH, doorWidths[i])
                : new Vector3(doorWidths[i], lintelH, WallThick);
            CreateBox($"Lintel_{i}", group, lintelPos, lintelSize, wallMat, true);

            // 深色木質門框裝飾（純裝飾無碰撞，確保開口維持最大寬度）
            float frameThick = WallThick + 0.08f;
            Vector3 postSize = alongZ
                ? new Vector3(frameThick, DoorHeight, 0.14f)
                : new Vector3(0.14f, DoorHeight, frameThick);

            Vector3 p1 = alongZ
                ? new Vector3(fixedCoord, DoorHeight * 0.5f, openStart + 0.07f)
                : new Vector3(openStart + 0.07f, DoorHeight * 0.5f, fixedCoord);
            Vector3 p2 = alongZ
                ? new Vector3(fixedCoord, DoorHeight * 0.5f, openEnd - 0.07f)
                : new Vector3(openEnd - 0.07f, DoorHeight * 0.5f, fixedCoord);
            Vector3 topPos = alongZ
                ? new Vector3(fixedCoord, DoorHeight - 0.07f, doorCenters[i])
                : new Vector3(doorCenters[i], DoorHeight - 0.07f, fixedCoord);
            Vector3 topSize = alongZ
                ? new Vector3(frameThick, 0.14f, doorWidths[i])
                : new Vector3(doorWidths[i], 0.14f, frameThick);

            CreateBox($"FrameL_{i}", group, p1, postSize, frameMat, false);
            CreateBox($"FrameR_{i}", group, p2, postSize, frameMat, false);
            CreateBox($"FrameTop_{i}", group, topPos, topSize, frameMat, false);

            cursor = openEnd;
        }

        // 最後一段實心牆
        if (end > cursor + 0.05f)
        {
            float segLen = end - cursor;
            float segMid = (cursor + end) * 0.5f;
            Vector3 pos = alongZ
                ? new Vector3(fixedCoord, WallHeight * 0.5f, segMid)
                : new Vector3(segMid, WallHeight * 0.5f, fixedCoord);
            Vector3 size = alongZ
                ? new Vector3(WallThick, WallHeight, segLen)
                : new Vector3(segLen, WallHeight, WallThick);
            CreateBox("Seg_End", group, pos, size, wallMat, true);
        }
    }

    private static void BuildGothicPillar(string name, Transform parent, Vector3 basePos, Material stoneMat, Material trimMat)
    {
        Transform g = CreateGroup(name, parent);
        g.position = basePos;
        CreateBox("Shaft", g, new Vector3(0f, WallHeight * 0.5f, 0f), new Vector3(0.75f, WallHeight, 0.75f), stoneMat, true);
        CreateBox("BasePlinth", g, new Vector3(0f, 0.25f, 0f), new Vector3(1.05f, 0.5f, 1.05f), trimMat, true);
        CreateBox("Capital", g, new Vector3(0f, WallHeight - 0.2f, 0f), new Vector3(1.05f, 0.4f, 1.05f), trimMat, false);
    }

    private static void BuildExitFrame(string name, Transform parent, Vector3 basePos, Material woodMat, Material stoneMat)
    {
        Transform g = CreateGroup(name, parent);
        g.position = basePos;
        CreateBox("ExitPillar_L", g, new Vector3(-1.7f, 1.75f, 0f), new Vector3(0.35f, 3.5f, 0.4f), stoneMat, false);
        CreateBox("ExitPillar_R", g, new Vector3(1.7f, 1.75f, 0f), new Vector3(0.35f, 3.5f, 0.4f), stoneMat, false);
        CreateBox("ExitArch_Top", g, new Vector3(0f, 3.55f, 0f), new Vector3(3.8f, 0.45f, 0.45f), stoneMat, false);
        CreateBox("ExitTrim", g, new Vector3(0f, 3.25f, -0.05f), new Vector3(3.1f, 0.16f, 0.3f), woodMat, false);
    }

    private static void BuildTable(string name, Transform parent, Vector3 basePos, Vector3 size, Material woodMat)
    {
        Transform g = CreateGroup(name, parent);
        g.position = basePos;
        float topH = 0.1f;
        float legH = size.y - topH;

        CreateBox("Top", g, new Vector3(0f, size.y - topH * 0.5f, 0f), new Vector3(size.x, topH, size.z), woodMat, true);

        float lx = size.x * 0.5f - 0.12f;
        float lz = size.z * 0.5f - 0.12f;
        CreateBox("Leg1", g, new Vector3(-lx, legH * 0.5f, -lz), new Vector3(0.12f, legH, 0.12f), woodMat, true);
        CreateBox("Leg2", g, new Vector3(lx, legH * 0.5f, -lz), new Vector3(0.12f, legH, 0.12f), woodMat, true);
        CreateBox("Leg3", g, new Vector3(-lx, legH * 0.5f, lz), new Vector3(0.12f, legH, 0.12f), woodMat, true);
        CreateBox("Leg4", g, new Vector3(lx, legH * 0.5f, lz), new Vector3(0.12f, legH, 0.12f), woodMat, true);
    }

    private static void BuildChair(string name, Transform parent, Vector3 basePos, float rotY, Material woodMat, Material seatMat)
    {
        Transform g = CreateGroup(name, parent);
        g.position = basePos;
        g.rotation = Quaternion.Euler(0f, rotY, 0f);
        CreateBox("Seat", g, new Vector3(0f, 0.48f, 0f), new Vector3(0.5f, 0.08f, 0.5f), seatMat, true);
        CreateBox("Backrest", g, new Vector3(0f, 0.88f, -0.22f), new Vector3(0.5f, 0.72f, 0.07f), woodMat, true);
        CreateBox("Base", g, new Vector3(0f, 0.22f, 0f), new Vector3(0.42f, 0.44f, 0.42f), woodMat, false);
    }

    private static void BuildBookshelf(string name, Transform parent, Vector3 basePos, float rotY, Material woodMat, Material bookMat)
    {
        Transform g = CreateGroup(name, parent);
        g.position = basePos;
        g.rotation = Quaternion.Euler(0f, rotY, 0f);
        CreateBox("Frame", g, new Vector3(0f, 1.5f, 0f), new Vector3(2.4f, 3.0f, 0.55f), woodMat, true);
        for (int i = 0; i < 4; i++)
        {
            CreateBox($"BooksRow_{i}", g, new Vector3(0f, 0.55f + i * 0.65f, 0.18f), new Vector3(2.1f, 0.35f, 0.24f), bookMat, false);
        }
    }

    private static void BuildBed(string name, Transform parent, Vector3 basePos, Material woodMat, Material sheetMat)
    {
        Transform g = CreateGroup(name, parent);
        g.position = basePos;
        CreateBox("Frame", g, new Vector3(0f, 0.25f, 0f), new Vector3(2.4f, 0.5f, 2.0f), woodMat, true);
        CreateBox("Mattress", g, new Vector3(0f, 0.58f, 0f), new Vector3(2.25f, 0.26f, 1.85f), sheetMat, true);
        CreateBox("Headboard", g, new Vector3(1.18f, 0.85f, 0f), new Vector3(0.14f, 1.7f, 2.05f), woodMat, true);
    }

    private static void BuildPainting(string name, Transform parent, Vector3 pos, float rotY, float width, float height, Material frameMat, Material canvasMat)
    {
        Transform g = CreateGroup(name, parent);
        g.position = pos;
        g.rotation = Quaternion.Euler(0f, rotY, 0f);
        CreateBox("Frame", g, Vector3.zero, new Vector3(width, height, 0.08f), frameMat, false);
        CreateBox("Canvas", g, new Vector3(0f, 0f, 0.03f), new Vector3(width - 0.2f, height - 0.2f, 0.05f), canvasMat, false);
    }

    private static void BuildHangingLamp(
        string name,
        Transform parent,
        Vector3 ceilingPos,
        Color lightColor,
        float intensity,
        float range,
        bool castShadows,
        Material rodMat,
        Material bulbMat)
    {
        Transform g = CreateGroup(name, parent);
        g.position = ceilingPos;

        CreateBox("Chain", g, new Vector3(0f, -0.35f, 0f), new Vector3(0.06f, 0.7f, 0.06f), rodMat, false);
        CreateBox("Holder", g, new Vector3(0f, -0.72f, 0f), new Vector3(0.45f, 0.08f, 0.45f), rodMat, false);

        GameObject bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bulb.name = "Bulb";
        bulb.transform.SetParent(g, false);
        bulb.transform.localPosition = new Vector3(0f, -0.88f, 0f);
        bulb.transform.localScale = new Vector3(0.28f, 0.28f, 0.28f);
        Object.DestroyImmediate(bulb.GetComponent<Collider>());
        bulb.GetComponent<MeshRenderer>().sharedMaterial = bulbMat;

        GameObject lightObj = new GameObject("PointLight");
        lightObj.transform.SetParent(g, false);
        lightObj.transform.localPosition = new Vector3(0f, -1.05f, 0f);
        Light pointLight = lightObj.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = lightColor;
        pointLight.intensity = intensity;
        pointLight.range = range;
        pointLight.shadows = castShadows ? LightShadows.Soft : LightShadows.None;
    }

    private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        obj.name = name;
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = localPos;
        obj.transform.localScale = scale;
        obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
        obj.isStatic = true;

        if (!keepCollider)
        {
            Collider col = obj.GetComponent<Collider>();
            if (col != null) Object.DestroyImmediate(col);
        }
        return obj;
    }

    private static Transform CreateGroup(string name, Transform parent)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        return obj.transform;
    }

    private static void CreateMarker(string name, Transform parent, Vector3 pos)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.position = pos;
    }

    private static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder(MatFolder))
        {
            AssetDatabase.CreateFolder("Assets", "Level2_Mansion_Materials");
        }
        if (!AssetDatabase.IsValidFolder(TexFolder))
        {
            AssetDatabase.CreateFolder(MatFolder, "Textures");
        }
    }

    private static Material CreateUrpMaterial(string matName, Shader shader, Color baseColor, Texture2D tex, Vector2 tiling, float smoothness)
    {
        string path = $"{MatFolder}/{matName}.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }

        mat.shader = shader;
        mat.SetColor("_BaseColor", baseColor);
        mat.SetFloat("_Smoothness", smoothness);
        mat.SetFloat("_Metallic", 0f);
        if (tex != null)
        {
            mat.SetTexture("_BaseMap", tex);
            mat.SetTextureScale("_BaseMap", tiling);
        }
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Material CreateEmissiveMaterial(string matName, Shader shader, Color color, float emissionMult)
    {
        Material mat = CreateUrpMaterial(matName, shader, color, null, Vector2.one, 0.2f);
        mat.SetColor("_EmissionColor", color * emissionMult);
        mat.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Texture2D CreateWoodPlankTexture(string fileName)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        for (int y = 0; y < size; y++)
        {
            bool horizontalSeam = (y % 64) < 2;
            int plankRow = y / 64;
            for (int x = 0; x < size; x++)
            {
                int offsetX = (x + plankRow * 96) % size;
                bool verticalSeam = (offsetX % 128) < 2;
                float grain = Mathf.PerlinNoise(x * 0.03f, y * 0.22f) * 0.22f;
                float shade = (horizontalSeam || verticalSeam) ? 0.35f : (0.78f + grain);
                tex.SetPixel(x, y, new Color(shade, shade * 0.94f, shade * 0.88f));
            }
        }
        return SaveTexturePng(tex, fileName);
    }

    private static Texture2D CreateWallpaperTexture(string fileName)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        for (int y = 0; y < size; y++)
        {
            bool wainscot = y < 68;
            bool trimLine = y >= 68 && y < 74;
            for (int x = 0; x < size; x++)
            {
                float grime = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.2f;
                if (trimLine)
                {
                    tex.SetPixel(x, y, new Color(0.28f, 0.22f, 0.18f));
                }
                else if (wainscot)
                {
                    float panel = ((x % 64) < 4) ? 0.25f : 0.42f;
                    tex.SetPixel(x, y, new Color(panel - grime * 0.3f, (panel - grime * 0.3f) * 0.85f, (panel - grime * 0.3f) * 0.72f));
                }
                else
                {
                    bool stripe = (x % 16) < 8;
                    float baseVal = (stripe ? 0.72f : 0.62f) - grime;
                    tex.SetPixel(x, y, new Color(baseVal, baseVal * 0.97f, baseVal * 0.93f));
                }
            }
        }
        return SaveTexturePng(tex, fileName);
    }

    private static Texture2D CreateStoneTexture(string fileName)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float n1 = Mathf.PerlinNoise(x * 0.06f, y * 0.06f);
                float n2 = Mathf.PerlinNoise(x * 0.18f + 13f, y * 0.18f + 7f);
                float v = 0.55f + n1 * 0.3f + n2 * 0.15f;
                tex.SetPixel(x, y, new Color(v, v, v * 1.02f));
            }
        }
        return SaveTexturePng(tex, fileName);
    }

    private static Texture2D CreateCarpetTexture(string fileName)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool goldBorder = (x >= 14 && x < 24) || (x >= size - 24 && x < size - 14);
                float weave = Mathf.PerlinNoise(x * 0.35f, y * 0.35f) * 0.18f;
                if (goldBorder)
                {
                    tex.SetPixel(x, y, new Color(0.88f - weave, 0.70f - weave, 0.25f));
                }
                else
                {
                    float v = 0.75f + weave;
                    tex.SetPixel(x, y, new Color(v, v * 0.9f, v * 0.9f));
                }
            }
        }
        return SaveTexturePng(tex, fileName);
    }

    private static Texture2D SaveTexturePng(Texture2D tex, string fileName)
    {
        tex.Apply();
        string fullPath = Path.Combine(Application.dataPath, "Level2_Mansion_Materials/Textures", fileName);
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        string assetPath = $"{TexFolder}/{fileName}";
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }
}