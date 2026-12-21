using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEditor;

var sb = new StringBuilder();
string[] dirs = Directory.GetDirectories("Assets/PaintedSpells/Spells").OrderBy(d => d).ToArray();
foreach (var d in dirs) {
    var png = Directory.GetFiles(d, "*_sheet.png").FirstOrDefault();
    if (png == null) { sb.AppendLine(d + " : no sheet"); continue; }
    png = png.Replace('\\','/');
    var all = AssetDatabase.LoadAllAssetsAtPath(png);
    var tex = all.OfType<Texture2D>().FirstOrDefault();
    var sp = all.OfType<Sprite>().OrderBy(s => s.name, StringComparer.Ordinal).ToArray();
    var imp = (TextureImporter)AssetImporter.GetAtPath(png);
    var b = sp.Length > 0 ? sp[0].bounds.size : Vector3.zero;
    sb.AppendLine(string.Format("{0,-22} tex={1}x{2} sprites={3} ppu={4} pivot={5} bounds={6:0.00}x{7:0.00} maxSize={8} readable={9}",
        Path.GetFileName(d), tex==null?0:tex.width, tex==null?0:tex.height, sp.Length,
        imp.spritePixelsPerUnit, sp.Length>0 ? sp[0].pivot.ToString("0") : "-", b.x, b.y,
        imp.maxTextureSize, imp.isReadable));
    if (sp.Length > 0) sb.AppendLine("    first=" + sp[0].name + "  last=" + sp[sp.Length-1].name + "  rectW=" + sp[0].rect.width);
}
sb.AppendLine("--- renderer3d ---");
sb.AppendLine(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/__Tmp3D/Renderer3D.asset") == null ? "MISSING" : "ok");
sb.AppendLine("char=" + (AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Characters/JeongpaSwordsman.png") == null ? "MISSING" : "ok"));
return sb.ToString();
