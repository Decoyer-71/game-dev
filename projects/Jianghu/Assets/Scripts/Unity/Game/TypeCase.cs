using Jianghu.Core.Martial.Morphemes;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>구결을 목활자로 다루는 자리들이 함께 쓰는 것. 활자 하나, 활자 한 벌이 들어갈 크기, 글자의 뜻풀이.</summary>
    internal static class TypeCase
    {
        /// <summary>누를 수 있는 활자. 고르면 먹이 묻는다.</summary>
        public static Button Block(Transform parent, string name, char hanja, bool inked, float x, float y, float size, UnityAction onClick, bool open = true)
        {
            RawImage block = Make(parent, name, hanja, inked, x, y, size);
            block.raycastTarget = true;
            var button = block.gameObject.AddComponent<TypeButton>();
            button.targetGraphic = block;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => Sound.Play("page", 0.8f));
            button.onClick.AddListener(onClick);
            button.interactable = open;
            return button;
        }

        /// <summary>활자 하나. 글자가 윗면의 한가운데에 앉게 옆면만큼 들어 올린다.</summary>
        public static RawImage Make(Transform parent, string name, char hanja, bool inked, float x, float y, float size)
        {
            RawImage block = Relics.Type(parent, name, hanja.ToString(), inked, Mathf.RoundToInt(size * 0.52f));
            InkUi.Pin(block.gameObject, 0f, 1f, x, y, size, size, 0f, 1f);
            InkUi.Place(block.transform.Find("Letter").gameObject, 0, 0, 1, 1, 0, size * 0.16f, 0, 0);
            return block;
        }

        /// <summary>한 벌이 칸에 다 들어가는 가장 큰 활자. <paramref name="read"/> 는 활자 아래 읽는 줄의 높이다.</summary>
        public static float SizeFor(int count, float width, float height, float gap, float read, out int columns)
        {
            for (float size = 100f; ; size -= 2f)
            {
                columns = Mathf.Max(1, Mathf.FloorToInt((width + gap) / (size + gap)));
                int rows = (count + columns - 1) / columns;
                if (rows * (size + read) <= height || size <= 36f) return size;
            }
        }

        public static string Tale(Morpheme letter) => letter.Korean + "   " + letter.Meaning + "   " + Jianghu.Core.Martial.Display.KoreanNames.Of(letter.Category);
    }

    /// <summary>활자 단추. 커서가 오면 살짝 들리고, 쓸 수 없으면 흐려진다.</summary>
    internal sealed class TypeButton : Button
    {
        private bool lit;

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (image == null && targetGraphic == null) return;
            bool on = state != SelectionState.Normal && state != SelectionState.Disabled;
            if (on && !lit && !instant) Sound.Play("cursor", 0.6f);
            lit = on;
            transform.localScale = Vector3.one * (state == SelectionState.Pressed ? 0.95f : on ? 1.07f : 1f);
            if (!TryGetComponent(out CanvasGroup veil)) veil = gameObject.AddComponent<CanvasGroup>();
            veil.alpha = state == SelectionState.Disabled ? 0.42f : 1f;
        }

        public override void OnDeselect(BaseEventData eventData)
        {
            base.OnDeselect(eventData);
            if (IsHighlighted()) DoStateTransition(SelectionState.Normal, false);
        }
    }
}
