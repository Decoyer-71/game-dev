using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Video;

/// <summary>영상이 실제로 도는가 — 에디터가 굳었는지(모두 0) 그 파일이 잘못됐는지(하나만 0) 가른다. Play 중에 부른다.</summary>
public static class VideoProbe
{
    public static async Task<string> Run(string names)
    {
        Application.runInBackground = true;
        var players = new List<VideoPlayer>();
        foreach (string name in names.Split(','))
        {
            var clip = Resources.Load<VideoClip>("Cutin/Schools/" + name);
            if (clip == null) { players.Add(null); continue; }
            var one = new GameObject("Probe " + name).AddComponent<VideoPlayer>();
            one.playOnAwake = false;
            one.clip = clip;
            one.renderMode = VideoRenderMode.RenderTexture;
            one.targetTexture = new RenderTexture(64, 36, 0);
            one.audioOutputMode = VideoAudioOutputMode.None;
            one.Prepare();
            players.Add(one);
        }
        await Task.Delay(1500);
        foreach (VideoPlayer one in players) if (one != null) one.Play();
        await Task.Delay(2500);
        var told = new StringBuilder();
        string[] list = names.Split(',');
        for (int i = 0; i < list.Length; i++)
        {
            VideoPlayer one = players[i];
            told.Append(list[i]).Append(one == null ? " 없음" : " 준비 " + one.isPrepared + " · 재생 " + one.isPlaying + " · " + one.time.ToString("0.00") + "초").Append(" | ");
            if (one != null) Object.Destroy(one.gameObject);
        }
        return told.ToString();
    }
}
