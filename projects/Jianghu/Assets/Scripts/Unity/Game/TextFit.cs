using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>글이 제 칸을 벗어나지 않게 하는 손질.</summary>
    internal static class TextFit
    {
        /// <summary>한 줄로 쓰되, 칸보다 길면 그만큼 작게 쓴다.</summary>
        public static Text Fit(this Text text, float room, int least = 14)
        {
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            while (text.fontSize > least && text.preferredWidth > room) text.fontSize--;
            return text;
        }

        /// <summary>단추의 글을 단추 너비에 맞춘다.</summary>
        public static Button Fit(this Button button, float width)
        {
            button.transform.Find("Text").GetComponent<Text>().Fit(width - 30f);
            return button;
        }
    }
}
