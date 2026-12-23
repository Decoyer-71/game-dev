// 입체 무대가 쓰는 자산을 만든다 — 재질 넷 · 이펙트 묶음 · 3D 렌더러 설정.
//
// 실행:  unity command script run --file AgentScripts/dots/PrepareStage.cs --entry PrepareStage.Run
// 결과:  Assets/Resources/Stage/{Dot,Voxel,WetFloor,Glow,Mote}.mat · SpellBook.asset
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
using PaintedSpells;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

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
        Set("Assets/Settings/UniversalRP.asset", "m_SoftShadowsSupported", 1);

        Material dot = Mat("Dot", "Universal Render Pipeline/Lit");
        dot.SetFloat("_AlphaClip", 1f); dot.SetFloat("_Cutoff", 0.5f); dot.EnableKeyword("_ALPHATEST_ON"); dot.SetOverrideTag("RenderType", "TransparentCutout");
        dot.renderQueue = (int)RenderQueue.AlphaTest;
        dot.SetFloat("_Cull", 0f); dot.SetFloat("_Smoothness", 0f); dot.SetFloat("_SpecularHighlights", 0f); dot.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
        dot.SetFloat("_EnvironmentReflections", 0f); dot.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
        dot.EnableKeyword("_EMISSION"); dot.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; dot.SetColor("_EmissionColor", Color.white * 0.4f);
        dot.SetTexture("_EmissionMap", Texture2D.whiteTexture);

        Material voxel = Mat("Voxel", "Universal Render Pipeline/Lit");
        voxel.SetFloat("_Smoothness", 0.04f); voxel.SetFloat("_Metallic", 0f);
        voxel.SetFloat("_EnvironmentReflections", 0f); voxel.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");

        // 젖은 바닥 — 비치지만 깊이는 남긴다. 투명 차례(3000)에 그리면 깊이가 없어 초점 흐림이 바닥을 통째로 뭉갠다.
        Material wet = Mat("WetFloor", "Universal Render Pipeline/Lit");
        wet.SetFloat("_Surface", 1f); wet.SetFloat("_Blend", 0f); wet.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        wet.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); wet.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        wet.SetFloat("_ZWrite", 1f); wet.SetOverrideTag("RenderType", "TransparentCutout"); wet.renderQueue = 2460;
        wet.SetFloat("_Smoothness", 0.55f); wet.SetFloat("_Metallic", 0f);
        wet.SetFloat("_EnvironmentReflections", 0f); wet.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");

        Mat("Glow", "Universal Render Pipeline/Unlit");

        Material mote = Mat("Mote", "Universal Render Pipeline/Particles/Unlit");
        mote.SetFloat("_Surface", 1f); mote.SetFloat("_Blend", 0f); mote.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); mote.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        mote.SetFloat("_ZWrite", 0f); mote.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mote.SetOverrideTag("RenderType", "Transparent"); mote.renderQueue = (int)RenderQueue.Transparent;

        log.AppendLine(Spells());
        AssetDatabase.SaveAssets();
        return log.ToString();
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

    static string Spells()
    {
        const string path = "Assets/Resources/Stage/SpellBook.asset";
        var book = AssetDatabase.LoadAssetAtPath<SpellBook>(path);
        if (book == null) { book = ScriptableObject.CreateInstance<SpellBook>(); AssetDatabase.CreateAsset(book, path); }

        var entries = new List<SpellBook.Entry>();
        foreach (string folder in Directory.GetDirectories("Assets/PaintedSpells/Spells").Select(d => d.Replace('\\', '/')))
        {
            string prefabPath = Directory.GetFiles(folder, "*.prefab").First().Replace('\\', '/');
            var spell = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponent<PaintedSpell>();
            Sprite sprite = spell.GetComponent<SpriteRenderer>().sprite;
            // 이 스크립트는 메모리에서 컴파일돼 JsonUtility 가 안쪽 형을 못 읽는다. 필요한 셋만 직접 찾는다.
            string info = File.ReadAllText(folder + "/info.json");
            float full = float.Parse(Regex.Match(info, "\"size\"\\s*:\\s*\\[\\s*(\\d+)").Groups[1].Value);
            Match foot = Regex.Match(info, "\"target_feet\"\\s*:\\s*\\{\\s*\"x\"\\s*:\\s*(\\d+)\\s*,\\s*\"y\"\\s*:\\s*(\\d+)");
            int[] hits = Regex.Matches(info, "\"frame\"\\s*:\\s*(\\d+)").Cast<Match>().Select(m => int.Parse(m.Groups[1].Value)).ToArray();
            // 원본 그림의 발 자리(왼쪽 위가 원점, px) → 스프라이트 피벗 기준 거리
            float unit = sprite.bounds.size.x / full;
            var feet = new Vector2(sprite.bounds.min.x + float.Parse(foot.Groups[1].Value) * unit, sprite.bounds.max.y - float.Parse(foot.Groups[2].Value) * unit);
            entries.Add(new SpellBook.Entry
            {
                name = Path.GetFileNameWithoutExtension(prefabPath), prefab = spell, feet = feet, width = sprite.bounds.size.x,
                hitTime = hits.Length > 0 ? hits.Min() / 30f : 0.4f,
            });
        }
        book.entries = entries.ToArray();
        EditorUtility.SetDirty(book);
        return string.Join("\n", entries.Select(e => e.name + " feet " + e.feet + " width " + e.width + " hit " + e.hitTime.ToString("0.00")));
    }
}
