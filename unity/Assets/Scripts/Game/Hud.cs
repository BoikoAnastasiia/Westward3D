using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using Westward.Rules;

namespace Westward
{
    [RequireComponent(typeof(UIDocument))]
    public class Hud : MonoBehaviour
    {
        public StyleSheet Sheet;
        VisualElement root, panel, dusk, news, fitting;
        Action<string> fit;
        readonly List<Icon> faces = new List<Icon>();
        Place anchor;
        Label day, help;
        readonly Dictionary<string, Label> stock = new Dictionary<string, Label>();
        readonly Dictionary<Person, (VisualElement card, Label left, VisualElement[] cells)> cards = new Dictionary<Person, (VisualElement, Label, VisualElement[])>();
        readonly Dictionary<Place, Label> labels = new Dictionary<Place, Label>();

        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
            { ["food"] = "Еда", ["meat"] = "Мясо", ["water"] = "Вода", ["wood"] = "Дерево", ["clay"] = "Глина", ["stone"] = "Камень", ["hide"] = "Шкуры", ["find"] = "Для дома" };

        static IEnumerable<(string icon, int n)> Parts(Goods g) =>
            new[] { ("food", g.food), ("water", g.water), ("wood", g.wood), ("clay", g.clay), ("stone", g.stone), ("hide", g.hide) };

        static Icon Picture(string item) => new Icon(item == "meat" ? "food" : item);

        static T Put<T>(VisualElement parent, T e, string classes) where T : VisualElement
        {
            foreach (var c in classes.Split(' ')) if (c != "") e.AddToClassList(c);
            parent.Add(e);
            return e;
        }

        static VisualElement Row(VisualElement parent, string classes) => Put(parent, new VisualElement(), "row " + classes);

        static Button Click(VisualElement parent, string text, string classes, Action act)
        {
            var b = Put(parent, new Button(act) { text = text }, "button " + classes);
            b.focusable = false;
            return b;
        }

        static void Untouchable(VisualElement e)
        {
            e.pickingMode = PickingMode.Ignore;
            foreach (var c in e.Children()) Untouchable(c);
        }

        public void Build(RanchDay ranch, List<Place> places, Action endDay, Action<float> turn, Action<Person> choose, Action<string> fit)
        {
            this.fit = fit;
            root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(Sheet);
            root.AddToClassList("root");
            // A draft: the font is taken from the system, nothing is copied into the project.
            var font = FontAsset.CreateFontAsset("PT Serif", "Bold") ?? FontAsset.CreateFontAsset("Georgia", "Bold");
            // All letters at once. Broken letters came from the advanced text generator, see .root in Ranch.uss.
            if (font) font.TryAddCharacters("АБВГДЕЁЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯабвгдеёжзийклмнопрстуфхцчшщъыьэюя0123456789 .,:;!?+−-–—%«»()/·×");
            if (font) root.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
            foreach (var p in places) labels[p] = Put(root, new Label(p.Title), "label");
            dusk = Put(root, new VisualElement(), "dusk");

            var strip = Put(root, new VisualElement(), "strip");
            day = Put(strip, new Label(), "day");
            foreach (var (icon, _) in Parts(new Goods()))
            {
                var one = Row(strip, "stock");
                one.Add(new Icon(icon));
                Put(one, new Label(Names[icon]), "stock-name");
                stock[icon] = Put(one, new Label(), "stock-number");
            }
            news = Put(root, new VisualElement(), "news");

            var team = Put(root, new VisualElement(), "team");
            foreach (var who in ranch.People)
            {
                var card = Put(team, new VisualElement(), who.IsOwner ? "card card-owner" : "card");
                card.name = "card-" + ranch.People.IndexOf(who);
                card.RegisterCallback<ClickEvent>(_ => choose(who));
                Face(card, who);
                var side = Put(card, new VisualElement(), "card-side");
                var row = Row(side, "card-top");
                Put(row, new Label(who.Name), "name");
                if (who.IsOwner) Put(row, new Icon("home"), "tiny");
                var left = Put(row, new Label(), "left");
                var bar = Put(side, new VisualElement(), "bar");
                var cells = new VisualElement[ranch.Numbers.HoursInDay];
                for (int i = 0; i < cells.Length; i++) cells[i] = Put(bar, new VisualElement(), "cell");
                cards[who] = (card, left, cells);
            }

            help = Put(root, new Label("Нажми на человека или на его карточку\nНажми ещё раз — камера подойдёт к нему, ещё раз — вернётся\nПотом на землю — он туда пойдёт, на дерево или забор — займётся делом\nПотяни мышкой за землю — двор повернётся\nКолесо приближает, WASD двигает\nПробел возвращает камеру"), "help");
            help.style.display = DisplayStyle.None;
            foreach (var e in new VisualElement[] { root, dusk, news, team, help }) e.pickingMode = PickingMode.Ignore;
            foreach (var l in labels.Values) l.pickingMode = PickingMode.Ignore;
            var corner = Put(root, new VisualElement(), "corner");
            corner.pickingMode = PickingMode.Ignore;
            Click(corner, "?", "small", () => help.style.display = help.resolvedStyle.display == DisplayStyle.None ? DisplayStyle.Flex : DisplayStyle.None);
            var l1 = Click(corner, "", "small", () => turn(45)); l1.Add(new Icon("left")); l1.name = "turn";
            Click(corner, "", "small", () => turn(-45)).Add(new Icon("right"));
            Click(corner, "Примерка", "end fit", () => fit("open")).name = "fit";
            Click(corner, "Завершить день", "end", endDay).name = "end";
            fitting = Put(root, new VisualElement(), "fitting"); fitting.style.display = DisplayStyle.None;
            panel = Put(root, new VisualElement(), "panel");
            panel.style.display = DisplayStyle.None;
        }

        Icon Face(VisualElement parent, Person who)
        {
            var icon = Put(parent, new Icon("man", who), "face"); faces.Add(icon);
            return icon;
        }

        /// <summary>A draft window: shows the upgrades of the clothes and new faces.</summary>
        public void ShowFitting(Person who)
        {
            fitting.Clear(); fitting.style.display = DisplayStyle.Flex;
            Put(fitting, new Label(who.IsOwner ? "Улучшения примеряют Эли и Том" : "Примерка: " + who.Name), "title");
            if (who.IsOwner) return;
            void Row(string id, string text, bool on) => Click(fitting, text, on ? "fit-row fit-on" : "fit-row", () => fit(id)).name = "fit-" + id;
            Row("tough", "Прочность: кожа и заклёпки", who.Outfit.Tough); Row("guard", "Пропитка: зелёная, с подтёками", who.Outfit.Guard); Row("pouch", "Подсумок: карманы и бутыльки", who.Outfit.Pouch); Row("face", "Другая внешность", false);
        }

        public void CloseFitting() => fitting.style.display = DisplayStyle.None;
        public void Hide() => root.style.display = DisplayStyle.None;

        public void Refresh(RanchDay r, Person chosen)
        {
            faces.RemoveAll(f => f.panel == null); foreach (var f in faces) f.MarkDirtyRepaint();
            day.text = "День " + r.Day;
            foreach (var (icon, n) in Parts(r.Stock))
            {
                stock[icon].text = n.ToString();
                stock[icon].EnableInClassList("low", (icon == "food" || icon == "water") && n < r.People.Count);
            }
            foreach (var (who, card) in cards)
            {
                card.card.EnableInClassList("card-chosen", who == chosen);
                card.left.text = who.Doing != null ? who.Doing.Name.Split(' ').Last().ToLower() : who.HoursLeft + " ч";
                for (int c = 0; c < card.cells.Length; c++) card.cells[c].EnableInClassList("used", c >= who.HoursLeft);
            }
        }

        /// <summary>A short line under the strip. It goes away by itself.</summary>
        VisualElement News(float seconds)
        {
            while (news.childCount > 3) news.RemoveAt(0);
            var line = Row(news, "line");
            line.schedule.Execute(() => line.AddToClassList("line-gone")).ExecuteLater((long)(seconds * 1000));
            line.schedule.Execute(line.RemoveFromHierarchy).ExecuteLater((long)(seconds * 1000) + 500);
            return line;
        }

        public void Say(string text) { var line = News(4); Put(line, new Label(text), ""); Untouchable(line); }

        public void Returned(Haul h)
        {
            var line = News(6);
            Put(line, new Label(h.Who.Name), "news-name");
            foreach (var (icon, n) in Parts(h.Goods).Where(x => x.n > 0)) { line.Add(new Icon(icon)); Put(line, new Label("+" + n), "news-number"); }
            if (h.Find != null) { line.Add(new Icon("find")); Put(line, new Label(h.Find.name), "news-find"); }
            Untouchable(line);
        }

        public void Gained(Person who, string item, int n)
        {
            var line = News(4);
            Put(line, new Label(who.Name), "news-name"); line.Add(new Icon(item)); Put(line, new Label("+" + n), "news-number");
            Untouchable(line);
        }

        public void DayDone(int number, NightReport n)
        {
            var line = News(5);
            Put(line, new Label($"День {number} завершён"), "news-name");
            line.Add(new Icon("food")); Put(line, new Label("−" + n.Food), "news-number");
            line.Add(new Icon("water")); Put(line, new Label("−" + n.Water), "news-number");
            string lack = n.HungryNight && n.ThirstyNight ? "еды и воды не хватило" : n.HungryNight ? "еды не хватило" : n.ThirstyNight ? "воды не хватило" : "";
            if (lack != "") Put(line, new Label(lack), "low");
            if (n.WellDone) Put(line, new Label("Колодец готов!"), "news-find");
            Untouchable(line);
        }

        public string NewsText => string.Join(" | ", news.Query<Label>().ToList().Select(l => l.text));

        public void Dusk(bool on) => dusk.EnableInClassList("dusk-on", on);

        public bool OverUi(Vector2 screen)
        {
            var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
            return root.panel.Pick(p) != null;
        }

        public void PlaceLabels(Camera cam, Place hot, bool near)
        {
            foreach (var (place, label) in labels)
            {
                var at = place.transform.position + Vector3.up * place.LabelHeight;
                bool seen = place != anchor && (place.Named && !near || place == hot) && cam.WorldToViewportPoint(at).z > 0;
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
            float top = p.y - h - 6;
            if (top < 48) top = p.y + 70;
            panel.style.left = Mathf.Clamp(p.x - w / 2, 10, screenW - w - 10);
            panel.style.top = Mathf.Clamp(top, 48, Mathf.Max(48, screenH - h - 70));
        }

        /// <summary>Where a button is, in mouse pixels. For the self-check.</summary>
        public Vector2 Spot(string name)
        {
            var c = root.Q<VisualElement>(name).worldBound.center * (Screen.width / root.worldBound.width);
            return new Vector2(c.x, Screen.height - c.y);
        }

        public void ClosePanel() { panel.style.display = DisplayStyle.None; anchor = null; }

        void OpenPanel(Place place, string title, string note)
        {
            if (anchor != place) panel.style.visibility = Visibility.Hidden;
            anchor = place;
            panel.Clear();
            panel.style.display = DisplayStyle.Flex;
            var row = Row(panel, "head");
            Put(row, new Label(title), "title");
            if (note != "") Put(row, new Label(note), "soft");
        }

        public void AskWho(RanchDay r, Place place, Action<Person, Job> send)
        {
            var job = r.JobOf(place.Job);
            OpenPanel(place, place.Title, job.Hours + " ч");
            var loot = Row(panel, "loot");
            foreach (var d in r.Chances(job))
            {
                var one = Put(loot, new VisualElement(), "drop");
                one.Add(Picture(d.item));
                Put(one, new Label(d.item == "find" ? Names[d.item] : $"{Names[d.item]} {d.count}"), "drop-name");
                if (d.percent < 100) Put(one, new Label(d.percent + "%"), "drop-chance");
            }
            var row = Row(panel, "men");
            foreach (var who in r.People)
            {
                var b = Click(row, "", r.Check(who, job) == Refusal.None ? "man" : "man faded", () => send(who, job));
                b.name = "go-" + r.People.IndexOf(who);
                Face(b, who);
                Put(b, new Label(who.Name), "man-name");
            }
        }

        void Needs(Goods have, Goods need)
        {
            var row = Row(panel, "loot");
            foreach (var ((icon, n), (_, own)) in Parts(need).Zip(Parts(have), (a, b) => (a, b)))
            {
                if (n == 0) continue;
                var one = Put(row, new VisualElement(), "drop");
                one.Add(new Icon(icon));
                Put(one, new Label($"{Mathf.Min(own, n)} из {n}"), own < n ? "drop-name low" : "drop-name");
            }
        }

        /// <summary>What the broken piece needs and who will do it.</summary>
        public void ShowFence(RanchDay r, Place place, string by, Func<Person, bool> free, Action<Person> mend)
        {
            if (by != null) { OpenPanel(place, place.Title, by + " сейчас починит"); return; }
            OpenPanel(place, place.Title, "часов не тратит");
            Needs(r.Stock, new Goods { wood = r.Numbers.FenceWood });
            Put(panel, new Label(r.CanMendFence ? "Кто починит?" : "Сначала сруби дерево у двора"), r.CanMendFence ? "ask" : "ask low");
            var row = Row(panel, "men");
            foreach (var who in r.People)
            {
                var b = Click(row, "", r.CanMendFence && free(who) ? "man" : "man faded", () => mend(who));
                b.name = "go-" + r.People.IndexOf(who); Face(b, who); Put(b, new Label(who.Name), "man-name");
            }
        }

        /// <summary>What the house needs. Boards and nails are not in the game yet, so this only shows the aim.</summary>
        public void ShowHome(RanchDay r, Place place)
        {
            var need = r.Numbers.HomeCost; OpenPanel(place, place.Title, $"починка {r.Numbers.HomeDays} дня");
            Needs(r.Stock, new Goods { wood = need.wood, clay = need.clay });
            Put(panel, new Label($"Ещё доски {need.board} и гвозди {need.nails}"), "ask");
            Put(panel, new Label("Досок и гвоздей в игре пока нет"), "ask low");
        }

        public void ShowWell(RanchDay r, Place place, Action dig)
        {
            if (r.WellBuilt) { OpenPanel(place, "Колодец", $"вода +{r.Numbers.WellPerDay} утром"); return; }
            if (r.WellGrowing) { OpenPanel(place, "Колодец", r.WellDaysLeft == 1 ? "готов завтра" : $"ещё {r.WellDaysLeft} дня"); return; }
            OpenPanel(place, "Колодец", $"{r.Numbers.WellDays} дня");
            Needs(r.Stock, r.Numbers.WellCost);
            Click(panel, "Построить", r.CanDigWell ? "do" : "do faded", dig).name = "build";
        }
    }
}
