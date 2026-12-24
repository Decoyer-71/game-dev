// dots/StageShots.cs 와 같으나 무대마다 Refresh 를 하지 않는다. 여럿이 같은 폴더에서 일할 때 남이 저장한 코드가 들어와 Play 가 끊기고 뒷무대가 빠졌다(2026-12-25). 새로 들여오기는 stages.sh 가 Play 전에 한 번 한다.
// 무대 하나에 인물을 세우고 한 장 찍는다. Play 중에 실행한다. set.txt 를 고친 뒤 다시 부르면 바뀐 배치로 다시 짓는다.
// 실행:  unity command script run --file AgentScripts/tools/StageTour.cs --entry StageTour.Run --args '["<결과.png>","사당","talk","주인공,노검객"]' --timeout 60
// 여럿:  --entry StageTour.All --args '["<폴더>","사당 객잔 …","wide","주인공,노검객"]'   무대마다 <폴더>/<무대>.png
// 인자:  결과 그림 · 무대 · 구도(talk/battle/wide) · 인물들(첫 사람이 왼쪽, 나머지는 오른쪽에서 마주 본다)
using System.IO;
using System.Threading.Tasks;
using Jianghu.Unity.Stage;
using UnityEditor;
using UnityEngine;

public static class StageTour
{
    public static async Task<string> All(string folder, string names, string framing, string looks)
    {
        Directory.CreateDirectory(folder);
        foreach (string name in names.Split(' ')) await Run(folder + "/" + name + ".png", name, framing, looks);
        return folder;
    }

    public static async Task<string> Run(string target, string name, string framing, string looks)
    {

        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
        foreach (WorldStage old in Object.FindObjectsByType<WorldStage>(FindObjectsSortMode.None)) Object.DestroyImmediate(old.gameObject);
        WorldStage stage = WorldStage.Create();
        stage.Show(name);
        string[] cast = looks.Split(',');
        for (int i = 0; i < cast.Length; i++)
        {
            DotActor actor = stage.Enter(cast[i], i == 0 ? -1.3f : 1.1f + (i - 1) * 1.2f, i == 0, i < 2 ? 0f : (i % 2 == 0 ? 0.7f : -0.7f));
            if (framing == "talk") actor.Rest = DotMotion.Stand;
        }
        stage.Aim(framing == "talk" ? StageShot.Talk : framing == "battle" ? StageShot.Battle : StageShot.Wide, 0f);
        await Task.Delay(700);
        var rt = new RenderTexture(1920, 1080, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        stage.Eye.targetTexture = rt; stage.Eye.Render(); stage.Eye.targetTexture = null;
        RenderTexture.active = rt;
        var shot = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
        shot.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0); RenderTexture.active = null;
        File.WriteAllBytes(target, shot.EncodeToPNG());
        Object.Destroy(shot); rt.Release();
        return target;
    }
}
