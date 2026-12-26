using System.Collections.Generic;
using System.IO;
using Jianghu.Core.Journey;
using Jianghu.Core.Martial;
using Jianghu.Core.Martial.Morphemes;
using NUnit.Framework;

namespace Jianghu.Tests
{
    /// <summary>붓글씨로 찍히는 이름은 모든 글자가 붓글씨여야 한다. 그림에 없는 글자만 고딕으로 섞여 나온다(2026-12-26 사용자가 잡았다).</summary>
    public class BrushLetterTests
    {
        /// <summary>화면이 붓글씨로 찍는 정해진 말. 새로 찍을 때 여기에 더한다.</summary>
        private static readonly string[] Shouts = { "막힘", "잔영", "회피", "빗나감", "방어", "한 번 더", "허점", "허점 적중", "완벽 대응", "피해 감소", "대응 실패", "성공", "대성공", "비기" };

        [Test]
        public void 붓글씨로_찍히는_이름의_모든_글자가_그려져_있다()
        {
            string drawn = File.ReadAllText(Path.Combine(StoryContentTests.Resources(), "Ui", "brush_letters.txt"));
            StoryLibrary library = StoryContentTests.Load();
            var names = new List<string>(Shouts) { "공보" };          // 창안한 무공은 내공이 「공」, 경공이 「보」로 끝난다
            foreach (Morpheme letter in MorphemeDictionary.All) names.Add(letter.Korean.ToString());
            foreach (Morpheme letter in MorphemeDictionary.BackgroundWords) names.Add(letter.Korean.ToString());
            foreach (MartialArt art in MartialArtCatalog.All) names.Add(art.Name);
            foreach (MartialArt art in SecretArts.All) names.Add(art.Name);
            foreach (Protagonist hero in library.Heroes)
            {
                foreach (Outfit outfit in hero.Outfits) names.Add(outfit.Name);
                foreach (Trait trait in hero.Growth.EveryTrait) names.Add(trait.Name);
            }
            foreach (Companion mate in library.Companions)
            {
                names.Add(mate.Name);
                names.Add(mate.Secret.Name);
                foreach (Trait trait in mate.Growth.EveryTrait) names.Add(trait.Name);
            }
            foreach (CompanionWay way in library.Ways) if (way.Trait != null) names.Add(way.Trait.Name);

            var missing = new SortedDictionary<char, string>();
            foreach (string name in names)
                foreach (char letter in name)
                    if (letter != ' ' && drawn.IndexOf(letter) < 0 && !missing.ContainsKey(letter)) missing.Add(letter, name);
            var report = new List<string>();
            foreach (KeyValuePair<char, string> one in missing) report.Add(one.Key + " — " + one.Value);
            Assert.IsEmpty(report, "붓글씨에 없는 글자 " + string.Concat(missing.Keys) + "\n" + string.Join("\n", report));
        }
    }
}
