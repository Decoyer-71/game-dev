// 사람 대신 단추를 눌러 게임을 걷고, 처음 보는 화면마다 한 장씩 찍는다. Play 중에 실행한다.
// 실행:  unity command script run --file AgentScripts/dots/PlayWalk.cs --entry PlayWalk.Run --args '["<폴더>",50,1,""]' --timeout 90
// 인자:  찍을 폴더 · 걷는 시간(초) · 살초에 옳게 답하는가(1/0). 살초·결말처럼 이 낱말이 든 화면만 찍는다(빈 값이면 전부).
//        폴더의 seen.txt 에 "이어" 한 줄을 미리 적어 두면 표지에서 이어 가기를 누른다(journey_walk.txt).
//        이어서 다시 부르면 그 자리에서 계속 걷는다.
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

public static class PlayWalk
{
    public static async Task<string> Run(string folder, int seconds, int wise, string only)
    {
        Application.runInBackground = true;
        System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Jianghu.Unity.Game.GameApp")).First(t => t != null).GetField("SaveName").SetValue(null, "journey_walk.txt");
        var log = new StringBuilder();
        string notes = Path.Combine(folder, "seen.txt");
        var seen = new HashSet<string>(File.Exists(notes) ? File.ReadAllLines(notes) : new string[0]);   // 이어 걸을 때 본 것을 기억한다
        int shot = Directory.GetFiles(folder, "*.png").Length;
        var errors = new List<string>();
        Application.LogCallback listen = (text, stack, type) => { if (type == LogType.Exception || type == LogType.Error) errors.Add(text + "\n" + stack); };
        Application.logMessageReceived += listen;
        float end = Time.realtimeSinceStartup + seconds;
        var rng = new System.Random(shot + 5);

        async Task Shot(string what, int wait)
        {
            if (only.Length > 0 && !only.Split(',').Any(what.Contains)) return;
            await Task.Delay(wait);
            string file = shot++.ToString("00") + ".png";
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, file));
            log.AppendLine(file + "  " + what);
            await Task.Delay(120);
        }

        while (Time.realtimeSinceStartup < end && errors.Count == 0)
        {
            await Task.Delay(60);
            List<Button> buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.isActiveAndEnabled && b.interactable).ToList();
            var curtain = GameObject.Find("Curtain");
            if (curtain == null || curtain.GetComponent<Image>().raycastTarget) continue;
            buttons.RemoveAll(b => b == null);
            Button Named(string n) => buttons.FirstOrDefault(b => b != null && b.name == n);
            Button Starts(string n) { var a = buttons.Where(b => b != null && b.name.StartsWith(n)).ToList(); return a.Count == 0 ? null : a[rng.Next(a.Count)]; }

            if (GameObject.Find("Battle") != null)
            {
                Button answer = Starts("Answer");
                if (answer != null)
                {
                    if (seen.Add("crisis" + GameObject.Find("Tell").GetComponent<Text>().text)) await Shot("살초", 500);
                    if (wise == 1)
                    {
                        string tell = GameObject.Find("Tell").GetComponent<Text>().text;
                        string best = tell.Contains("비킬 틈") ? "Block" : tell.Contains("눈은") || tell.Contains("휘어") ? "Clash" : "Dodge";
                        answer = Named("Answer" + best) ?? answer;
                    }
                    answer.onClick.Invoke();
                    if (seen.Add("answered" + answer.name)) await Shot("답 " + answer.name, 350);
                    continue;
                }
                Button finisher = Starts("Finisher");
                if (finisher != null)
                {
                    finisher.onClick.Invoke();
                    if (seen.Add("fin" + finisher.name)) { await Shot("절초 " + finisher.name, 900); await Shot("절초 연출", 1100); }
                    continue;
                }
                if (only.Length > 0 && Named("Speed") != null && Named("Speed").GetComponentInChildren<Text>().text.StartsWith("보통")) Named("Speed").onClick.Invoke();
                if (seen.Add("battle")) { await Shot("싸움", 900); await Shot("싸움", 350); await Shot("싸움", 350); }
                continue;
            }
            Button go = Named("NewGame");
            if (go != null) { await Shot("표지", 700); (seen.Contains("이어") ? Named2("Continue") : Named2("NewGame"))?.onClick.Invoke(); continue; }
            if (GameObject.Find("Act") != null) { await Shot("막", 900); GameObject.Find("Night").GetComponent<Button>().onClick.Invoke(); await Task.Delay(800); continue; }
            go = Starts("Choice");
            if (go != null) { if (seen.Add("choice" + buttons.Count(b => b != null && b.name.StartsWith("Choice")))) await Shot("고르기", 300); go.onClick.Invoke(); continue; }
            go = Named("Advance");
            if (go != null)
            {
                Text plate = GameObject.Find("Plate")?.GetComponentInChildren<Text>();
                if (seen.Add("say" + (plate == null ? "" : plate.text) + Stage())) await Shot("말 " + (plate == null ? "(서술)" : plate.text), 1200);
                go.onClick.Invoke(); await Task.Delay(40); if (go != null) go.onClick.Invoke();
                continue;
            }
            if (GameObject.Find("Ending") != null) { await Shot("결말", 1500); break; }
            if (GameObject.Find("Map") != null)
            {
                if (seen.Add("map")) await Shot("지도", 300);
                go = Starts("Go "); if (go != null) go.onClick.Invoke();
                continue;
            }
            if (Named("Close") != null)
            {
                await Shot("무공", 300); if (Named("Train") != null) { Named("Train").onClick.Invoke(); await Shot("수련", 500); } GameObject.Find("Close").GetComponent<Button>().onClick.Invoke();
                continue;
            }
            if (Named("CloseRest") != null)
            {
                if (seen.Add("rest")) await Shot("휴식", 300);
                go = Named("Lodge") ?? Named("Camp") ?? Named("CloseRest");
                go.onClick.Invoke(); await Task.Delay(500); Named2("CloseRest")?.onClick.Invoke();
                continue;
            }
            foreach (string page in new[] { "ClosePack", "CloseDiary" })
                if (Named2(page) != null) { if (seen.Add(page)) await Shot(page, 300); (Starts("Give ") ?? Named2(page)).onClick.Invoke(); await Task.Delay(300); }
            if (Named("CloseShop") != null)
            {
                await Shot("병기 가게", 300);
                go = Starts("Buy "); if (go != null) { go.onClick.Invoke(); await Shot("병기를 샀다", 400); }
                Named2("CloseShop").onClick.Invoke(); await Task.Delay(300);
                continue;
            }
            if (GameObject.Find("Place") != null)
            {
                if (seen.Add("place" + Stage()))
                {
                    await Shot("머무는 곳 " + Stage(), 500);
                    // 거리를 걸어 사람에게 말을 건다.
                    foreach (string who in Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(b => b.name.StartsWith("Folk ") || b.name == "Shop" || b.name == "Goods" || b.name == "Journal").Select(b => b.name).OrderBy(n => rng.Next()).Take(3).ToList())
                    {
                        Button near = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(b => b.name == who);
                        if (near == null) continue;
                        near.onClick.Invoke();
                        await Shot("걷는다 → " + who, 700);
                        for (int i = 0; i < 25 && GameObject.Find("Place") != null; i++) await Task.Delay(100);
                        if (who == "Shop") for (int i = 0; i < 50 && GameObject.Find("Place") != null; i++) await Task.Delay(100);
                        await Shot("닿았다 " + who, 200);
                        if (GameObject.Find("Place") == null) break;
                    }
                    continue;
                }
                // 한 번 본 사건은 다시 고르지 않는다 — 되풀이되는 사건에서 맴돌지 않게.
                List<Button> fresh = buttons.Where(b => b != null && b.name.StartsWith("Scene ") && !seen.Contains("did" + b.name)).ToList();
                go = fresh.Count == 0 ? null : fresh[rng.Next(fresh.Count)];
                if (go == null || seen.Add("artsOnce")) go = seen.Contains("arts") ? go : Named("Arts");
                if (go != null && go.name == "Arts") seen.Add("arts");
                if (go == null) go = GameObject.Find("Injury").GetComponent<Text>().text.Contains("%") ? Named("Rest") : Named("Road");
                if (go.name.StartsWith("Scene ")) { seen.Add("did" + go.name); log.AppendLine("   → " + go.name); }
                go.onClick.Invoke();
                for (int i = 0; i < 80 && GameObject.Find("Place") != null; i++) await Task.Delay(100);     // 걸어가는 동안 기다린다
            }
        }
        Application.logMessageReceived -= listen;
        File.WriteAllLines(notes, seen);
        foreach (string e in errors.Take(3)) log.AppendLine("!! " + e);
        return log.ToString();
    }

    static Button Named2(string name) => Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.isActiveAndEnabled && b.interactable && b.name == name);

    static string Stage()
    {
        var stage = Object.FindFirstObjectByType<Jianghu.Unity.Stage.WorldStage>();
        return stage == null ? "" : stage.StageName;
    }
}
