// 입체 무대가 쓰는 자산을 만든다 — 재질 여섯 · 이펙트 묶음 · 3D 렌더러 설정.
//
// 실행:  unity command script run --file AgentScripts/dots/PrepareStage.cs --entry PrepareStage.Run
// 결과:  Assets/Resources/Stage/{Dot,DotClear,Ground,WetFloor,Mote,Spell}.mat
//        Assets/Settings/Renderer3D.asset (예전 __Tmp3D 에서 옮긴다. GUID 는 그대로다)
//
// 다시 돌려도 결과가 같다.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Jianghu.Unity.Stage;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class PrepareStage
{
    public static string Run()
    {
        var log = new StringBuilder();
        Directory.CreateDirectory("Assets/Resources/Stage");
        AssetDatabase.Refresh();

        if (AssetDatabase.LoadMainAssetAtPath("Assets/__Tmp3D/Renderer3D.asset") != null)
        {
            string error = AssetDatabase.MoveAsset("Assets/__Tmp3D/Renderer3D.asset", "Assets/Settings/Renderer3D.asset");
            if (error.Length > 0) throw new Exception(error);
            if (Directory.GetFiles("Assets/__Tmp3D").Length == 0) AssetDatabase.DeleteAsset("Assets/__Tmp3D");
        }
        Set("Assets/Settings/Renderer3D.asset", "m_RenderingMode", 2);          // Forward+ — 큰 메시 하나가 등불을 넷 넘게 받는다
        Set("Assets/Settings/Renderer3D.asset", "m_CopyDepthMode", 0);          // 불투명까지만 — 비치는 문과 지붕의 깊이가 끼면 초점 흐림이 그 너머 사람까지 뭉갠다
        Set("Assets/Settings/UniversalRP.asset", "m_SoftShadowsSupported", 1);

        Material dot = Mat("Dot", "Jianghu/Dot");
        dot.SetFloat("_AlphaClip", 1f); dot.SetFloat("_Cutoff", 0.5f); dot.EnableKeyword("_ALPHATEST_ON"); dot.SetOverrideTag("RenderType", "TransparentCutout");
        dot.renderQueue = (int)RenderQueue.AlphaTest;
        dot.SetFloat("_Cull", 0f); dot.SetFloat("_Smoothness", 0f); dot.SetFloat("_SpecularHighlights", 0f); dot.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        dot.SetFloat("_EnvironmentReflections", 0f); dot.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        dot.EnableKeyword("_EMISSION"); dot.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; dot.SetColor("_EmissionColor", Color.white * 0.4f);
        dot.SetTexture("_EmissionMap", Texture2D.whiteTexture);
        dot.SetFloat("_Snap", 1f); dot.EnableKeyword("_SNAP_ON");          // 선 것은 화면 칸에 맞춘다(JianghuDot.shader)

        // 인물 — 같은 도트에 굴곡을 얹는다. 굴곡을 쓰는 셰이더가 빌드에서 빠지지 않게 재질로 남겨 둔다.
        Material body = Mat("DotBody", "Jianghu/Dot");
        body.CopyPropertiesFromMaterial(dot);
        body.EnableKeyword("_NORMALMAP"); body.SetFloat("_BumpScale", 1f); body.SetTexture("_BumpMap", Texture2D.normalTexture);

        // 주인공을 가린 지붕과 나무가 비칠 때만 갈아 끼우는 투명한 도트. 자르는 문턱을 낮춰 _BaseColor.a 를 낮춰도 사라지지 않게 한다.
        Material clear = Mat("DotClear", "Jianghu/Dot");
        clear.CopyPropertiesFromMaterial(dot);
        clear.DisableKeyword("_ALPHATEST_ON"); clear.SetFloat("_AlphaClip", 0f);
        clear.SetFloat("_Surface", 1f); clear.SetFloat("_Blend", 0f); clear.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        clear.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); clear.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); clear.SetFloat("_ZWrite", 1f);      // 입체라 앞면이 옆면과 뒷장을 가려야 한 겹으로 비친다
       
        clear.SetOverrideTag("RenderType", "Transparent"); clear.renderQueue = (int)RenderQueue.Transparent;

        Material voxel = Mat("Ground", "Jianghu/Dot");
        voxel.SetFloat("_Smoothness", 0.04f); voxel.SetFloat("_Metallic", 0f);
        voxel.SetFloat("_EnvironmentReflections", 0f); voxel.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");

        // 젖은 바닥 — 비치지만 깊이는 남긴다. 투명 차례(3000)에 그리면 깊이가 없어 초점 흐림이 바닥을 통째로 뭉갠다.
        Material wet = Mat("WetFloor", "Universal Render Pipeline/Lit");
        wet.SetFloat("_Surface", 1f); wet.SetFloat("_Blend", 0f); wet.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        wet.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); wet.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        wet.SetFloat("_ZWrite", 1f); wet.SetOverrideTag("RenderType", "TransparentCutout"); wet.renderQueue = 2460;
        wet.SetFloat("_Smoothness", 0.55f); wet.SetFloat("_Metallic", 0f);
        wet.SetFloat("_EnvironmentReflections", 0f); wet.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");


        Material mote = Mat("Mote", "Universal Render Pipeline/Particles/Unlit");
        mote.SetFloat("_Surface", 1f); mote.SetFloat("_Blend", 0f); mote.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); mote.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mote.SetFloat("_ZWrite", 0f); mote.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mote.SetOverrideTag("RenderType", "Transparent"); mote.renderQueue = (int)RenderQueue.Transparent;

        // 도트 이펙트 — 스스로 빛나고, 도트 테두리를 또렷이 남기려고 알파를 자른다. 앞뒤는 깊이로 가린다.
        Material spell = Mat("Spell", "Universal Render Pipeline/Unlit");
        spell.SetFloat("_AlphaClip", 1f); spell.SetFloat("_Cutoff", 0.35f); spell.EnableKeyword("_ALPHATEST_ON"); spell.SetOverrideTag("RenderType", "TransparentCutout");
        spell.SetFloat("_Cull", 0f); spell.renderQueue = (int)RenderQueue.AlphaTest + 20;

        // 기운의 구름과 화면 갈라짐. 재질로 남겨야 셰이더가 빌드에서 빠지지 않는다.
        Mat("Energy", "Jianghu/Energy").renderQueue = (int)RenderQueue.Transparent + 10;
        Feature("Assets/Settings/Renderer3D.asset", "Split", Mat("Split", "Jianghu/Split"));

        AssetDatabase.SaveAssets();
        return log.ToString();
    }

    /// <summary>렌더러에 화면 전체를 한 번 거치는 단계를 단다. 이미 있으면 재질만 맞춘다.</summary>
    static void Feature(string path, string name, Material material)
    {
        var data = AssetDatabase.LoadMainAssetAtPath(path);
        var pass = AssetDatabase.LoadAllAssetsAtPath(path).OfType<FullScreenPassRendererFeature>().FirstOrDefault(f => f.name == name);
        bool fresh = pass == null;
        if (fresh)
        {
            pass = ScriptableObject.CreateInstance<FullScreenPassRendererFeature>();
            pass.name = name;
            AssetDatabase.AddObjectToAsset(pass, data);
        }
        pass.passMaterial = material;
        pass.passIndex = 0;
        pass.fetchColorBuffer = true;
        pass.requirements = ScriptableRenderPassInput.None;
        pass.injectionPoint = FullScreenPassRendererFeature.InjectionPoint.BeforeRenderingPostProcessing;       // 갈라진 빛깔도 함께 번진다
        EditorUtility.SetDirty(pass);
        if (!fresh) return;
        AssetDatabase.SaveAssets();
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(pass, out string _, out long id);
        var so = new SerializedObject(data);
        SerializedProperty list = so.FindProperty("m_RendererFeatures"), map = so.FindProperty("m_RendererFeatureMap");
        list.arraySize++;
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = pass;
        map.arraySize = list.arraySize;
        map.GetArrayElementAtIndex(list.arraySize - 1).longValue = id;
        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(data);
    }

    static void Set(string path, string property, int value)
    {
        var so = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(path));
        SerializedProperty p = so.FindProperty(property) ?? throw new Exception(path + " 에 " + property + " 가 없다");
        p.intValue = value;
        so.ApplyModifiedProperties();
    }

    static Material Mat(string name, string shader)
    {
        string path = "Assets/Resources/Stage/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader found = Shader.Find(shader) ?? throw new Exception("셰이더가 없다: " + shader);
        if (material == null) { material = new Material(found); AssetDatabase.CreateAsset(material, path); }
        material.shader = found;
        EditorUtility.SetDirty(material);
        return material;
    }
}
