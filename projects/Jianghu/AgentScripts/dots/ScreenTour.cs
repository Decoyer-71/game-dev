using Jianghu.Core.Martial;
// 저장을 이어서 단추를 차례로 누르고, 적어 준 자리에서 찍는다. Play 를 막 켠 표지에서 실행한다.
// 실행:  unity command script run --file AgentScripts/dots/ScreenTour.cs --entry ScreenTour.Run --args '["<폴더>","Continue|~2|Arts|#무공|Back"]' --timeout 100
// 걸음:  단추 이름(앞부분만 맞아도 된다) 누르기 · "#이름" 찍기 · "~초" 기다리기 · "@x z" 그 자리로 옮겨 서기 · "?이름" 있으면 누르기 · "^" 이야기를 넘겨 마을로 · "!이름 초" 0.25초마다 이어 찍기
//        "<F" 는 그 글쇠를 누른다.
//        "*기세" 는 싸우는 중에 기세를 가득 채운다(절초를 바로 찍는다).
//        "*동료기세" 는 동료의 기세를 채우고, "*살초" 는 적이 다음 차례에 살초를 쓰게 한다.
//        "*보기 0 1" 은 땅에 선 주인공을 위쪽으로 돌려세운다(아래는 0 -1). "<F" 앞에 쓴다.
//        "*적체력 40" 은 적의, "*우리체력 40" 은 우리 편의 남은 체력을 그만큼(%)으로 깎는다.
//        "*걸기 3,1" 은 적마다 상태이상을 건다(번호는 StatusEffectKind).
//        "&이름 초" 는 초당 30장과 소리(이름.wav)를 받아 적기 시작하고, 뒤에 오는 "&" 가 다 적을 때까지 기다린다. ffmpeg 으로 묶는다. 화면이 느려져도 그림과 소리는 제때 맞는다.
//        "*코드이름 값" 은 JourneyState 에 심득 등을 준다(심득 · 깨달음 · 은전).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class ScreenTour
{
    /// <summary>절초 단추가 쥐고 있는 싸움을 찾아 기세를 채운다.</summary>
    private static void Brim()
    {
        object battle = Battle();
        if (battle != null) battle.GetType().GetProperty("Momentum").SetValue(battle, 100);
    }

    /// <summary>땅에 선 주인공을 그쪽으로 돌려세운다(*보기 0 1 은 위쪽).</summary>
    private static void Look(MonoBehaviour app, Vector2 way)
    {
        app.GetType().GetProperty("Way").SetValue(app, way);
        string face = (string)app.GetType().GetProperty("HeroFace").GetValue(app);
        foreach (var actor in Object.FindObjectsByType<Jianghu.Unity.Stage.DotActor>(FindObjectsSortMode.None)) if (actor.Look == face) actor.Turn(way);
    }

    /// <summary>동료의 기세를 가득 채우거나(*동료기세), 적이 다음 차례에 살초를 쓰게 한다(*살초).</summary>
    private static void Urge(bool killing)
    {
        object battle = Battle();
        if (battle == null) return;
        var counts = (int[])battle.GetType().GetField(killing ? "turnsSinceCrisis" : "spirits", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(battle);
        for (int i = 0; i < counts.Length; i++) counts[i] = killing ? 90 : 100;
    }

    /// <summary>적의 남은 체력을 깎는다(*적체력 40).</summary>
    private static void Wound(int percent, string side = "foes")
    {
        const BindingFlags All = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        object battle = Battle() ?? throw new System.Exception("싸우는 중이 아니다");
        foreach (object foe in (System.Array)battle.GetType().GetField(side, All).GetValue(battle))
        {
            FieldInfo health = foe.GetType().GetField("Health", All);
            health.SetValue(foe, System.Math.Max(1, (int)health.GetValue(foe) * percent / 100));
        }
    }

    /// <summary>적마다 상태이상을 하나씩 건다. 번호는 StatusEffectKind 다(3 은 마비). 화면 표시를 보려는 것이다.</summary>
    private static void Ail(string kinds)
    {
        const BindingFlags All = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        object battle = Battle() ?? throw new System.Exception("싸우는 중이 아니다");
        var foes = (System.Array)battle.GetType().GetField("foes", All).GetValue(battle);
        string[] each = kinds.Split(',');
        for (int i = 0; i < foes.Length && i < each.Length; i++)
        {
            object foe = foes.GetValue(i);
            int kind = int.Parse(each[i]);
            if (kind == 3) { foe.GetType().GetField("ParalyzeTurns", All).SetValue(foe, 3); continue; }
            var list = (System.Collections.IList)foe.GetType().GetField("Statuses", All).GetValue(foe);
            System.Type type = list.GetType().GetGenericArguments()[0];
            object status = System.Activator.CreateInstance(type, true);
            FieldInfo kindField = type.GetField("Kind");
            kindField.SetValue(status, System.Enum.ToObject(kindField.FieldType, kind));
            type.GetField("Potency").SetValue(status, 8);
            type.GetField("RemainingTurns").SetValue(status, 6);
            type.GetField("Stacks").SetValue(status, 3);
            list.Add(status);
        }
    }

    private static object Battle()
    {
        const BindingFlags All = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        Button button = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(b => b.name.StartsWith("Finisher"));
        if (button == null) return null;     // 아직 싸움이 아니다
        var seen = new HashSet<object>();
        var next = new Queue<(object item, int depth)>();
        next.Enqueue((button.onClick, 0));
        while (next.Count > 0)
        {
            (object item, int depth) = next.Dequeue();
            if (item == null || depth > 10 || item is string || item.GetType().IsPrimitive || !seen.Add(item)) continue;
            if (item.GetType().Name == "LiveBattle") return item;
            if (item is System.Delegate call) { next.Enqueue((call.Target, depth + 1)); continue; }
            if (item is System.Collections.IList list) { foreach (object one in list) next.Enqueue((one, depth + 1)); continue; }
            if (item is Object && !(item is MonoBehaviour)) continue;
            for (System.Type type = item.GetType(); type != null && type != typeof(object); type = type.BaseType)
                foreach (FieldInfo field in type.GetFields(All)) next.Enqueue((field.GetValue(item), depth + 1));
        }
        throw new System.Exception("싸우는 중이 아니다");
    }

    private const int Rate = 30;
    private static bool filming;

    /// <summary>게임의 시간을 한 장에 1/30초씩 밀며 그림과 소리를 함께 적는다.</summary>
    private static System.Collections.IEnumerator Film(string folder, string name, int frames)
    {
        filming = true;
        Time.captureFramerate = Rate;
        bool hushed = UnityEditor.EditorUtility.audioMasterMute;          // 받아 적는 동안에는 스피커로 나가지 않는다(AudioRenderer.Start). 음소거인 채로는 파일도 빈다
        AudioRenderer.Start();
        UnityEditor.EditorUtility.audioMasterMute = false;
        int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
        var sound = new List<float>();
        var pause = new WaitForEndOfFrame();
        for (int i = 0; i < frames; i++)
        {
            yield return pause;
            using (var part = new Unity.Collections.NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * channels, Unity.Collections.Allocator.Temp))
            {
                AudioRenderer.Render(part);
                sound.AddRange(part);
            }
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + i.ToString("0000") + ".jpg"), shot.EncodeToJPG(93));
            Object.Destroy(shot);
        }
        UnityEditor.EditorUtility.audioMasterMute = hushed;
        AudioRenderer.Stop();
        Time.captureFramerate = 0;
        using (var wav = new BinaryWriter(File.Create(Path.Combine(folder, name + ".wav"))))
        {
            int rate = AudioSettings.outputSampleRate, bytes = sound.Count * 2;
            wav.Write(Encoding.ASCII.GetBytes("RIFF")); wav.Write(36 + bytes); wav.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); wav.Write(16);
            wav.Write((short)1); wav.Write((short)channels); wav.Write(rate); wav.Write(rate * channels * 2); wav.Write((short)(channels * 2)); wav.Write((short)16);
            wav.Write(Encoding.ASCII.GetBytes("data")); wav.Write(bytes);
            foreach (float s in sound) wav.Write((short)(Mathf.Clamp(s, -1f, 1f) * 32767f));
        }
        filming = false;
    }

    public static async Task<string> Run(string folder, string steps)
    {
        Application.runInBackground = true;
        System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Jianghu.Unity.Game.GameApp")).First(t => t != null).GetField("SaveName").SetValue(null, "journey_walk.txt");
        Directory.CreateDirectory(folder);
        var log = new StringBuilder();
        Application.LogCallback listen = (text, stack, type) => { if (type == LogType.Exception || type == LogType.Error || type == LogType.Warning) log.AppendLine("!! " + text + "\n" + stack); };
        Application.logMessageReceived += listen;
        foreach (string step in steps.Split('|'))
        {
            string rest = step.Length > 1 ? step.Substring(1) : "";
            if (step[0] == '#') { await Shot(folder, rest); continue; }
            if (step[0] == '<')      // "<글쇠" — 자판을 한 번 누른 것으로 친다(F · Escape …)
            {
                System.AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Jianghu.Unity.Game.Press")).First(t => t != null).GetField("Tapped").SetValue(null, System.Enum.Parse(typeof(KeyCode), rest));
                await Task.Delay(30);
                continue;
            }
            if (step[0] == '~') { await Task.Delay((int)(float.Parse(rest) * 1000)); continue; }
            if (step[0] == '!')
            {
                string[] w = rest.Split(' ');
                float end = Time.realtimeSinceStartup + float.Parse(w[1]);
                for (int i = 0; Time.realtimeSinceStartup < end; i++) await Shot(folder, w[0] + i.ToString("00"));
                continue;
            }
            if (step[0] == '&')
            {
                if (rest.Length == 0) { while (filming) await Task.Delay(100); continue; }
                string[] w = rest.Split(' ');
                Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "GameApp").StartCoroutine(Film(folder, w[0], (int)(float.Parse(w[1]) * Rate)));
                continue;
            }
            if (step[0] == '=')      // "=단추 초" — 그 단추가 나올 때까지 기다렸다 누른다. 그동안 기세를 채우고 살초는 막고 안내는 닫는다. "=먹 초" 는 먹 연출이 시작될 때까지.
            {
                string[] w = rest.Split(' ');
                float end = Time.realtimeSinceStartup + float.Parse(w[1]);
                bool done = false;
                while (!done && Time.realtimeSinceStartup < end)
                {
                    await Task.Delay(40);
                    if (w[0] == "먹") { done = Shader.GetGlobalVector("_JianghuInk").x > 0f; continue; }
                    Brim();
                    List<Button> live = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.isActiveAndEnabled && b.interactable).ToList();
                    Button wanted = live.FirstOrDefault(b => b.name == w[0]), aside = live.FirstOrDefault(b => b.name == "CloseGuide" || b.name == "AnswerBlock");
                    if (aside != null) aside.onClick.Invoke(); else if (wanted != null) { wanted.onClick.Invoke(); done = true; }
                }
                if (!done) log.AppendLine("오지 않았다: " + w[0]);
                continue;
            }
            if (step[0] == '+')      // "+장면" — 마을 화면을 걷고 그 장면을 바로 연다
            {
                MonoBehaviour app = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "GameApp");
                const BindingFlags All = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
                app.StopAllCoroutines();
                foreach (Transform old in ((Component)app.GetType().GetProperty("Screen", All).GetValue(app)).transform) if (old.name != "Curtain") Object.Destroy(old.gameObject);
                object library = app.GetType().GetProperty("Library", All).GetValue(app);
                object scene = library.GetType().GetMethod("SceneOf").Invoke(library, new object[] { rest });
                System.Type player = app.GetType().Assembly.GetType("Jianghu.Unity.Game.StoryPlayer");
                ConstructorInfo made = player.GetConstructors(All).First(c => c.GetParameters().Length >= 2 && c.GetParameters()[1].ParameterType.Name == "StoryScene");
                object story = made.Invoke(made.GetParameters().Select((q, i) => i == 0 ? app : i == 1 ? scene : q.HasDefaultValue ? q.DefaultValue : null).ToArray());
                app.StartCoroutine((System.Collections.IEnumerator)player.GetMethod("Run", All).Invoke(story, null));
                await Task.Delay(500);
                continue;
            }
            if (step[0] == '^')      // 이야기를 넘겨 마을로 나온다. 뒤에 글을 적으면 그 글이 화면에 뜰 때 멈춘다
            {
                for (int i = 0; i < 800 && !Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Any(b => b.name == "Road"); i++)
                {
                    if (rest.Length > 0 && Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t => t.text.Contains(rest))) break;
                    Button next = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).OrderBy(b => b.name == "Advance" ? 1 : 0).FirstOrDefault(b => b.isActiveAndEnabled && b.interactable && (b.name == "Advance" || b.name == "Night" || b.name == "Choice0" || b.name == "CloseGuide"));
                    if (next != null) next.onClick.Invoke();
                    await Task.Delay(60);
                }
                await Task.Delay(700); continue;
            }
            if (step[0] == '>')      // 이야기를 n 번 넘기며 넘길 때마다 찍는다: ">이름 번수 간격"
            {
                string[] w = rest.Split(' ');
                for (int i = 0; i < int.Parse(w[1]); i++)
                {
                    await Task.Delay(int.Parse(w[2]));
                    await Shot(folder, w[0] + i.ToString("00"));
                    for (int k = 0; k < 2; k++)
                    {
                        Button next = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.isActiveAndEnabled && b.interactable && (b.name == "Advance" || b.name == "Choice0" || b.name == "CloseGuide" || b.name == "Engage"));
                        if (next != null) next.onClick.Invoke();
                        await Task.Delay(60);
                    }
                }
                continue;
            }
            if (step[0] == '%')      // 마우스를 올린다
            {
                GameObject over = Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None).Select(r => r.gameObject).FirstOrDefault(g => g.name == rest);
                if (over == null) log.AppendLine("없다: " + rest); else ExecuteEvents.ExecuteHierarchy(over, new PointerEventData(EventSystem.current), ExecuteEvents.pointerEnterHandler);
                await Task.Delay(500); continue;
            }
            if (step[0] == '@' || step[0] == '*')
            {
                MonoBehaviour app = Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None).First(m => m.GetType().Name == "GameApp");
                string[] w = rest.Split(' ');
                if (w[0] == "기세") { Brim(); continue; }
                if (w[0] == "동료기세" || w[0] == "살초") { Urge(w[0] == "살초"); continue; }
                if (w[0] == "걸기") { Ail(w[1]); continue; }
                if (w[0] == "적체력" || w[0] == "우리체력") { Wound(int.Parse(w[1]), w[0] == "적체력" ? "foes" : "heroSide"); continue; }
                if (w[0] == "보기") { Look(app, new Vector2(float.Parse(w[1]), float.Parse(w[2]))); continue; }
                if (step[0] == '@') app.GetType().GetProperty("At").SetValue(app, new FieldPoint(double.Parse(w[0]), double.Parse(w[1])));
                else
                {
                    var state = (JourneyState)app.GetType().GetProperty("State").GetValue(app);
                    if (w[0] == "심득") state.EarnLore(int.Parse(w[1])); else if (w[0] == "은전") state.EarnSilver(int.Parse(w[1])); else if (w[0] == "깨달음") state.Awaken(int.Parse(w[1]));
                    else foreach (MartialArt art in MartialArtCatalog.All) if (art.Name == w[0]) state.Equip(state.Find(art.Name) ?? state.Learn(art, int.Parse(w[1])));      // "*무공 익힌횟수" — 익혀서 찬다
                }
                continue;
            }
            bool maybe = step[0] == '?';
            string name = maybe ? rest : step;
            Button button = null;
            for (int i = 0; i < (maybe ? 4 : 60) && button == null; i++)
            {
                List<Button> all = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.isActiveAndEnabled && b.interactable).ToList();
                button = all.LastOrDefault(b => b.name == name) ?? all.FirstOrDefault(b => b.name.StartsWith(name));
                if (button == null) await Task.Delay(100);
            }
            if (button == null) { if (!maybe) { log.AppendLine("없는 단추: " + name + " — 있는 것: " + string.Join(", ", Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.isActiveAndEnabled).Select(b => b.name).Take(40))); break; } continue; }
            button.onClick.Invoke();
            await Task.Delay(300);
        }
        Application.logMessageReceived -= listen;
        return log.Length == 0 ? "탈 없음" : log.ToString();
    }

    static async Task Shot(string folder, string name)
    {
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
        await Task.Delay(200);
    }
}
