// 윈도우 실행 파일을 만든다. Play 를 멈추고 실행한다.
// 실행:  unity command script run --file AgentScripts/build/BuildGame.cs --entry BuildGame.Run --timeout 900
// 결과:  Builds/Gangho/Gangho.exe (커밋하지 않는다)
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

public static class BuildGame
{
    public static string Run() => To("Gangho");

    /// 시험판은 다른 폴더에 만든다 — 하던 게임을 덮지 않는다.
    public static string To(string folder)
    {
        if (EditorApplication.isPlaying) throw new Exception("Play 를 먼저 멈춘다.");
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "Builds/" + folder + "/Gangho.exe",
            target = BuildTarget.StandaloneWindows64,
        });
        return report.summary.result + " · 오류 " + report.summary.totalErrors + " · " + report.summary.totalSize / 1048576 + "MB · " + report.summary.totalTime.TotalSeconds.ToString("0") + "초\n"
            + string.Join("\n", report.steps.SelectMany(s => s.messages).Where(m => m.type == UnityEngine.LogType.Error).Select(m => m.content).Take(10));
    }
}
