// 마을을 돌며 찍는다. Play 중에 실행한다. 표지 → 저장 이어 가기로 마을에 들어가 정한 자리마다 한 장.
// 실행:  unity command script run --file AgentScripts/dots/FieldTour.cs --entry FieldTour.Run --args '["<폴더>","<저장 파일>","청하진:18 15;30 16|낙양:36 18"]' --timeout 110
// 자리 앞에 '6시 ' 를 붙이면 그 시진(0 한밤 · 6 한낮 · 9 노을)의 하늘로 찍고, '속도' 라고 적으면 그 자리에서 3초 동안 프레임을 잰다.
// 자리 뒤에 '@단추 이름' 을 붙이면 그 단추를 누르고 닿은 뒤를 찍는다(예: 25 13@Folk 청하진 맨발의 장꾼).
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

public static class FieldTour
{
    const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    public static async Task<string> Run(string folder, string save, string stops)
    {
        Application.runInBackground = true;
        Directory.CreateDirectory(folder);
        System.Type type = System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Jianghu.Unity.Game.GameApp")).First(t => t != null);
        type.GetField("SaveName").SetValue(null, "journey_walk.txt");
        string target = Path.Combine(Application.persistentDataPath, "journey_walk.txt");
        var log = new StringBuilder();
        var errors = new List<string>();
        Application.LogCallback listen = (text, stack, kind) => { if (kind != LogType.Log) errors.Add(kind + " " + text); };
        Application.logMessageReceived += listen;
        int shot = Directory.GetFiles(folder, "*.png").Length;

        foreach (string stop in stops.Split('|'))
        {
            string place = stop.Substring(0, stop.IndexOf(':'));
            string text = System.Text.RegularExpressions.Regex.Replace(File.ReadAllText(save), @"(?m)^(무인\t[^\t]*\t)[^\t]*", "$1" + place);
            // 어느 화면에 있든 흐름을 끊고 표지부터 다시 돈다
            var game = (MonoBehaviour)Object.FindFirstObjectByType(type);
            game.StopAllCoroutines();
            Time.timeScale = 1f;        // 싸움의 느린 순간에 끊었을 수 있다
            foreach (Transform left in (Transform)type.GetProperty("Screen").GetValue(game)) Object.Destroy(left.gameObject);
            GameObject things = GameObject.Find("Things");
            if (things != null) Object.Destroy(things);
            await Task.Delay(100);
            game.StartCoroutine((System.Collections.IEnumerator)type.GetMethod("Flow", All).Invoke(game, null));
            await Until(() => Find("NewGame") != null && Clear());
            File.WriteAllText(target, text);
            if (Find("Continue") == null) { log.AppendLine("이어 가기가 없다"); break; }
            Find("Continue").onClick.Invoke();
            for (int i = 0; i < 500 && Find("Road") == null; i++)        // 마을에 들자마자 여는 이야기가 있으면 넘긴다
            {
                Button next = Find("CloseGuide") ?? Find("Night") ?? Find("Choice0") ?? Find("Advance");
                if (next != null && next.interactable) next.onClick.Invoke();
                await Task.Delay(60);
            }
            await Until(() => GameObject.Find("Place") != null && Clear());
            var app = (Component)Object.FindFirstObjectByType(type);
            await Task.Delay(4200);        // 마을 이름이 걷힐 때까지
            foreach (string whole in stop.Substring(place.Length + 1).Split(';'))
            {
                string spot = whole.Trim();
                if (spot == "속도")
                {
                    int sync = QualitySettings.vSyncCount, cap = Application.targetFrameRate;
                    QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
                    await Task.Delay(500);
                    int frames = Time.frameCount; float since = Time.realtimeSinceStartup;
                    await Task.Delay(3000);
                    log.AppendLine("속도 " + place + " " + ((Time.frameCount - frames) / (Time.realtimeSinceStartup - since)).ToString("0") + " 장/초");
                    QualitySettings.vSyncCount = sync; Application.targetFrameRate = cap;
                    continue;
                }
                int hour = spot.IndexOf("시 ");
                if (hour > 0)
                {
                    object state = type.GetProperty("State").GetValue(app);
                    int goal = int.Parse(spot.Substring(0, hour));
                    for (int i = 0; i < 12 && (int)state.GetType().GetProperty("Hour").GetValue(state) != goal; i++) state.GetType().GetMethod("PassHours").Invoke(state, new object[] { 1 });
                    object stage = type.GetProperty("Stage").GetValue(app);
                    stage.GetType().GetMethod("Daylight").Invoke(stage, new object[] { (float)goal, true });
                    spot = spot.Substring(hour + 2);
                }
                string[] parts = spot.Split('@');
                string[] at = parts[0].Trim().Split(' ');
                if (at.Length == 2) type.GetProperty("At").SetValue(app, new FieldPoint(double.Parse(at[0], CultureInfo.InvariantCulture), double.Parse(at[1], CultureInfo.InvariantCulture)));
                await Task.Delay(900);
                for (int i = 1; i < parts.Length; i++)
                {
                    Button press = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(b => b.name.StartsWith(parts[i]));
                    if (press == null) { log.AppendLine("없는 단추 " + parts[i]); continue; }
                    press.onClick.Invoke();
                    await Task.Delay(1600);
                }
                string file = shot++.ToString("00") + ".png";
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, file));
                log.AppendLine(file + " " + place + " " + spot);
                await Task.Delay(150);
            }
        }
        Application.logMessageReceived -= listen;
        foreach (string e in errors.Distinct().Take(12)) log.AppendLine("!! " + e);
        return log.ToString();
    }

    static Button Find(string name) => Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.isActiveAndEnabled && b.name == name);
    static bool Clear() { var c = GameObject.Find("Curtain"); return c != null && !c.GetComponent<Image>().raycastTarget && c.GetComponent<Image>().color.a < 0.1f; }
    static async Task Until(System.Func<bool> ready) { for (int i = 0; i < 100 && !ready(); i++) await Task.Delay(100); }
}
