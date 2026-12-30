using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Westward.Rules;

namespace Westward
{
    [RequireComponent(typeof(UIDocument))]
    public class Hud : MonoBehaviour
    {
        public StyleSheet Sheet;
        VisualElement root, panel, night, turnLeft;
        Place anchor;
        Label day, food, water, wood, clay, stone, message, nightText;
        readonly List<(Label left, Label doing, VisualElement[] cells)> cards = new List<(Label, Label, VisualElement[])>();
        readonly Dictionary<Place, Label> labels = new Dictionary<Place, Label>();

        public static string Hours(int n)
        {
            int t = n % 10, h = n % 100;
            return n + (t == 1 && h != 11 ? " час" : t > 1 && t < 5 && (h < 11 || h > 14) ? " часа" : " часов");
        }

        static T Put<T>(VisualElement parent, T e, string classes) where T : VisualElement
        {
            foreach (var c in classes.Split(' ')) if (c != "") e.AddToClassList(c);
            parent.Add(e);
            return e;
        }

        static Button Click(VisualElement parent, string text, string classes, Action act)
        {
            var b = Put(parent, new Button(act) { text = text }, "button " + classes);
            b.focusable = false;
            return b;
        }

        public void Build(RanchDay ranch, List<Place> places, Action endDay, Action<float> turn)
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(Sheet);
            root.AddToClassList("root");
            root.pickingMode = PickingMode.Ignore;
            foreach (var p in places)
            {
                labels[p] = Put(root, new Label(p.Title), "label");
                labels[p].pickingMode = PickingMode.Ignore;
            }
            var top = Put(root, new VisualElement(), "paper top");
            day = Put(top, new Label(), "day");
            Label Stock(string icon) { top.Add(new Icon(icon)); return Put(top, new Label(), "stock"); }
            food = Stock("food"); water = Stock("water"); wood = Stock("wood"); clay = Stock("clay"); stone = Stock("stone");
            message = Put(root, new Label(), "paper message");
            message.pickingMode = PickingMode.Ignore;
            Put(root, new Label("Потяни мышкой, чтобы повернуть двор. Колесо приближает, WASD двигает, пробел возвращает."), "help").pickingMode = PickingMode.Ignore;
            var bottom = Put(root, new VisualElement(), "bottom");
            bottom.pickingMode = PickingMode.Ignore;
            foreach (var who in ranch.People)
            {
                var card = Put(bottom, new VisualElement(), "paper card");
                var row = Put(card, new VisualElement(), "row");
                Put(row, new Label(who.Name), "name");
                var left = Put(row, new Label(), "soft");
                var bar = Put(card, new VisualElement(), "bar");
                var cells = new VisualElement[ranch.Numbers.HoursInDay];
                for (int i = 0; i < cells.Length; i++) cells[i] = Put(bar, new VisualElement(), "cell");
                cards.Add((left, Put(card, new Label(), "soft"), cells));
            }
            Click(bottom, "Завершить день", "end", endDay);
            var turns = Put(root, new VisualElement(), "turns");
            turns.pickingMode = PickingMode.Ignore;
            turnLeft = Click(turns, "", "quiet turn", () => turn(45)); turnLeft.Add(new Icon("left"));
            Click(turns, "", "quiet turn", () => turn(-45)).Add(new Icon("right"));
            panel = Put(root, new VisualElement(), "paper panel");
            panel.style.display = DisplayStyle.None;
            night = Put(root, new VisualElement(), "night");
            night.pickingMode = PickingMode.Ignore;
            nightText = Put(night, new Label(), "night-text");
        }

        public void Refresh(RanchDay r)
        {
            day.text = "День " + r.Day;
            food.text = "Еда " + r.Stock.food;
            food.EnableInClassList("low", r.Stock.food < r.People.Count);
            water.text = "Вода " + r.Stock.water;
            water.EnableInClassList("low", r.Stock.water < r.People.Count);
            wood.text = "Дерево " + r.Stock.wood; clay.text = "Глина " + r.Stock.clay; stone.text = "Камень " + r.Stock.stone;
            for (int i = 0; i < cards.Count; i++)
            {
                var who = r.People[i];
                cards[i].left.text = "осталось " + Hours(who.HoursLeft);
                cards[i].doing.text = who.Doing == null ? "Свободен" : who.Doing.Name;
                for (int c = 0; c < cards[i].cells.Length; c++) cards[i].cells[c].EnableInClassList("used", c >= who.HoursLeft);
            }
        }

        public void Say(string text) => message.text = text;

        public bool OverUi(Vector2 screen)
        {
            var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
            return root.panel.Pick(p) != null;
        }

        public void PlaceLabels(Camera cam, Place hot)
        {
            foreach (var (place, label) in labels)
            {
                var at = place.transform.position + Vector3.up * place.LabelHeight;
                bool seen = cam.WorldToViewportPoint(at).z > 0 && place != anchor;
                label.style.display = seen ? DisplayStyle.Flex : DisplayStyle.None;
                if (!seen) continue;
                var p = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, at, cam);
                label.style.left = p.x; label.style.top = p.y;
                label.text = place.Title;
                label.EnableInClassList("label-hot", place == hot);
            }
            if (anchor) PlacePanel(cam);
        }

        /// <summary>The window hangs over its place and never leaves the screen.</summary>
        void PlacePanel(Camera cam)
        {
            var p = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, anchor.transform.position + Vector3.up * anchor.LabelHeight, cam);
            float w = panel.layout.width, h = panel.layout.height, screenW = root.layout.width, screenH = root.layout.height;
            bool ready = w > 0 && h > 0;
            panel.style.visibility = ready ? Visibility.Visible : Visibility.Hidden;
            if (!ready) return;
            float top = p.y - h - 10;
            if (top < 150) top = p.y + 70;
            panel.style.left = Mathf.Clamp(p.x - w / 2, 20, screenW - w - 20);
            panel.style.top = Mathf.Clamp(top, 20, Mathf.Max(20, screenH - h - 190));
        }

        /// <summary>Where a button is, in mouse pixels. For the self-check.</summary>
        public Vector2 ButtonSpot(string startsWith)
        {
            var b = root.Query<Button>().Where(x => x.text.StartsWith(startsWith)).First();
            var c = b.worldBound.center * (Screen.width / root.worldBound.width);
            return new Vector2(c.x, Screen.height - c.y);
        }

        public Vector2 TurnSpot
        {
            get { var c = turnLeft.worldBound.center * (Screen.width / root.worldBound.width); return new Vector2(c.x, Screen.height - c.y); }
        }

        public void ClosePanel() { panel.style.display = DisplayStyle.None; anchor = null; }

        void OpenPanel(Place place, string title, string hint, Action close)
        {
            if (anchor != place) panel.style.visibility = Visibility.Hidden;
            anchor = place;
            panel.Clear();
            panel.style.display = DisplayStyle.Flex;
            var row = Put(panel, new VisualElement(), "row");
            Put(row, new Label(title), "title");
            Click(row, "X", "quiet close", close);
            if (hint != "") Put(panel, new Label(hint), "soft");
        }

        static string Loot(Goods g)
        {
            var s = new List<string>();
            if (g.food > 0) s.Add("еда +" + g.food);
            if (g.water > 0) s.Add("вода +" + g.water);
            if (g.wood > 0) s.Add("дерево +" + g.wood);
            if (g.clay > 0) s.Add("глина +" + g.clay);
            if (g.stone > 0) s.Add("камень +" + g.stone);
            return string.Join(", ", s);
        }

        public static string LootText(Goods g) => Loot(g);

        static (string icon, string name, int much) Main(Goods g) =>
            g.food > 0 ? ("food", "Еда", g.food) : g.water > 0 ? ("water", "Вода", g.water) : g.wood > 0 ? ("wood", "Дерево", g.wood)
            : g.clay > 0 ? ("clay", "Глина", g.clay) : ("stone", "Камень", g.stone);

        public void AskWho(RanchDay r, Place place, Action<Person, Job> send, Action close)
        {
            OpenPanel(place, place.Title, "", close);
            foreach (var id in place.Jobs)
            {
                var job = r.JobOf(id);
                var line = Put(panel, new VisualElement(), "goods");
                line.Add(new Icon(Main(job.OwnerBrings).icon));
                Put(line, new Label(Main(job.OwnerBrings).name), "group");
                var men = Put(panel, new VisualElement(), "men");
                foreach (var who in r.People)
                {
                    var no = r.Check(who, job);
                    string why = no == Refusal.Busy ? "занят" : no == Refusal.NoHours ? "не успеет"
                        : $"+{Main(job.Brings(who)).much} за {Hours(job.Hours(who))}";
                    Click(men, $"{who.Name}\n<size=14>{why}</size>", no == Refusal.None ? "man" : "man quiet faded", () => send(who, job));
                }
            }
        }

        public void ShowWell(RanchDay r, Place place, Action dig, Action close)
        {
            var c = r.Numbers.WellCost;
            if (r.WellBuilt) { OpenPanel(place, "Колодец", $"Вода +{r.Numbers.WellPerDay} каждое утро", close); return; }
            if (r.WellGrowing) { OpenPanel(place, "Строим колодец", r.WellDaysLeft == 1 ? "Готов завтра утром" : $"Осталось дней: {r.WellDaysLeft}", close); return; }
            OpenPanel(place, "Колодец", $"Вода +{r.Numbers.WellPerDay} каждое утро. Строим {r.Numbers.WellDays} дня.", close);
            var row = Put(panel, new VisualElement(), "goods needs");
            void Need(string icon, int have, int need)
            {
                row.Add(new Icon(icon));
                Put(row, new Label($"{Mathf.Min(have, need)} из {need}"), have < need ? "stock low" : "stock");
            }
            Need("stone", r.Stock.stone, c.stone); Need("wood", r.Stock.wood, c.wood); Need("clay", r.Stock.clay, c.clay);
            Click(panel, r.CanDigWell ? "Построить" : "Не хватает материалов", r.CanDigWell ? "choice" : "choice quiet faded", dig);
        }

        public void Night(bool on, string text)
        {
            if (on) nightText.text = text;
            night.EnableInClassList("night-on", on);
            night.pickingMode = on ? PickingMode.Position : PickingMode.Ignore;
        }
    }
}
