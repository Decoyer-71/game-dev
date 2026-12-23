// 머무는 곳에서 창안 화면까지 실제 단추를 눌러 가며 한 무공을 짓고 찍는다. Play 를 막 켠 표지에서 실행한다(첫 장면은 스스로 넘긴다).
// 실행:  unity command script run --file AgentScripts/dots/InventWalk.cs --entry InventWalk.Run --args '["<폴더>"]' --timeout 60
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using UnityEngine;
using UnityEngine.UI;

public static class InventWalk
{
    public static async Task<string> Run(string folder)
    {
        Application.runInBackground = true;
        System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Jianghu.Unity.Game.GameApp")).First(t => t != null).GetField("SaveName").SetValue(null, "journey_walk.txt");
        Directory.CreateDirectory(folder);
        for (int i = 0; i < 400 && Find("Arts") == null; i++)
        {
            Button next = Find("NewGame") ?? Find("Choice0") ?? Find("Advance");
            if (next != null) next.onClick.Invoke();
            await Task.Delay(70);
        }
        await Task.Delay(900);
        MonoBehaviour app = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "GameApp");
        var state = (JourneyState)app.GetType().GetProperty("State", BindingFlags.Instance | BindingFlags.Public).GetValue(app);
        foreach (string name in new[] { "절정검법", "양화신공", "피신보", "환혈참", "벌중도법" })
        {
            LearnedArt art = state.Learn(StoryLibrary.FindArt(name)) ?? state.Find(name);
            state.EarnLore(100);
            while (state.CanTrain(art) && art.Stage < 5) state.Train(art);
        }
        state.TakeInsights();
        state.Awaken(6);
        await Press("Arts"); await Shot(folder, "a_arts");
        await Press("Invent"); await Shot(folder, "b_empty");
        await Press("Example0"); await Shot(folder, "b_example"); await Press("Wipe");
        await Press("Letter 화"); await Press("Letter 절"); await Shot(folder, "c_problem");
        await Press("Letter 환"); await Press("Letter 혈"); await Shot(folder, "d_made");
        await Press("Make"); await Shot(folder, "e_done");
        return string.Join(", ", state.Arts.Select(a => a.Art.Name + a.Stage)) + " / " + state.Day + "일";
    }

    static System.Collections.Generic.IEnumerable<Button> All() => Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.isActiveAndEnabled);
    static Button Find(string name) => All().FirstOrDefault(b => b.name == name);

    static async Task Press(string name)
    {
        Button button = Find(name) ?? throw new System.Exception("없는 단추: " + name);
        if (!button.interactable) throw new System.Exception("눌리지 않는다: " + name);
        button.onClick.Invoke();
        await Task.Delay(250);
    }

    static async Task Shot(string folder, string name)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
        await Task.Delay(250);
    }
}
