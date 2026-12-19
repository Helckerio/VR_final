using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public class BuildLevel3Facility
{
    private const string MatFolder = "Assets/Level3_Facility_Materials";
    private const string TexFolder = "Assets/Level3_Facility_Materials/Textures";

    private const float WallThick = 0.4f;
    private const float DoorH = 3.4f;

    [MenuItem("Tools/一鍵生成第三關 3D 場景 (工業紅牆追逐長廊)")]
    public static void GenerateLevel3()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            EditorUtility.DisplayDialog("找不到 URP Shader", "找不到 Universal Render Pipeline/Lit，請確認目前為 URP 專案。", "確定");
            return;
        }

        EnsureFolders();

        GameObject existing = GameObject.Find("Level3_EscapeFacility");
        if (existing != null)
        {
            if (!EditorUtility.DisplayDialog("重新生成第三關", "場景中已存在 Level3_EscapeFacility，是否刪除舊的並重新生成？", "重新生成", "取消"))
            {
                return;
            }
            Undo.DestroyObjectImmediate(existing);
        }

        // 1. 生成對應影片風格的程序化貼圖與 URP 材質
        Texture2D tileTex = CreateGridTileTexture("L3_FloorTile.png");
        Texture2D concreteTex = CreateConcreteTexture("L3_ConcreteWall.png");
        Texture2D crimsonTex = CreateCrimsonPanelTexture("L3_CrimsonPanel.png");
        AssetDatabase.Refresh();

        Material floorMat = CreateUrpMaterial("M_L3_FloorTile", urpLit, new Color(0.56f, 0.59f, 0.64f), tileTex, new Vector2(1f, 1f), 0.32f, 0.05f);
        Material wallMat = CreateUrpMaterial("M_L3_WallSlate", urpLit, new Color(0.32f, 0.37f, 0.44f), concreteTex, new Vector2(2f, 1f), 0.18f, 0.05f);
        Material ceilingMat = CreateUrpMaterial("M_L3_CeilingDark", urpLit, new Color(0.18f, 0.21f, 0.26f), concreteTex, new Vector2(2f, 2f), 0.12f, 0.10f);
        Material trimMat = CreateUrpMaterial("M_L3_MetalTrim", urpLit, new Color(0.14f, 0.16f, 0.20f), concreteTex, new Vector2(1f, 1f), 0.45f, 0.40f);
        Material crimsonMat = CreateUrpMaterial("M_L3_CrimsonWall", urpLit, new Color(0.52f, 0.14f, 0.14f), crimsonTex, new Vector2(1f, 1f), 0.22f, 0.05f);
        Material lightBlockMat = CreateUrpMaterial("M_L3_LightBlock", urpLit, new Color(0.74f, 0.76f, 0.79f), concreteTex, new Vector2(1f, 1f), 0.20f, 0.05f);
        Material redPlateMat = CreateUrpMaterial("M_L3_RedPlate", urpLit, new Color(0.68f, 0.24f, 0.24f), crimsonTex, new Vector2(1f, 1f), 0.25f, 0.0f);

        Material orangeOrbMat = CreateEmissiveMaterial("M_L3_OrangeOrb", urpLit, new Color(1.0f, 0.48f, 0.14f), 4.2f);
        Material exitBlueMat = CreateEmissiveMaterial("M_L3_ExitBlueGlow", urpLit, new Color(0.28f, 0.68f, 1.0f), 3.6f);

        // 2. 建立根物件與分層資料夾
        GameObject root = new GameObject("Level3_EscapeFacility");
        Undo.RegisterCreatedObjectUndo(root, "Generate Level 3 Escape Facility");

        Transform z1 = CreateGroup("01_Zone1_EntryCorridor", root.transform);
        Transform z2 = CreateGroup("02_Zone2_MonolithChamber", root.transform);
        Transform z3 = CreateGroup("03_Zone3_CrimsonSlalom", root.transform);
        Transform z4 = CreateGroup("04_Zone4_TwinLaneRun", root.transform);
        Transform z5 = CreateGroup("05_Zone5_ExitChamber", root.transform);
        Transform lighting = CreateGroup("06_Lighting", root.transform);
        Transform markers = CreateGroup("07_Reference_Markers", root.transform);

        Color warmOrange = new Color(1.0f, 0.46f, 0.15f);
        Color coolFill = new Color(0.36f, 0.56f, 0.82f);
        Color exitCyan = new Color(0.30f, 0.68f, 1.0f);

        // ============================================================
        // ZONE 1：起點感應長廊 (X: -3.2 ~ +3.2, Z: 0 ~ 30, H: 4.2)
        // ============================================================
        float h1 = 4.2f;
        CreateBox("Z1_Floor", z1, new Vector3(0f, -0.2f, 15f), new Vector3(6.4f, 0.4f, 30f), floorMat, true);
        CreateBox("Z1_Ceiling", z1, new Vector3(0f, h1 + 0.2f, 15f), new Vector3(6.8f, 0.4f, 30f), ceilingMat, true);

        // 起點封牆（若想直接接在舊場景後面，把這個物件刪掉即可）
        CreateBox("Wall_StartCap (若要接在舊場景後面請刪除此牆)", z1, new Vector3(0f, h1 * 0.5f, -0.2f), new Vector3(6.8f, h1, WallThick), wallMat, true);
        CreateBox("Z1_Wall_West", z1, new Vector3(-3.4f, h1 * 0.5f, 14.9f), new Vector3(WallThick, h1, 29.8f), wallMat, true);
        CreateBox("Z1_Wall_East", z1, new Vector3(3.4f, h1 * 0.5f, 14.9f), new Vector3(WallThick, h1, 29.8f), wallMat, true);

        // 踢腳線裝飾（無碰撞）
        CreateBox("Z1_Skirt_W", z1, new Vector3(-3.16f, 0.12f, 14.9f), new Vector3(0.08f, 0.24f, 29.8f), trimMat, false);
        CreateBox("Z1_Skirt_E", z1, new Vector3(3.16f, 0.12f, 14.9f), new Vector3(0.08f, 0.24f, 29.8f), trimMat, false);

        // 結構柱與天花板橫樑（延續影片 00:00~00:03 的深色結構框）
        for (float z = 4f; z <= 28f; z += 6f)
        {
            CreateBox($"Z1_RibL_{z}", z1, new Vector3(-3.12f, h1 * 0.5f, z), new Vector3(0.16f, h1, 0.35f), trimMat, false);
            CreateBox($"Z1_RibR_{z}", z1, new Vector3(3.12f, h1 * 0.5f, z), new Vector3(0.16f, h1, 0.35f), trimMat, false);
            CreateBox($"Z1_Beam_{z}", z1, new Vector3(0f, h1 - 0.18f, z), new Vector3(6.4f, 0.36f, 0.38f), trimMat, false);
        }

        // Zone 1 交錯深紅隔板（保留 2.5m~3.6m 寬通道，絕不卡怪）
        CreateBox("Z1_CrimsonBaffle_1", z1, new Vector3(-1.8f, 1.6f, 13.0f), new Vector3(2.8f, 3.2f, 0.36f), crimsonMat, true);
        CreateBox("Z1_CrimsonBaffle_2", z1, new Vector3(1.8f, 1.6f, 19.5f), new Vector3(2.8f, 3.2f, 0.36f), crimsonMat, true);
        CreateBox("Z1_CrimsonIsland_3", z1, new Vector3(0.0f, 1.6f, 25.5f), new Vector3(1.4f, 3.2f, 0.42f), crimsonMat, true);

        // 地面紅板裝飾（無碰撞）
        CreateBox("Z1_FloorPlate_1", z1, new Vector3(1.4f, 0.015f, 13.0f), new Vector3(1.4f, 0.03f, 1.4f), redPlateMat, false);
        CreateBox("Z1_FloorPlate_2", z1, new Vector3(-1.4f, 0.015f, 19.5f), new Vector3(1.4f, 0.03f, 1.4f), redPlateMat, false);

        // Zone 1 橘色發光壁燈（共 4 盞）
        BuildWallSconce("Sconce_Z1_1", lighting, new Vector3(-3.15f, 2.75f, 5.5f), 1f, true, warmOrange, 20f, 13f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z1_2", lighting, new Vector3(3.15f, 2.75f, 13.5f), -1f, true, warmOrange, 22f, 13f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z1_3", lighting, new Vector3(-3.15f, 2.75f, 21.5f), 1f, true, warmOrange, 22f, 13f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z1_4", lighting, new Vector3(3.15f, 2.75f, 27.8f), -1f, true, warmOrange, 22f, 13f, false, trimMat, orangeOrbMat);

        // ============================================================
        // ZONE 2：巨型方塊機房大廳 (X: -11 ~ +11, Z: 30 ~ 54, H: 5.4)
        // ============================================================
        float h2 = 5.4f;
        CreateBox("Z2_Floor", z2, new Vector3(0f, -0.2f, 42f), new Vector3(22f, 0.4f, 24f), floorMat, true);
        CreateBox("Z2_Ceiling", z2, new Vector3(0f, h2 + 0.2f, 42f), new Vector3(22.4f, 0.4f, 24.4f), ceilingMat, true);

        // Zone 1 → Zone 2 隔牆與 4.4m 寬金屬拱門 (Z = 30.0)
        CreateBox("Z2_SouthWall_L", z2, new Vector3(-6.8f, h2 * 0.5f, 30f), new Vector3(9.2f, h2, WallThick), wallMat, true);
        CreateBox("Z2_SouthWall_R", z2, new Vector3(6.8f, h2 * 0.5f, 30f), new Vector3(9.2f, h2, WallThick), wallMat, true);
        CreateBox("Z2_SouthWall_Lintel", z2, new Vector3(0f, DoorH + (h2 - DoorH) * 0.5f, 30f), new Vector3(4.4f, h2 - DoorH, WallThick), wallMat, true);
        BuildPortalFrame("Portal_Z1_To_Z2", z2, new Vector3(0f, 0f, 30f), false, 4.4f, DoorH, trimMat, redPlateMat);

        // Zone 2 西牆與北牆
        CreateBox("Z2_Wall_West", z2, new Vector3(-11.2f, h2 * 0.5f, 42.2f), new Vector3(WallThick, h2, 24.0f), wallMat, true);
        CreateBox("Z2_Wall_North", z2, new Vector3(0f, h2 * 0.5f, 54.2f), new Vector3(22.8f, h2, WallThick), wallMat, true);

        // Zone 2 → Zone 3 東側隔牆與 4.4m 寬門框 (X = 11.0, 門洞中心 Z = 48.0)
        CreateBox("Z2_EastWall_S", z2, new Vector3(11f, h2 * 0.5f, 38.0f), new Vector3(WallThick, h2, 15.6f), wallMat, true);
        CreateBox("Z2_EastWall_N", z2, new Vector3(11f, h2 * 0.5f, 52.1f), new Vector3(WallThick, h2, 3.8f), wallMat, true);
        CreateBox("Z2_EastWall_Lintel", z2, new Vector3(11f, DoorH + (h2 - DoorH) * 0.5f, 48.0f), new Vector3(WallThick, h2 - DoorH, 4.4f), wallMat, true);
        BuildPortalFrame("Portal_Z2_To_Z3", z2, new Vector3(11f, 0f, 48.0f), true, 4.4f, DoorH, trimMat, redPlateMat);

        // 大廳天花板橫樑
        for (float z = 34f; z <= 50f; z += 8f)
        {
            CreateBox($"Z2_Beam_{z}", z2, new Vector3(0f, h2 - 0.25f, z), new Vector3(22f, 0.5f, 0.45f), trimMat, false);
        }

        // 巨型白灰方塊障礙群（延續影片 00:08~00:16，所有走道 >= 2.3m~5.6m）
        CreateBox("Z2_Monolith_A", z2, new Vector3(-5.2f, 1.7f, 36.5f), new Vector3(4.2f, 3.4f, 4.2f), lightBlockMat, true);
        CreateBox("Z2_Monolith_B", z2, new Vector3(4.8f, 2.0f, 37.5f), new Vector3(4.6f, 4.0f, 3.8f), lightBlockMat, true);
        CreateBox("Z2_Monolith_C", z2, new Vector3(0.0f, 1.5f, 43.0f), new Vector3(3.6f, 3.0f, 3.6f), lightBlockMat, true);
        CreateBox("Z2_Monolith_C_Trim", z2, new Vector3(0.0f, 1.5f, 41.15f), new Vector3(3.2f, 2.6f, 0.12f), crimsonMat, false);
        CreateBox("Z2_Monolith_D", z2, new Vector3(-5.5f, 2.1f, 47.5f), new Vector3(4.4f, 4.2f, 4.4f), lightBlockMat, true);
        CreateBox("Z2_Monolith_E", z2, new Vector3(3.5f, 1.7f, 50.2f), new Vector3(3.4f, 3.4f, 3.0f), lightBlockMat, true);

        // 地面散落紅方板（無碰撞，呼應影片 00:08）
        CreateBox("Z2_RedPlate_1", z2, new Vector3(-0.6f, 0.015f, 34.8f), new Vector3(1.6f, 0.03f, 1.6f), redPlateMat, false);
        CreateBox("Z2_RedPlate_2", z2, new Vector3(6.8f, 0.015f, 44.5f), new Vector3(1.8f, 0.03f, 1.8f), redPlateMat, false);
        CreateBox("Z2_RedPlate_3", z2, new Vector3(-1.2f, 0.015f, 50.0f), new Vector3(1.5f, 0.03f, 1.5f), redPlateMat, false);

        // Zone 2 燈光（4 橘壁燈 + 1 冷藍主燈，避免超過 URP 單物件光源上限）
        BuildWallSconce("Sconce_Z2_W1", lighting, new Vector3(-10.95f, 3.2f, 36.5f), 1f, true, warmOrange, 26f, 16f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z2_W2", lighting, new Vector3(-10.95f, 3.2f, 49.0f), 1f, true, warmOrange, 26f, 16f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z2_N", lighting, new Vector3(0f, 3.2f, 53.95f), -1f, false, warmOrange, 26f, 16f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z2_E", lighting, new Vector3(10.75f, 3.2f, 43.2f), -1f, true, warmOrange, 26f, 16f, false, trimMat, orangeOrbMat);
        CreateFillLight("FillLight_Z2_Blue", lighting, new Vector3(0f, 4.6f, 42f), coolFill, 20f, 22f, true);

        // ============================================================
        // ZONE 3：紅牆交錯衝刺長廊 (X: 11 ~ 50.2, Z: 44.8 ~ 51.2, H: 4.2)
        // ============================================================
        float h3 = 4.2f;
        CreateBox("Z3_Floor", z3, new Vector3(30.6f, -0.2f, 48.0f), new Vector3(39.2f, 0.4f, 6.4f), floorMat, true);
        CreateBox("Z3_Ceiling", z3, new Vector3(30.6f, h3 + 0.2f, 48.0f), new Vector3(39.6f, 0.4f, 6.8f), ceilingMat, true);

        CreateBox("Z3_Wall_North", z3, new Vector3(30.9f, h3 * 0.5f, 51.4f), new Vector3(39.4f, h3, WallThick), wallMat, true);
        CreateBox("Z3_Wall_East", z3, new Vector3(50.4f, h3 * 0.5f, 48.0f), new Vector3(WallThick, h3, 6.4f), wallMat, true);
        // Zone 3 南牆（X = 11.2 ~ 42.0），後續由 Zone 3→4 門牆接手
        CreateBox("Z3_Wall_South", z3, new Vector3(26.6f, h3 * 0.5f, 44.6f), new Vector3(30.8f, h3, WallThick), wallMat, true);

        // 踢腳線與結構框
        CreateBox("Z3_Skirt_N", z3, new Vector3(30.6f, 0.12f, 51.16f), new Vector3(39.2f, 0.24f, 0.08f), trimMat, false);
        CreateBox("Z3_Skirt_S", z3, new Vector3(26.6f, 0.12f, 44.84f), new Vector3(30.8f, 0.24f, 0.08f), trimMat, false);

        for (float x = 14f; x <= 44f; x += 6f)
        {
            CreateBox($"Z3_RibN_{x}", z3, new Vector3(x, h3 * 0.5f, 51.12f), new Vector3(0.35f, h3, 0.16f), trimMat, false);
            if (x <= 41f)
            {
                CreateBox($"Z3_RibS_{x}", z3, new Vector3(x, h3 * 0.5f, 44.88f), new Vector3(0.35f, h3, 0.16f), trimMat, false);
            }
            CreateBox($"Z3_Beam_{x}", z3, new Vector3(x, h3 - 0.18f, 48.0f), new Vector3(0.38f, 0.36f, 6.4f), trimMat, false);
        }

        // 影片 00:20~00:25 招牌左右交錯深紅隔板（每道皆留 3.6m 寬縫隙）
        CreateBox("Z3_CrimsonBaffle_1", z3, new Vector3(17.5f, 1.65f, 49.8f), new Vector3(0.36f, 3.3f, 2.8f), crimsonMat, true);
        CreateBox("Z3_CrimsonBaffle_2", z3, new Vector3(24.0f, 1.65f, 46.2f), new Vector3(0.36f, 3.3f, 2.8f), crimsonMat, true);
        CreateBox("Z3_CrimsonBaffle_3", z3, new Vector3(30.5f, 1.65f, 49.8f), new Vector3(0.36f, 3.3f, 2.8f), crimsonMat, true);
        CreateBox("Z3_CrimsonBaffle_4", z3, new Vector3(37.0f, 1.65f, 46.2f), new Vector3(0.36f, 3.3f, 2.8f), crimsonMat, true);

        // 轉角東牆深紅指引板
        CreateBox("Z3_CornerMarkerPanel", z3, new Vector3(50.14f, 1.9f, 48.0f), new Vector3(0.12f, 2.6f, 3.0f), crimsonMat, false);

        // Zone 3 橘色壁燈（共 5 盞）
        BuildWallSconce("Sconce_Z3_1", lighting, new Vector3(15.5f, 2.75f, 45.05f), 1f, false, warmOrange, 22f, 13f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z3_2", lighting, new Vector3(22.0f, 2.75f, 50.95f), -1f, false, warmOrange, 22f, 13f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z3_3", lighting, new Vector3(28.5f, 2.75f, 45.05f), 1f, false, warmOrange, 22f, 13f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z3_4", lighting, new Vector3(35.0f, 2.75f, 50.95f), -1f, false, warmOrange, 22f, 13f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z3_5", lighting, new Vector3(46.2f, 2.75f, 50.95f), -1f, false, warmOrange, 24f, 14f, false, trimMat, orangeOrbMat);

        // ============================================================
        // ZONE 4：雙線立柱長廊 (X: 42.2 ~ 50.2, Z: 14.8 ~ 44.8, H: 4.6)
        // ============================================================
        float h4 = 4.6f;
        CreateBox("Z4_Floor", z4, new Vector3(46.2f, -0.2f, 29.8f), new Vector3(8.0f, 0.4f, 30.0f), floorMat, true);
        CreateBox("Z4_Ceiling", z4, new Vector3(46.2f, h4 + 0.2f, 29.6f), new Vector3(8.4f, 0.4f, 30.0f), ceilingMat, true);

        // Zone 3 → Zone 4 轉角門牆 (Z = 44.6, 同時密閉 0.4m 天花板高度差)
        CreateBox("Z4_NorthWall_L", z4, new Vector3(43.0f, h4 * 0.5f, 44.6f), new Vector3(2.0f, h4, WallThick), wallMat, true);
        CreateBox("Z4_NorthWall_R", z4, new Vector3(49.5f, h4 * 0.5f, 44.6f), new Vector3(2.2f, h4, WallThick), wallMat, true);
        CreateBox("Z4_NorthWall_Lintel", z4, new Vector3(46.2f, DoorH + (h4 - DoorH) * 0.5f, 44.6f), new Vector3(4.4f, h4 - DoorH, WallThick), wallMat, true);
        BuildPortalFrame("Portal_Z3_To_Z4", z4, new Vector3(46.2f, 0f, 44.6f), false, 4.4f, DoorH, trimMat, redPlateMat);

        // Zone 4 與 Zone 5 連續西牆與東牆 (Z = 2.6 ~ 44.4)
        CreateBox("Z45_Wall_West", z4, new Vector3(42.0f, h4 * 0.5f, 23.5f), new Vector3(WallThick, h4, 41.8f), wallMat, true);
        CreateBox("Z45_Wall_East", z4, new Vector3(50.4f, h4 * 0.5f, 23.5f), new Vector3(WallThick, h4, 41.8f), wallMat, true);

        for (float z = 40f; z >= 18f; z -= 6f)
        {
            CreateBox($"Z4_RibW_{z}", z4, new Vector3(42.28f, h4 * 0.5f, z), new Vector3(0.16f, h4, 0.35f), trimMat, false);
            CreateBox($"Z4_RibE_{z}", z4, new Vector3(50.12f, h4 * 0.5f, z), new Vector3(0.16f, h4, 0.35f), trimMat, false);
            CreateBox($"Z4_Beam_{z}", z4, new Vector3(46.2f, h4 - 0.2f, z), new Vector3(8.0f, 0.4f, 0.4f), trimMat, false);
        }

        // 中央分流障礙列（左右各保留 3.2m 寬雙線奔跑道）
        CreateBox("Z4_CenterBlock_1", z4, new Vector3(46.2f, 1.6f, 38.0f), new Vector3(1.6f, 3.2f, 3.2f), lightBlockMat, true);
        CreateBox("Z4_CenterCrimson_2", z4, new Vector3(46.2f, 1.7f, 30.0f), new Vector3(1.6f, 3.4f, 4.2f), crimsonMat, true);
        CreateBox("Z4_CenterBlock_3", z4, new Vector3(46.2f, 1.6f, 22.0f), new Vector3(1.6f, 3.2f, 3.2f), lightBlockMat, true);
        CreateBox("Z4_RedPlate_1", z4, new Vector3(43.8f, 0.015f, 34.0f), new Vector3(1.4f, 0.03f, 1.4f), redPlateMat, false);
        CreateBox("Z4_RedPlate_2", z4, new Vector3(48.6f, 0.015f, 26.0f), new Vector3(1.4f, 0.03f, 1.4f), redPlateMat, false);

        // Zone 4 橘色壁燈（共 4 盞）
        BuildWallSconce("Sconce_Z4_1", lighting, new Vector3(42.45f, 2.9f, 39.5f), 1f, true, warmOrange, 22f, 14f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z4_2", lighting, new Vector3(49.95f, 2.9f, 32.5f), -1f, true, warmOrange, 22f, 14f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z4_3", lighting, new Vector3(42.45f, 2.9f, 25.5f), 1f, true, warmOrange, 22f, 14f, false, trimMat, orangeOrbMat);
        BuildWallSconce("Sconce_Z4_4", lighting, new Vector3(49.95f, 2.9f, 18.5f), -1f, true, warmOrange, 22f, 14f, false, trimMat, orangeOrbMat);

        // ============================================================
        // ZONE 5：冷藍終點閘門廳 (X: 42.2 ~ 50.2, Z: 2.8 ~ 14.8, H: 4.6)
        // ============================================================
        CreateBox("Z5_Floor", z5, new Vector3(46.2f, -0.2f, 8.8f), new Vector3(8.0f, 0.4f, 12.0f), floorMat, true);
        CreateBox("Z5_Ceiling", z5, new Vector3(46.2f, h4 + 0.2f, 8.8f), new Vector3(8.4f, 0.4f, 12.4f), ceilingMat, true);

        // Zone 4 → Zone 5 終點大門隔牆 (Z = 14.8)
        CreateBox("Z5_NorthWall_L", z5, new Vector3(43.1f, h4 * 0.5f, 14.8f), new Vector3(1.8f, h4, WallThick), wallMat, true);
        CreateBox("Z5_NorthWall_R", z5, new Vector3(49.3f, h4 * 0.5f, 14.8f), new Vector3(1.8f, h4, WallThick), wallMat, true);
        CreateBox("Z5_NorthWall_Lintel", z5, new Vector3(46.2f, DoorH + (h4 - DoorH) * 0.5f, 14.8f), new Vector3(4.4f, h4 - DoorH, WallThick), wallMat, true);
        BuildPortalFrame("Portal_Z4_To_Z5", z5, new Vector3(46.2f, 0f, 14.8f), false, 4.4f, DoorH, trimMat, redPlateMat);

        // 終點底牆與冷藍發光逃生門（延續影片 00:26~00:28 藍色終點氛圍）
        CreateBox("Z5_Wall_SouthEnd", z5, new Vector3(46.2f, h4 * 0.5f, 2.6f), new Vector3(8.8f, h4, WallThick), wallMat, true);
        CreateBox("Z5_ExitPortal_FrameL", z5, new Vector3(43.8f, 1.85f, 2.95f), new Vector3(0.35f, 3.7f, 0.35f), trimMat, false);
        CreateBox("Z5_ExitPortal_FrameR", z5, new Vector3(48.6f, 1.85f, 2.95f), new Vector3(0.35f, 3.7f, 0.35f), trimMat, false);
        CreateBox("Z5_ExitPortal_Top", z5, new Vector3(46.2f, 3.75f, 2.95f), new Vector3(5.15f, 0.35f, 0.35f), trimMat, false);
        CreateBox("Z5_ExitPortal_GlowScreen", z5, new Vector3(46.2f, 1.8f, 2.88f), new Vector3(4.45f, 3.55f, 0.12f), exitBlueMat, false);

        CreateFillLight("ExitLight_Cyan_1", lighting, new Vector3(46.2f, 3.2f, 10.5f), exitCyan, 24f, 15f, false);
        CreateFillLight("ExitLight_Cyan_2", lighting, new Vector3(46.2f, 2.5f, 4.5f), exitCyan, 36f, 16f, true);

        // ============================================================
        // 參考座標點（方便你直接把 Player、鬼怪與 ExitTrigger 拖過去對齊）
        // ============================================================
        CreateMarker("Ref_GhostStart (鬼怪起跑點)", markers, new Vector3(0f, 0f, 2.0f));
        CreateMarker("Ref_PlayerStart (主角起點，面向 +Z)", markers, new Vector3(0f, 0f, 7.5f));
        CreateMarker("Ref_ExitTriggerSpot (把 ExitTrigger 放這裡)", markers, new Vector3(46.2f, 1.5f, 4.8f));

        // 調整為影片同款冷藍陰暗氛圍與霧氣，並暫關預設太陽光
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.08f, 0.11f, 0.16f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(0.05f, 0.07f, 0.11f);
        RenderSettings.fogDensity = 0.022f;

        Light[] sceneLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
        foreach (Light l in sceneLights)
        {
            if (l.type == LightType.Directional && l.gameObject.activeInHierarchy)
            {
                Undo.RecordObject(l.gameObject, "Disable Directional Light for Level 3");
                l.gameObject.SetActive(false);
            }
        }

        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = root;

        EditorUtility.DisplayDialog(
            "第三關《工業紅牆追逐長廊》生成完成！",
            "已延續影片風格建立約 135m 的 5 區追逐場景與原生 URP 材質。\n\n" +
            "接下來只要：\n" +
            "1. 選取 Level3_EscapeFacility 加上 NavMesh Surface 並按 Bake。\n" +
            "2. 照 07_Reference_Markers 的位置擺放 Player、Cyber_Monsters_2 與 ExitTrigger。\n" +
            "3. 按 Ctrl + S 儲存場景！\n\n" +
            "(小提示：如果想直接接在舊場景後面變成雙倍大，把 01_Zone1 裡的 Wall_StartCap 刪掉對齊即可)",
            "收到！"
        );
    }

    private static void BuildPortalFrame(string name, Transform parent, Vector3 basePos, bool alongXAxis, float openWidth, float openHeight, Material frameMat, Material trimFloorMat)
    {
        Transform g = CreateGroup(name, parent);
        g.position = basePos;

        float halfW = openWidth * 0.5f;
        float depth = WallThick + 0.18f;

        if (!alongXAxis)
        {
            CreateBox("Post_L", g, new Vector3(-halfW + 0.1f, openHeight * 0.5f, 0f), new Vector3(0.22f, openHeight, depth), frameMat, false);
            CreateBox("Post_R", g, new Vector3(halfW - 0.1f, openHeight * 0.5f, 0f), new Vector3(0.22f, openHeight, depth), frameMat, false);
            CreateBox("Header", g, new Vector3(0f, openHeight - 0.11f, 0f), new Vector3(openWidth + 0.2f, 0.24f, depth), frameMat, false);
            CreateBox("ThresholdStrip", g, new Vector3(0f, 0.012f, 0f), new Vector3(openWidth - 0.3f, 0.024f, 0.55f), trimFloorMat, false);
        }
        else
        {
            CreateBox("Post_L", g, new Vector3(0f, openHeight * 0.5f, -halfW + 0.1f), new Vector3(depth, openHeight, 0.22f), frameMat, false);
            CreateBox("Post_R", g, new Vector3(0f, openHeight * 0.5f, halfW - 0.1f), new Vector3(depth, openHeight, 0.22f), frameMat, false);
            CreateBox("Header", g, new Vector3(0f, openHeight - 0.11f, 0f), new Vector3(depth, 0.24f, openWidth + 0.2f), frameMat, false);
            CreateBox("ThresholdStrip", g, new Vector3(0f, 0.012f, 0f), new Vector3(0.55f, 0.024f, openWidth - 0.3f), trimFloorMat, false);
        }
    }

    private static void BuildWallSconce(
        string name,
        Transform parent,
        Vector3 wallPos,
        float normalDir,
        bool mountedOnXWall,
        Color lightColor,
        float intensity,
        float range,
        bool castShadows,
        Material mountMat,
        Material orbMat)
    {
        Transform g = CreateGroup(name, parent);
        g.position = wallPos;

        Vector3 offsetDir = mountedOnXWall ? new Vector3(normalDir, 0f, 0f) : new Vector3(0f, 0f, normalDir);
        Vector3 plateScale = mountedOnXWall ? new Vector3(0.08f, 0.36f, 0.36f) : new Vector3(0.36f, 0.36f, 0.08f);

        CreateBox("MountPlate", g, Vector3.zero, plateScale, mountMat, false);

        GameObject orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        orb.name = "GlowOrb";
        orb.transform.SetParent(g, false);
        orb.transform.localPosition = offsetDir * 0.14f;
        orb.transform.localScale = new Vector3(0.28f, 0.28f, 0.28f);
        Object.DestroyImmediate(orb.GetComponent<Collider>());
        orb.GetComponent<MeshRenderer>().sharedMaterial = orbMat;

        GameObject lightObj = new GameObject("PointLight");
        lightObj.transform.SetParent(g, false);
        lightObj.transform.localPosition = offsetDir * 0.55f;
        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = lightColor;
        l.intensity = intensity;
        l.range = range;
        l.shadows = castShadows ? LightShadows.Soft : LightShadows.None;
    }

    private static void CreateFillLight(string name, Transform parent, Vector3 pos, Color color, float intensity, float range, bool castShadows)
    {
        GameObject lightObj = new GameObject(name);
        lightObj.transform.SetParent(parent, false);
        lightObj.transform.position = pos;
        Light l = lightObj.AddComponent<Light>();
        l.type = LightType.Point;
        l.color = color;
        l.intensity = intensity;
        l.range = range;
        l.shadows = castShadows ? LightShadows.Soft : LightShadows.None;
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
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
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
            AssetDatabase.CreateFolder("Assets", "Level3_Facility_Materials");
        }
        if (!AssetDatabase.IsValidFolder(TexFolder))
        {
            AssetDatabase.CreateFolder(MatFolder, "Textures");
        }
    }

    private static Material CreateUrpMaterial(string matName, Shader shader, Color baseColor, Texture2D tex, Vector2 tiling, float smoothness, float metallic)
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
        mat.SetFloat("_Metallic", metallic);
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
        Material mat = CreateUrpMaterial(matName, shader, color, null, Vector2.one, 0.3f, 0f);
        mat.SetColor("_EmissionColor", color * emissionMult);
        mat.EnableKeyword("_EMISSION");
        EditorUtility.SetDirty(mat);
        return mat;
    }

    private static Texture2D CreateGridTileTexture(string fileName)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        for (int y = 0; y < size; y++)
        {
            bool seamY = (y % 64) < 3;
            for (int x = 0; x < size; x++)
            {
                bool seamX = (x % 64) < 3;
                float n = Mathf.PerlinNoise(x * 0.08f, y * 0.08f) * 0.12f;
                float v = (seamX || seamY) ? 0.42f : (0.78f + n);
                tex.SetPixel(x, y, new Color(v * 0.96f, v * 0.98f, v));
            }
        }
        return SaveTexturePng(tex, fileName);
    }

    private static Texture2D CreateConcreteTexture(string fileName)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        for (int y = 0; y < size; y++)
        {
            bool seamH = (y % 128) < 2;
            for (int x = 0; x < size; x++)
            {
                bool seamV = (x % 128) < 2;
                float n1 = Mathf.PerlinNoise(x * 0.05f, y * 0.05f) * 0.14f;
                float n2 = Mathf.PerlinNoise(x * 0.2f + 11f, y * 0.2f + 5f) * 0.06f;
                float v = (seamH || seamV) ? 0.56f : (0.76f + n1 + n2);
                tex.SetPixel(x, y, new Color(v * 0.96f, v * 0.98f, v));
            }
        }
        return SaveTexturePng(tex, fileName);
    }

    private static Texture2D CreateCrimsonPanelTexture(string fileName)
    {
        int size = 256;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGB24, false);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool seam = (x % 64) < 2;
                float grain = Mathf.PerlinNoise(x * 0.09f, y * 0.04f) * 0.14f;
                float v = seam ? 0.55f : (0.82f + grain);
                tex.SetPixel(x, y, new Color(v, v * 0.92f, v * 0.92f));
            }
        }
        return SaveTexturePng(tex, fileName);
    }

    private static Texture2D SaveTexturePng(Texture2D tex, string fileName)
    {
        tex.Apply();
        string fullPath = Path.Combine(Application.dataPath, "Level3_Facility_Materials/Textures", fileName);
        File.WriteAllBytes(fullPath, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        string assetPath = $"{TexFolder}/{fileName}";
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }
}