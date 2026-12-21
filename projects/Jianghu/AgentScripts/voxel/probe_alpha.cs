// 프레임별 실제 내용량을 잰다 — 텍스처가 non-readable 이라 GPU 블릿으로 긁는다
using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;

var sb = new StringBuilder();
string[] folders = { "02_EmberCrescent", "01_FrostBurst", "01_DharmaAvatar", "04_Burning" };
foreach (var folder in folders) {
    var png = Directory.GetFiles("Assets/PaintedSpells/Spells/" + folder, "*_sheet.png")[0].Replace('\\','/');
    var all = AssetDatabase.LoadAllAssetsAtPath(png);
    var tex = all.OfType<Texture2D>().First();
    var sp  = all.OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
    const int N = 64;
    var rt = RenderTexture.GetTemporary(N, N, 0, RenderTextureFormat.ARGB32);
    var rd = new Texture2D(N, N, TextureFormat.RGBA32, false);
    var line = new StringBuilder(folder + " (" + sp.Length + "): ");
    for (int i = 0; i < sp.Length; i++) {
        var r = sp[i].rect;
        var sc = new Vector2(r.width / tex.width, r.height / tex.height);
        var of = new Vector2(r.x / tex.width, r.y / tex.height);
        Graphics.Blit(tex, rt, sc, of);
        var prev = RenderTexture.active; RenderTexture.active = rt;
        rd.ReadPixels(new Rect(0,0,N,N), 0, 0); rd.Apply(); RenderTexture.active = prev;
        var px = rd.GetPixels32();
        int lit = px.Count(p => p.a > 8);
        line.Append(i + ":" + (lit * 100 / px.Length) + "% ");
        if (i % 12 == 11) { sb.AppendLine(line.ToString()); line = new StringBuilder("    "); }
    }
    sb.AppendLine(line.ToString());
    RenderTexture.ReleaseTemporary(rt); UnityEngine.Object.DestroyImmediate(rd);
    sb.AppendLine();
}
return sb.ToString();
