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
        VisualElement root, panel, night;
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

        public void Build(RanchDay ranch, List<Place> places, Action endDay)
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
            food = Put(top, new Label(), "stock"); water = Put(top, new Label(), "stock"); wood = Put(top, new Label(), "stock");
            clay = Put(top, new Label(), "stock"); stone = Put(top, new Label(), "stock");
            message = Put(root, new Label(), "paper message");
            message.pickingMode = PickingMode.Ignore;
            Put(root, new Label("Q и E поворачивают, колесо приближает, WASD двигает, пробел возвращает камеру"), "help").pickingMode = PickingMode.Ignore;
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
            water.text = $"Вода {r.Stock.water} из {r.Numbers.WaterRoom}";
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
                bool seen = cam.WorldToViewportPoint(at).z > 0;
                label.style.display = seen ? DisplayStyle.Flex : DisplayStyle.None;
                if (!seen) continue;
                var p = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, at, cam);
                label.style.left = p.x; label.style.top = p.y;
                label.text = place.Title;
                label.EnableInClassList("label-hot", place == hot);
            }
        }

        /// <summary>Where a button is, in mouse pixels. For the self-check.</summary>
        public Vector2 ButtonSpot(string startsWith)
        {
            var b = root.Query<Button>().Where(x => x.text.StartsWith(startsWith)).First();
            var c = b.worldBound.center * (Screen.width / root.worldBound.width);
            return new Vector2(c.x, Screen.height - c.y);
        }

        public void ClosePanel() => panel.style.display = DisplayStyle.None;

        void OpenPanel(string title, string hint, Action close)
        {
            panel.Clear();
            panel.style.display = DisplayStyle.Flex;
            var row = Put(panel, new VisualElement(), "row");
            Put(row, new Label(title), "title");
            Click(row, "X", "quiet close", close);
            Put(panel, new Label(hint), "soft");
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

        public void AskWho(RanchDay r, Place place, Action<Person, Job> send, Action close)
        {
            OpenPanel(place.Title, place.Hint, close);
            foreach (var id in place.Jobs)
            {
                var job = r.JobOf(id);
                Put(panel, new Label(job.Name + ". Кто пойдёт?"), "group");
                foreach (var who in r.People)
                {
                    var no = r.Check(who, job);
                    string why = no == Refusal.Busy ? "ещё занят" : no == Refusal.BarrelsFull ? "бочки полные"
                        : no == Refusal.NoHours ? $"не успеет, нужно {Hours(job.Hours(who))}" : $"{Hours(job.Hours(who))}, {Loot(job.Brings(who))}";
                    Click(panel, $"{who.Name}: {why}", no == Refusal.None ? "choice" : "choice quiet", () => send(who, job));
                }
            }
        }

        public void ShowWell(RanchDay r, Action dig, Action close)
        {
            var c = r.Numbers.WellCost;
            if (r.WellBuilt) { OpenPanel("Колодец", $"Каждое утро даёт {r.Numbers.WellPerDay} воды. За водой можно не ходить.", close); return; }
            if (r.WellGrowing) { OpenPanel("Копаем колодец", r.WellDaysLeft == 1 ? "Будет готов завтра утром." : $"Осталось дней: {r.WellDaysLeft}.", close); return; }
            OpenPanel("Построить колодец", $"Каждое утро будет {r.Numbers.WellPerDay} воды без походов к роднику. Копать {r.Numbers.WellDays} дня.", close);
            void Need(string name, int have, int need, string where)
            {
                var row = Put(panel, new VisualElement(), "row choice");
                Put(row, new Label($"{name} ({where})"), "");
                Put(row, new Label($"{have} из {need}"), have < need ? "low" : "");
            }
            Need("Камень", r.Stock.stone, c.stone, "холмы"); Need("Дерево", r.Stock.wood, c.wood, "лес"); Need("Глина", r.Stock.clay, c.clay, "ручей");
            Click(panel, "Построить", r.CanDigWell ? "choice" : "choice quiet", dig);
        }

        public void Info(Place p, Action close) => OpenPanel(p.Title, p.Hint, close);

        public void Night(bool on, string text)
        {
            if (on) nightText.text = text;
            night.EnableInClassList("night-on", on);
            night.pickingMode = on ? PickingMode.Position : PickingMode.Ignore;
        }
    }
}
