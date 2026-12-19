using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

public class BulkConvertToURP
{
    [MenuItem("Tools/批次修復選取資料夾的粉紅材質 (轉 URP)")]
    public static void ConvertSelectedToURP()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            EditorUtility.DisplayDialog("找不到 URP Shader", "專案中找不到 Universal Render Pipeline/Lit，請確認目前為 URP 專案。", "確定");
            return;
        }

        if (Selection.objects == null || Selection.objects.Length == 0)
        {
            EditorUtility.DisplayDialog("尚未選取目標", "請先在 Project 視窗點選第三關的素材資料夾（或材質球），再執行一次。", "確定");
            return;
        }

        HashSet<Material> targetMaterials = new HashSet<Material>();

        foreach (Object obj in Selection.objects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            if (AssetDatabase.IsValidFolder(path))
            {
                string[] guids = AssetDatabase.FindAssets("t:Material", new[] { path });
                foreach (string guid in guids)
                {
                    Material mat = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    if (mat != null) targetMaterials.Add(mat);
                }
            }
            else if (obj is Material mat)
            {
                targetMaterials.Add(mat);
            }
        }

        int convertedCount = 0;
        int lockedInModelCount = 0;
        int alreadyUrpCount = 0;

        foreach (Material mat in targetMaterials)
        {
            if (AssetDatabase.IsSubAsset(mat))
            {
                lockedInModelCount++;
                continue;
            }

            if (mat.shader != null && mat.shader.name.StartsWith("Universal Render Pipeline/"))
            {
                alreadyUrpCount++;
                continue;
            }

            // 直接從材質檔序列化資料讀取貼圖與顏色，即使原本 Shader 已損壞變成粉紅也能救回
            SerializedObject so = new SerializedObject(mat);
            Texture mainTex = null;
            Vector2 mainScale = Vector2.one;
            Vector2 mainOffset = Vector2.zero;
            Texture bumpMap = null;
            Texture emissionMap = null;

            SerializedProperty texEnvs = so.FindProperty("m_SavedProperties.m_TexEnvs");
            if (texEnvs != null && texEnvs.isArray)
            {
                for (int i = 0; i < texEnvs.arraySize; i++)
                {
                    SerializedProperty elem = texEnvs.GetArrayElementAtIndex(i);
                    string propName = elem.FindPropertyRelative("first").stringValue;
                    SerializedProperty second = elem.FindPropertyRelative("second");
                    Texture tex = second.FindPropertyRelative("m_Texture").objectReferenceValue as Texture;
                    if (tex == null) continue;

                    if (mainTex == null && (propName == "_MainTex" || propName == "_BaseMap" || propName == "_BaseColorMap" || propName == "_Albedo" || propName == "_Diffuse"))
                    {
                        mainTex = tex;
                        mainScale = second.FindPropertyRelative("m_Scale").vector2Value;
                        mainOffset = second.FindPropertyRelative("m_Offset").vector2Value;
                    }
                    else if (bumpMap == null && (propName == "_BumpMap" || propName == "_NormalMap" || propName == "_Normal"))
                    {
                        bumpMap = tex;
                    }
                    else if (emissionMap == null && (propName == "_EmissionMap" || propName == "_EmissiveColorMap"))
                    {
                        emissionMap = tex;
                    }
                }
            }

            Color baseColor = Color.white;
            SerializedProperty colors = so.FindProperty("m_SavedProperties.m_Colors");
            if (colors != null && colors.isArray)
            {
                for (int i = 0; i < colors.arraySize; i++)
                {
                    SerializedProperty elem = colors.GetArrayElementAtIndex(i);
                    string propName = elem.FindPropertyRelative("first").stringValue;
                    if (propName == "_Color" || propName == "_BaseColor")
                    {
                        baseColor = elem.FindPropertyRelative("second").colorValue;
                        break;
                    }
                }
            }

            // 防止舊自訂 Shader 預設黑色把有貼圖的材質蓋黑
            if (mainTex != null && (baseColor.r + baseColor.g + baseColor.b) < 0.05f)
            {
                baseColor = Color.white;
            }

            mat.shader = urpLit;

            if (mainTex != null)
            {
                mat.SetTexture("_BaseMap", mainTex);
                mat.SetTextureScale("_BaseMap", mainScale);
                mat.SetTextureOffset("_BaseMap", mainOffset);
            }
            mat.SetColor("_BaseColor", baseColor);

            if (bumpMap != null)
            {
                mat.SetTexture("_BumpMap", bumpMap);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (emissionMap != null)
            {
                mat.SetTexture("_EmissionMap", emissionMap);
                mat.EnableKeyword("_EMISSION");
            }

            EditorUtility.SetDirty(mat);
            convertedCount++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        EditorUtility.DisplayDialog(
            "批次轉換完成",
            $"成功轉換為 URP：{convertedCount} 個\n原本已是 URP 略過：{alreadyUrpCount} 個\n鎖定在 FBX 模型內無法修改：{lockedInModelCount} 個",
            "確定"
        );
    }
}