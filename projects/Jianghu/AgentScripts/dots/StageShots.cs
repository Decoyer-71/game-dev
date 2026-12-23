// 무대를 전부 세워 한 장씩 찍는다. Play 중에 실행한다.
// 실행:  unity command script run --file AgentScripts/dots/StageShots.cs --entry StageShots.Run --args '["<폴더>","*"]' --timeout 120
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Jianghu.Unity.Stage;
using UnityEngine;

public static class StageShots
{
    public static async Task<string> Run(string folder, string which)
    {
        var log = new StringBuilder();
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
        WorldStage stage = Object.FindFirstObjectByType<WorldStage>();
        if (stage == null) stage = WorldStage.Create();
        foreach (string name in StageRecipes.Names)
        {
            if (which != "*" && which != name) continue;
            float t0 = Time.realtimeSinceStartup;
            stage.Show(name);
            float built = Time.realtimeSinceStartup - t0;
            stage.ClearActors();
            stage.Enter("주인공", -2.1f, true);
            stage.Enter("산적", 1.9f, false, 0.5f);
            stage.Enter("산채주", 3.0f, false, -0.5f);
            stage.Aim(StageShot.Battle, 0f);
            await Task.Delay(700);
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            stage.Eye.targetTexture = rt; stage.Eye.Render(); stage.Eye.targetTexture = null;
            RenderTexture.active = rt;
            var shot = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            shot.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); RenderTexture.active = null;
            int index = 0; foreach (string n in StageRecipes.Names) { if (n == name) break; index++; }
            File.WriteAllBytes(Path.Combine(folder, "stage" + index + ".png"), shot.EncodeToPNG());
            Object.Destroy(shot); rt.Release();
            log.AppendLine(index + " " + name + " 짓는 데 " + built.ToString("0.00") + "초");
        }
        return log.ToString();
    }
}
