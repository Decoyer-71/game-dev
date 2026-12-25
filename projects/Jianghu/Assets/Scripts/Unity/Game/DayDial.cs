using Jianghu.Core.Journey;
using UnityEngine;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>오른쪽 아래의 둥근 하늘. 땅을 비추는 빛과 같은 시계로 천천히 넘어가고, 곁에 며칠째 무슨 시인지 적힌다.</summary>
    internal sealed class DayDial : MonoBehaviour
    {
        private const float Size = 136f;

        private RawImage now, next;
        private Text day, hour;
        private Stage.WorldStage stage;

        public static DayDial Build(Transform parent, Stage.WorldStage stage)
        {
            GameObject go = InkUi.Group(parent, "Dial");
            InkUi.Pin(go, 1f, 0f, -14, 12, Size, Size, 1f, 0f).localScale = Vector3.one * 0.68f;
            var dial = go.AddComponent<DayDial>();
            dial.stage = stage;
            Image plate = InkUi.Panel(go.transform, "Plate", 0.9f, Cut.Blade);
            plate.raycastTarget = false;
            InkUi.Pin(plate.gameObject, 0f, 0f, 46, 18, 216, 84, 1f, 0f);
            dial.day = InkUi.Label(plate.transform, "Day", "", 28, InkUi.Paper, TextAnchor.MiddleRight, true);
            InkUi.Place(dial.day.gameObject, 0, 0.5f, 1, 1, 8, -4, 60, 6);
            dial.hour = InkUi.Label(plate.transform, "Hour", "", 23, InkUi.Gold, TextAnchor.MiddleRight, true);
            InkUi.Place(dial.hour.gameObject, 0, 0, 1, 0.5f, 8, 6, 60, -2);
            Texture2D sky = Resources.Load<Texture2D>("Ui/sky_times");
            dial.now = InkUi.Picture(go.transform, "Now", sky);
            dial.next = InkUi.Picture(go.transform, "Next", sky);
            InkUi.Place(dial.now.gameObject, 0, 0, 1, 1);
            InkUi.Place(dial.next.gameObject, 0, 0, 1, 1);
            dial.next.color = new Color(1f, 1f, 1f, 0f);
            return dial;
        }

        public void Show(JourneyState state)
        {
            day.text = state.Day + "일째";
            hour.text = state.HourName;
        }

        private void Update()
        {
            (DayPart from, DayPart to, double share) = DayCycle.At(stage.Sky);
            now.uvRect = new Rect((int)from * 0.25f, 0f, 0.25f, 1f);
            next.uvRect = new Rect((int)to * 0.25f, 0f, 0.25f, 1f);
            next.color = new Color(1f, 1f, 1f, (float)share);
        }
    }
}
