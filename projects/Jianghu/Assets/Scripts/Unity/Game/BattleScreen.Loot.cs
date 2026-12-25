using System.Collections;
using System.Collections.Generic;
using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>떨어진 장비가 오른쪽에서 하나씩 꽂힌다. 흔한 것은 가볍게, 전설부터는 화면이 울린다.</summary>
    internal sealed partial class BattleScreen
    {
        private const float CardTall = 92f, CardWide = 372f;

        private IEnumerator Drop(IReadOnlyList<GearItem> found)
        {
            // 귀한 것은 끝에 나온다
            var order = new List<GearItem>(found);
            order.Sort((a, b) => a.Grade.CompareTo(b.Grade));
            Transform result = Root.Find("Result");
            for (int i = 0; i < order.Count; i++)
            {
                GearItem item = order[i];
                bool grand = item.Grade >= GearGrade.Legendary;
                if (grand)
                {
                    Sound.Play("surge", 0.8f);
                    yield return Wait(0.45f);                   // 한 박자 멈췄다가 터진다
                }
                Color glow = GearView.Glow(item.Grade);
                RectTransform card = InkUi.Pin(InkUi.Panel(result, "Drop" + i, 0.96f, Jianghu.Unity.Game.Cut.Slab).gameObject, 0.5f, 0.5f, 0, 0, CardWide, CardTall);
                Shard tile = GearView.Tile(card, "Tile", item.Origin, item.Grade, 80f, null);
                InkUi.Pin(tile.gameObject, 0f, 0.5f, 10, 0, 80, 80, 0f, 0.5f);
                Text name = InkUi.Label(card, "Name", item.Title, 27, glow, TextAnchor.MiddleLeft, true).Outlined();
                name.horizontalOverflow = HorizontalWrapMode.Overflow;
                InkUi.Pin(name.gameObject, 0f, 0.5f, 106, 17, 240, 38, 0f, 0.5f);
                Text kind = InkUi.Label(card, "Kind", GearView.KindOf(item) + "   " + GearView.Words(item), 18, InkUi.Paper, TextAnchor.MiddleLeft);
                InkUi.Pin(kind.gameObject, 0f, 0.5f, 106, -18, 256, 30, 0f, 0.5f);
                kind.resizeTextForBestFit = true;
                kind.resizeTextMinSize = 13;
                kind.resizeTextMaxSize = 18;
                Image flash = InkUi.Fill(card, "Flash", Color.clear);
                InkUi.Place(flash.gameObject, 0, 0, 1, 1);

                Sound.Play(grand ? "finisher" : item.Grade == GearGrade.Rare ? "chest" : "pick", grand ? 0.9f : 0.7f, 1f + (int)item.Grade * 0.06f);
                if (grand)
                {
                    App.Stage.Shake(item.Grade == GearGrade.Mythic ? 0.16f : 0.10f);
                    hero.Actor.Flash(glow, 0.8f);
                }
                float y = 268f - i * (CardTall + 10f), seconds = grand ? 0.30f : 0.18f;
                for (float t = 0f; t < seconds; t += Tick.Step)
                {
                    float p = 1f - Mathf.Pow(1f - t / seconds, 3f);
                    card.anchoredPosition = new Vector2(Mathf.Lerp(720f, 346f, p), y);
                    card.localScale = Vector3.one * (grand ? Mathf.Lerp(1.35f, 1f, p) : 1f);
                    flash.color = new Color(glow.r, glow.g, glow.b, (1f - p) * 0.8f);
                    yield return null;
                }
                card.anchoredPosition = new Vector2(346f, y);
                card.localScale = Vector3.one;
                flash.color = Color.clear;
                yield return Wait(grand ? 0.5f : 0.12f);
            }
        }
    }
}
