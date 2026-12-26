using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Jianghu.Unity.Game
{
    /// <summary>
    /// 소리의 크기를 고르는 판. 표지와 [Esc] 판에서 연다. 갈래마다 벤 먹 조각 열이 갈수록 커지고, 고른 데까지 빛깔이 든다.
    /// 누르거나 끌면 바로 들린다. 자판은 위아래로 갈래, 좌우로 크기, [Space] 로 끄고 켠다.
    /// </summary>
    internal sealed class SoundScreen : GameScreen
    {
        private static readonly string[] Names = { "전체", "배경음", "효과음", "목소리" };

        private readonly Text[] names = new Text[Names.Length];
        private readonly InkSteps[] steps = new InkSteps[Names.Length];
        private readonly Text[] switches = new Text[Names.Length];
        private int at;
        private bool done;

        private SoundScreen(GameApp app) : base(app, "Sounds")
        {
            InkUi.Place(InkUi.Fill(Root, "Dim", new Color(0.02f, 0.02f, 0.025f, 0.72f), true).gameObject, 0, 0, 1, 1);
            Image card = InkUi.Panel(Root, "Card", 0.98f, Cut.Slab);
            InkUi.Pin(card.gameObject, 0.5f, 0.5f, 0, 0, 900, 540);
            Text title = InkUi.Label(card.transform, "Title", "소리", 38, InkUi.Gold, TextAnchor.MiddleCenter, true);
            InkUi.Pin(title.gameObject, 0.5f, 1f, 0, -22, 400, 54, 0.5f, 1f);
            for (int i = 0; i < Names.Length; i++)
            {
                int row = i;
                float y = -122f - i * 82f;
                names[i] = InkUi.Label(card.transform, "Name" + i, Names[i], 28, InkUi.Paper, TextAnchor.MiddleLeft, true);
                InkUi.Pin(names[i].gameObject, 0f, 1f, 64, y, 130, 50, 0f, 0.5f);
                steps[i] = InkSteps.Make(card.transform, "Steps" + i, Loudness.Steps, step => { at = row; Choose(step); });
                InkUi.Pin(steps[i].gameObject, 0f, 1f, 200, y, 470, 64, 0f, 0.5f);
                Button flip = InkUi.Button(card.transform, "Switch" + i, "", 23, () => { at = row; Flip(); });
                flip.navigation = new Navigation { mode = Navigation.Mode.None };
                InkUi.Pin(flip.gameObject, 1f, 1f, -58, y, 130, 52, 1f, 0.5f);
                switches[i] = flip.GetComponentInChildren<Text>();
            }
            Button close = InkUi.Button(card.transform, "CloseSounds", "닫기", 26, () => done = true);
            close.navigation = new Navigation { mode = Navigation.Mode.None };
            InkUi.Pin(close.gameObject, 0.5f, 0f, 0, 28, 220, 64, 0.5f, 0f);
            InkUi.PinKey(close.transform, "esc", 24f, 1f, 1f, -8, 4, 1f, 0.5f);
            Show();
        }

        private void Show()
        {
            bool hushed = Loudness.IsOff(SoundPart.All);
            for (int i = 0; i < Names.Length; i++)
            {
                bool off = Loudness.IsOff((SoundPart)i);
                names[i].color = i == at ? InkUi.Gold : off || hushed ? InkUi.Faint : InkUi.Paper;
                steps[i].Show(Loudness.StepOf((SoundPart)i), off || hushed);
                switches[i].text = off ? "꺼짐" : "켜짐";
                switches[i].color = off ? InkUi.Faint : InkUi.Jade;
            }
        }

        private void Choose(int step)
        {
            var part = (SoundPart)at;
            if (step == Loudness.StepOf(part) && !Loudness.IsOff(part)) { Show(); return; }
            Loudness.Set(part, step);
            Show();
            Try();
        }

        private void Flip()
        {
            Loudness.Switch((SoundPart)at);
            Show();
            if (!Loudness.IsOff((SoundPart)at)) Try();
        }

        /// <summary>고친 갈래를 한 번 들려준다. 배경음은 이미 흐르고 있다.</summary>
        private void Try()
        {
            if (at == (int)SoundPart.Voice)
            {
                if (App.State == null || Sound.Voice(App.HeroSelf, "short") <= 0f) Sound.Voice("주인공", "short");
            }
            else if (at != (int)SoundPart.Music) Sound.Play("clang", 0.8f, 1f, 0f);
        }

        public static IEnumerator Open(GameApp app)
        {
            var screen = new SoundScreen(app);
            yield return null;
            while (!screen.done && !Press.Back() && !Press.Down(KeyCode.O))
            {
                EventSystem.current?.SetSelectedGameObject(null);          // 방금 누른 단추가 [Space] 를 가로채지 않게
                int move = Press.Step(), turn = (Press.Down(KeyCode.RightArrow) | Press.Down(KeyCode.D) ? 1 : 0) - (Press.Down(KeyCode.LeftArrow) | Press.Down(KeyCode.A) ? 1 : 0);
                if (move != 0)
                {
                    screen.at = (screen.at + move + Names.Length) % Names.Length;
                    Sound.Play("cursor", 0.6f);
                    screen.Show();
                }
                if (turn != 0) screen.Choose(Mathf.Clamp(Loudness.StepOf((SoundPart)screen.at) + turn, 0, Loudness.Steps));
                if (Press.Go()) screen.Flip();
                yield return null;
            }
            PlayerPrefs.Save();
            screen.Close();
        }
    }

    /// <summary>갈수록 커지는 벤 먹 조각들. 누르거나 끈 데까지 주인공의 빛깔이 든다. 맨 왼쪽 밖으로 끌면 하나도 남지 않는다.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class InkSteps : MaskableGraphic, IPointerDownHandler, IDragHandler
    {
        private const float Lean = 0.28f;

        private int count, filled;
        private bool faint;
        private System.Action<int> pick;

        public InkSteps() { useLegacyMeshGeneration = false; }

        public static InkSteps Make(Transform parent, string name, int count, System.Action<int> onPick)
        {
            var go = new GameObject(name, typeof(InkSteps));
            go.transform.SetParent(parent, false);
            var made = go.GetComponent<InkSteps>();
            made.count = count;
            made.pick = onPick;
            return made;
        }

        /// <param name="off">꺼 두었는가. 고른 자리는 남기고 빛깔만 뺀다.</param>
        public void Show(int step, bool off)
        {
            filled = step;
            faint = off;
            SetVerticesDirty();
        }

        public void OnPointerDown(PointerEventData e) => Read(e);
        public void OnDrag(PointerEventData e) => Read(e);

        private void Read(PointerEventData e)
        {
            Rect r = rectTransform.rect;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, e.pressEventCamera, out Vector2 spot)) return;
            float along = (spot.x - (spot.y - r.center.y) * Lean - r.xMin) / r.width * count;
            pick(along < 0.25f ? 0 : Mathf.Clamp(Mathf.CeilToInt(along), 1, count));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            float wide = r.width / count;
            for (int i = 0; i < count; i++)
            {
                bool on = i < filled;
                float tall = r.height * Mathf.Lerp(0.40f, 0.94f, i / (count - 1f));
                Color ink = !on ? new Color(0.19f, 0.18f, 0.19f) : faint ? new Color(0.42f, 0.41f, 0.40f) : i == filled - 1 ? InkUi.Gold : InkUi.Accent;
                if (on && !faint) Piece(mesh, r, i, wide, tall, new Color(0.96f, 0.95f, 0.92f), 3f, -3f);          // 뒤에 어긋나 비치는 종이
                Piece(mesh, r, i, wide, tall, ink, 0f, 0f);
            }
        }

        /// <summary>조각 하나. 네 귀퉁이가 저마다 조금씩 어긋나고 윗변은 한 번 꺾여 있다.</summary>
        private static void Piece(VertexHelper mesh, Rect r, int i, float wide, float tall, Color32 ink, float dx, float dy)
        {
            float Rough(int n) => ((i * 37 + n * 53) % 17 / 8f - 1f) * 2.6f;
            float left = r.xMin + i * wide + 4f, right = left + wide - 11f, low = r.center.y - r.height * 0.47f, high = low + tall;
            Vector3 P(float x, float y) => new Vector3(x + (y - r.center.y) * Lean + dx, y + dy);
            int at = mesh.currentVertCount;
            mesh.AddVert(P(left + Rough(0), low + Rough(1)), ink, Vector2.zero);
            mesh.AddVert(P(left + Rough(2), high + Rough(3)), ink, Vector2.zero);
            mesh.AddVert(P(Mathf.Lerp(left, right, 0.6f), high + 3f + Rough(4) * 0.5f), ink, Vector2.zero);
            mesh.AddVert(P(right + Rough(5), high - 2f + Rough(6)), ink, Vector2.zero);
            mesh.AddVert(P(right + Rough(7), low + Rough(8)), ink, Vector2.zero);
            for (int k = 1; k < 4; k++) mesh.AddTriangle(at, at + k, at + k + 1);
        }
    }
}
