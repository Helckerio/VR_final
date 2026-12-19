using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

public class FixScenePinkMaterials
{
    [MenuItem("Tools/一鍵修復目前場景的所有粉紅物件 (轉 URP)")]
    public static void FixCurrentScene()
    {
        Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
        if (urpLit == null)
        {
            EditorUtility.DisplayDialog("找不到 URP Shader", "找不到 Universal Render Pipeline/Lit，請確認目前為 URP 專案。", "確定");
            return;
        }

        const string outputFolder = "Assets/Level3_URP_Materials";
        Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        Dictionary<Material, Material> lockedReplacements = new Dictionary<Material, Material>();
        HashSet<Material> convertedInPlace = new HashSet<Material>();
        int modifiedRenderers = 0;

        foreach (Renderer r in renderers)
        {
            if (!(r is MeshRenderer) && !(r is SkinnedMeshRenderer))
            {
                continue;
            }

            Material[] mats = r.sharedMaterials;
            bool rendererChanged = false;

            for (int i = 0; i < mats.Length; i++)
            {
                Material mat = mats[i];
                if (mat == null) continue;

                string shaderName = mat.shader != null ? mat.shader.name : "";
                if (shaderName.StartsWith("Universal Render Pipeline/") ||
                    shaderName.StartsWith("TextMeshPro/") ||
                    shaderName.StartsWith("UI/") ||
                    shaderName.StartsWith("Sprites/"))
                {
                    continue;
                }

                string path = AssetDatabase.GetAssetPath(mat);
                bool isEditableAsset = !string.IsNullOrEmpty(path) &&
                                       path.StartsWith("Assets/") &&
                                       path.EndsWith(".mat", System.StringComparison.OrdinalIgnoreCase) &&
                                       !AssetDatabase.IsSubAsset(mat);

                if (isEditableAsset)
                {
                    if (!convertedInPlace.Contains(mat))
                    {
                        ApplyUrpProperties(mat, mat, urpLit);
                        EditorUtility.SetDirty(mat);
                        convertedInPlace.Add(mat);
                    }
                }
                else
                {
                    if (!lockedReplacements.TryGetValue(mat, out Material newMat))
                    {
                        if (!AssetDatabase.IsValidFolder(outputFolder))
                        {
                            AssetDatabase.CreateFolder("Assets", "Level3_URP_Materials");
                        }

                        string safeName = SanitizeFileName(string.IsNullOrEmpty(mat.name) ? "FixedMat" : mat.name);
                        string newPath = AssetDatabase.GenerateUniqueAssetPath($"{outputFolder}/{safeName}_URP.mat");

                        newMat = new Material(urpLit);
                        ApplyUrpProperties(mat, newMat, urpLit);
                        AssetDatabase.CreateAsset(newMat, newPath);
                        lockedReplacements[mat] = newMat;
                    }

                    mats[i] = newMat;
                    rendererChanged = true;
                }
            }

            if (rendererChanged)
            {
                Undo.RecordObject(r, "Fix Pink Materials");
                r.sharedMaterials = mats;
                PrefabUtility.RecordPrefabInstancePropertyModifications(r);
                modifiedRenderers++;
            }
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        EditorUtility.DisplayDialog(
            "場景粉紅材質修復完成",
            $"原地轉成 URP 的材質：{convertedInPlace.Count} 個\n" +
            $"為鎖定/內嵌材質新建的 URP 替代檔：{lockedReplacements.Count} 個\n" +
            $"已自動替換材質的場景物件：{modifiedRenderers} 個\n\n" +
            $"完成後請記得按 Ctrl + S 儲存場景！",
            "確定"
        );
    }

    private static void ApplyUrpProperties(Material sourceMat, Material targetMat, Shader urpLit)
    {
        SerializedObject so = new SerializedObject(sourceMat);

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
        Color emissionColor = Color.black;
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
                }
                else if (propName == "_EmissionColor")
                {
                    emissionColor = elem.FindPropertyRelative("second").colorValue;
                }
            }
        }

        float mode = 0f;
        float metallic = 0f;
        float smoothness = 0.5f;
        SerializedProperty floats = so.FindProperty("m_SavedProperties.m_Floats");
        if (floats != null && floats.isArray)
        {
            for (int i = 0; i < floats.arraySize; i++)
            {
                SerializedProperty elem = floats.GetArrayElementAtIndex(i);
                string propName = elem.FindPropertyRelative("first").stringValue;
                float val = elem.FindPropertyRelative("second").floatValue;
                if (propName == "_Mode") mode = val;
                else if (propName == "_Metallic") metallic = val;
                else if (propName == "_Glossiness" || propName == "_Smoothness") smoothness = val;
            }
        }

        if (mainTex != null && (baseColor.r + baseColor.g + baseColor.b) < 0.05f)
        {
            baseColor = Color.white;
        }

        targetMat.shader = urpLit;

        if (mainTex != null)
        {
            targetMat.SetTexture("_BaseMap", mainTex);
            targetMat.SetTextureScale("_BaseMap", mainScale);
            targetMat.SetTextureOffset("_BaseMap", mainOffset);
        }
        targetMat.SetColor("_BaseColor", baseColor);
        targetMat.SetFloat("_Metallic", metallic);
        targetMat.SetFloat("_Smoothness", smoothness);

        if (bumpMap != null)
        {
            targetMat.SetTexture("_BumpMap", bumpMap);
            targetMat.EnableKeyword("_NORMALMAP");
        }

        if (emissionMap != null || (emissionColor.r + emissionColor.g + emissionColor.b) > 0.01f)
        {
            if (emissionMap != null) targetMat.SetTexture("_EmissionMap", emissionMap);
            targetMat.SetColor("_EmissionColor", emissionColor);
            targetMat.EnableKeyword("_EMISSION");
        }

        if (Mathf.Approximately(mode, 1f))
        {
            targetMat.SetFloat("_AlphaClip", 1f);
            targetMat.EnableKeyword("_ALPHATEST_ON");
        }
        else if (mode >= 2f)
        {
            targetMat.SetFloat("_Surface", 1f);
            targetMat.SetFloat("_Blend", 0f);
            targetMat.SetOverrideTag("RenderType", "Transparent");
            targetMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            targetMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            targetMat.SetInt("_ZWrite", 0);
            targetMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            targetMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
    }

    private static string SanitizeFileName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
        {
            name = name.Replace(c, '_');
        }
        return name;
    }
}