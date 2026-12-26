using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>커서를 올리면 이름이 뜬다. 눌러도 되는 것이 아니라 그저 무엇인지 알려 주는 자리에 붙인다.</summary>
    internal sealed class Tooltip : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private GameObject tip;
        private Text word;

        /// <summary>그 자리 아래에 뜬다.</summary>
        public static Tooltip Under(GameObject spot, string text)
        {
            var made = spot.AddComponent<Tooltip>();
            Image back = InkUi.Panel(spot.transform, "Tip", 0.94f, Cut.Slab);
            back.raycastTarget = false;
            made.tip = back.gameObject;
            made.word = InkUi.Label(back.transform, "Word", "", 23, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Place(made.word.gameObject, 0, 0, 1, 1);
            made.Say(text);
            made.tip.SetActive(false);
            return made;
        }

        public void Say(string text)
        {
            if (word.text == text && tip.activeSelf) return;
            word.text = text;
            int lines = text.Split('\n').Length;           // 여러 줄이면 첫 줄이 이름이고 나머지가 뜻이다
            word.alignment = lines > 1 ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            InkUi.Place(word.gameObject, 0, 0, 1, 1, lines > 1 ? 24 : 0);
            InkUi.Pin(tip, 0f, 0f, 0, -4, word.preferredWidth + 48f, lines > 1 ? lines * 34f + 22f : 46f, 0f, 1f);
        }

        public void OnPointerEnter(PointerEventData e)
        {
            tip.SetActive(word.text.Length > 0);
            if (!tip.activeSelf) return;
            // 말풍선이나 곳 이름이 겹쳐도 짚은 것의 뜻이 위에 온다
            Canvas over = tip.GetComponent<Canvas>();
            if (over == null) over = tip.AddComponent<Canvas>();
            over.overrideSorting = true;
            over.sortingOrder = tip.transform.parent.GetComponentInParent<Canvas>().rootCanvas.sortingOrder + 1;
        }

        public void OnPointerExit(PointerEventData e) => tip.SetActive(false);
        private void OnDisable() { if (tip != null) tip.SetActive(false); }
    }

    /// <summary>커서를 올린 동안 정해 둔 줄에 뜻풀이를 쓴다. 띄우지 않으므로 아무것도 가리지 않는다. 벗어나면 본디 글로 돌아간다.</summary>
    internal sealed class Caption : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        private Text line;
        private string word, idle;
        private Color ink, faint;

        public static void On(GameObject spot, Text line, string word, Color ink)
        {
            var made = spot.AddComponent<Caption>();
            made.line = line;
            made.word = word;
            made.idle = line.text;
            made.ink = ink;
            made.faint = line.color;
        }

        public void OnPointerEnter(PointerEventData e) { line.text = word; line.color = ink; }
        public void OnPointerExit(PointerEventData e) { if (line.text == word) { line.text = idle; line.color = faint; } }
    }
}
