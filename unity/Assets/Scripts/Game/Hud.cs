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
        Label day, help, money;
        VisualElement team; Action<Person> choose;
        readonly List<VisualElement> onlyAtHome = new List<VisualElement>(); Button back; bool inTown;
        readonly Dictionary<string, Label> stock = new Dictionary<string, Label>();
        readonly Dictionary<Person, (VisualElement card, Label left, VisualElement[] cells)> cards = new Dictionary<Person, (VisualElement, Label, VisualElement[])>();
        readonly Dictionary<Place, Label> labels = new Dictionary<Place, Label>();

        static readonly Dictionary<string, string> Names = new Dictionary<string, string>
            { ["food"] = "Food", ["meat"] = "Meat", ["water"] = "Water", ["wood"] = "Wood", ["board"] = "Planks", ["nails"] = "Nails", ["clay"] = "Clay", ["stone"] = "Stone", ["hide"] = "Hides", ["find"] = "Decoration", ["yarrow"] = "Yarrow", ["herbs"] = "Mint", ["jimsonweed"] = "Jimsonweed", ["dust"] = "Gold dust", ["nugget"] = "Gold nugget" };

        static IEnumerable<(string icon, int n)> Parts(Goods g) =>
            new[] { ("food", g.food), ("water", g.water), ("wood", g.wood), ("board", g.board), ("nails", g.nails), ("clay", g.clay), ("stone", g.stone), ("hide", g.hide), ("yarrow", g.yarrow), ("herbs", g.herbs), ("jimsonweed", g.jimsonweed), ("dust", g.dust), ("nugget", g.nugget) };

        static Icon Picture(string item) => new Icon(item);

        static FontAsset poster; static readonly HashSet<string> Posters = new HashSet<string> { "title", "day", "name", "end", "tab", "go", "label", "stock-number", "deal-name", "guest-name", "cook-name", "cook-sum", "cook-every" };

        static T Put<T>(VisualElement parent, T e, string classes) where T : VisualElement
        {
            if (poster) foreach (var c in classes.Split(' ')) if (Posters.Contains(c)) { e.style.unityFontDefinition = FontDefinition.FromSDFFont(poster); break; }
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

        public void Build(RanchDay ranch, List<Place> places, Action home, Action endDay, Action<float> turn, Action<Person> choose, Action<string> fit, Action showAll, Action plan, Action kitchen, Action<Place> go)
        {
            this.fit = fit; this.go = go;
            root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(Sheet);
            root.AddToClassList("root");
            // A draft: the font is taken from the system, nothing is copied into the project.
            var font = FontAsset.CreateFontAsset("PT Serif", "Bold") ?? FontAsset.CreateFontAsset("Georgia", "Bold");
            // All letters at once. Broken letters came from the advanced text generator, see .root in Ranch.uss.
            if (font) font.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?+−-–—%“”‘’'\"()/·×$&");
            if (font) root.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
            // The names of windows, the buttons and the day are in a heavy Clarendon, the letters of old posters.
            poster = FontAsset.CreateFontAsset("Superclarendon", "Bold") ?? FontAsset.CreateFontAsset("Rockwell", "Bold");
            if (poster) poster.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 .,:;!?+−-–—%“”‘’'\"()/·×$&");
            under = Put(root, new VisualElement(), "under"); under.pickingMode = PickingMode.Ignore; foreach (var p in places) labels[p] = Put(under, new Label(p.Title), "label");
            dusk = Put(root, new VisualElement(), "dusk");

            var strip = Put(root, new VisualElement(), "strip");
            day = Put(strip, new Label(), "day");
            foreach (var (icon, _) in Parts(new Goods()))
            {
                if (icon == "dust" || icon == "nugget") continue; // gold is counted in the bank
                var one = Row(strip, "stock");
                one.Add(new Icon(icon));
                Put(one, new Label(Names[icon]), "stock-name");
                stock[icon] = Put(one, new Label(), "stock-number"); one.name = "stock-" + icon; if (icon == "food") { one.AddToClassList("stock-press"); one.RegisterCallback<ClickEvent>(_ => kitchen()); }
            }
            var purse = Row(strip, "purse"); purse.Add(new Icon("money")); money = Put(purse, new Label(), "stock-number"); purse.name = "stock-money";
            news = Put(root, new VisualElement(), "news");

            team = Put(root, new VisualElement(), "team"); this.choose = choose; Team(ranch);
            help = Put(root, new Label("Drag the ground or press WASD: the camera flies over the yard\nDrag with the right button or press Q and E: the yard turns\nThe wheel zooms, space brings the camera back\nHold Option: everything you can use lights up\nF: the colours of an old film, on and off\n\nClick a person, then the ground: they walk there\nDouble-click the ground: they run\nClick the person again: the camera comes closer"), "help");
            help.style.display = DisplayStyle.None;
            foreach (var e in new VisualElement[] { root, dusk, news, team, help }) e.pickingMode = PickingMode.Ignore;
            foreach (var l in labels.Values) l.pickingMode = PickingMode.Ignore;
            var corner = Put(root, new VisualElement(), "corner");
            corner.pickingMode = PickingMode.Ignore;
            Click(corner, "?", "small", () => help.style.display = help.resolvedStyle.display == DisplayStyle.None ? DisplayStyle.Flex : DisplayStyle.None);
            Click(corner, "", "small", showAll).Add(new Icon("eye"));
            var l1 = Click(corner, "", "small", () => turn(45)); l1.Add(new Icon("left")); l1.name = "turn";
            Click(corner, "", "small", () => turn(-45)).Add(new Icon("right"));
            foreach (var (text, name, classes, act) in new (string, string, string, Action)[] { ("Plan", "plan", "end fit", plan), ("Try on", "fit", "end fit", () => fit("open")), ("End day", "end", "end", endDay) }) { var b = Click(corner, text, classes, act); b.name = name; onlyAtHome.Add(b); }
            onlyAtHome.Add(team); back = Click(corner, "To the ranch", "end", home); back.name = "back"; back.style.display = DisplayStyle.None;
            fitting = Put(root, new VisualElement(), "fitting"); fitting.style.display = DisplayStyle.None;
            map = Put(root, new VisualElement(), "map"); map.style.display = DisplayStyle.None; mapName = Put(root, new Label(), "map-name"); mapName.pickingMode = PickingMode.Ignore; mapName.style.display = DisplayStyle.None;
            panel = Put(root, new VisualElement(), "panel");
            panel.style.display = DisplayStyle.None;
        }

        /// <summary>The cards of our people. Drawn anew when somebody comes or leaves.</summary>
        public void Team(RanchDay ranch)
        {
            team.Clear(); cards.Clear();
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
            Put(fitting, new Label(who.IsOwner ? "Only Eli and Tom try upgrades on" : "Try on: " + who.Name), "title");
            if (who.IsOwner) return;
            void Row(string id, string text, bool on) => Click(fitting, text, on ? "fit-row fit-on" : "fit-row", () => fit(id)).name = "fit-" + id;
            Row("tough", "Toughness: leather and rivets", who.Outfit.Tough); Row("guard", "Soaking: green, with streaks", who.Outfit.Guard); Row("pouch", "Pouch: pockets and vials", who.Outfit.Pouch); Row("face", "Another look", false);
        }

        public void CloseFitting() => fitting.style.display = DisplayStyle.None;
        /// <summary>In the town only the goods, the money and the way back are left.</summary>
        VisualElement map, under; Label mapName; Action<Place> go; readonly Dictionary<Place, Button> chips1 = new Dictionary<Place, Button>(); HashSet<string> fresh = new HashSet<string>();
        /// <summary>The place under the mouse in the list of shops, it is lit in the town as well.</summary>
        public Place Pointed { get; private set; }
        static readonly Dictionary<string, string> Signs = new Dictionary<string, string> { { "market", "pumpkin" }, { "grocery", "canned_beans" }, { "smith", "nails" }, { "mason", "brick" }, { "carpenter", "board" }, { "guns", "revolver" }, { "tanner", "leather" }, { "chemist", "medkit" }, { "saloon", "whiskey" }, { "bank", "money" }, { "furniture", "quilt" }, { "books", "book" }, { "church", "candles" } };
        /// <summary>The list of shops at the left edge: a press flies to the shop. A shop that has just opened shines here and in the town until the player comes in.</summary>
        public void Shops(List<Place> shops, HashSet<string> fresh)
        {
            this.fresh = fresh; foreach (var old in new List<Place>(labels.Keys)) if (!old || old.Shop != null && !shops.Contains(old)) { labels[old].RemoveFromHierarchy(); labels.Remove(old); }
            map.Clear(); chips1.Clear(); Pointed = null; mapName.style.display = DisplayStyle.None;
            foreach (var p in shops)
            {
                if (!labels.ContainsKey(p)) { var l = labels[p] = Put(under, new Label(p.Title), "label"); l.pickingMode = PickingMode.Ignore; }
                var place = p; var b = chips1[p] = Click(map, "", "map-one", () => go(place)); b.name = "to-" + p.Shop.id; b.Add(new Icon(Signs.TryGetValue(p.Shop.id, out var sign) ? sign : "home"));
                if (fresh.Contains(p.Shop.id)) { b.AddToClassList("map-new"); var dot = Put(b, new Label("New"), "map-dot"); dot.pickingMode = PickingMode.Ignore; }
                b.RegisterCallback<PointerEnterEvent>(_ => { Pointed = place; mapName.text = place.Title; mapName.style.top = b.worldBound.center.y; mapName.style.display = DisplayStyle.Flex; });
                b.RegisterCallback<PointerLeaveEvent>(_ => { if (Pointed == place) { Pointed = null; mapName.style.display = DisplayStyle.None; } });
            }
        }

        public void Visit(bool town) { inTown = town; map.style.display = town ? DisplayStyle.Flex : DisplayStyle.None; news.EnableInClassList("news-town", town); Pointed = null; mapName.style.display = DisplayStyle.None; foreach (var e in onlyAtHome) e.style.display = town ? DisplayStyle.None : DisplayStyle.Flex; back.style.display = town ? DisplayStyle.Flex : DisplayStyle.None; }
        static string Money(int cents) => $"${cents / 100}.{cents % 100:00}";

        public void Hide() => root.style.display = DisplayStyle.None; public void Show() => root.style.display = DisplayStyle.Flex;

        public void Refresh(RanchDay r, Person chosen)
        {
            faces.RemoveAll(f => f.panel == null); foreach (var f in faces) f.Fresh();
            day.text = "Day " + r.Day; money.text = Money(r.Cents);
            foreach (var (icon, n) in Parts(r.Stock))
            {
                if (!stock.ContainsKey(icon)) continue;
                stock[icon].text = n.ToString();
                // Herbs take their place in the strip when the first bunch is picked.
                if (icon == "yarrow" || icon == "herbs" || icon == "jimsonweed") stock[icon].parent.style.display = n > 0 ? DisplayStyle.Flex : DisplayStyle.None;
                stock[icon].EnableInClassList("low", (icon == "food" || icon == "water") && n < r.People.Count);
            }
            foreach (var (who, card) in cards)
            {
                card.card.EnableInClassList("card-chosen", who == chosen);
                card.left.text = who.Doing != null ? who.Doing.Name.Split(' ').Last().ToLower() : who.HoursLeft + " h";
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
            Put(line, new Label($"Day {number} is over"), "news-name");
            line.Add(new Icon("food")); Put(line, new Label("−" + n.Food), "news-number");
            line.Add(new Icon("water")); Put(line, new Label("−" + n.Water), "news-number");
            string lack = n.HungryNight && n.ThirstyNight ? "not enough food and water" : n.HungryNight ? "not enough food" : n.ThirstyNight ? "not enough water" : "";
            if (lack != "") Put(line, new Label(lack), "low");
            foreach (var (ware, many) in n.Cooked) { line.Add(Picture(ware.item)); Put(line, new Label("−" + many), "news-number"); }
            if (n.WellDone) Put(line, new Label("The well is ready!"), "news-find");
            Untouchable(line);
        }

        public string NewsText => string.Join(" | ", news.Query<Label>().ToList().Select(l => l.text));

        public void Dusk(bool on) => dusk.EnableInClassList("dusk-on", on);

        public bool OverUi(Vector2 screen)
        {
            var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(screen.x, Screen.height - screen.y));
            return root.panel.Pick(p) != null;
        }

        readonly List<(Vector3 at, Label label)> planned = new List<(Vector3, Label)>();
        Label legend;

        /// <summary>Names of the future buildings over their frames. Nothing takes them away.</summary>
        public void ShowPlan(List<(Vector3 at, string name, bool free)> all)
        {
            foreach (var (_, label) in planned) label.RemoveFromHierarchy(); planned.Clear(); legend?.RemoveFromHierarchy(); legend = null;
            if (all == null) return;
            foreach (var (at, name, free) in all) { var l = new Label(name); root.Insert(0, l); foreach (var c in new[] { "label", free ? "label-plan" : "label-plan-busy" }) l.AddToClassList(c); l.pickingMode = PickingMode.Ignore; planned.Add((at, l)); }
            legend = Put(root, new Label("Green: the place is good, the trees here will be cut. Orange: the creek or a rock is in the way"), "legend"); legend.pickingMode = PickingMode.Ignore;
        }

        public void PlaceLabels(Camera cam, Place hot, bool near)
        {
            foreach (var (at, label) in planned) { var q = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, at, cam); label.style.left = q.x; label.style.top = q.y; }
            if (planned.Count > 0) near = true;
            foreach (var (p1, chip) in chips1) chip.EnableInClassList("map-on", p1 == anchor || p1 == hot);
            foreach (var (place, label) in labels)
            {
                bool young = place.Shop != null && fresh.Contains(place.Shop.id);
                var at = place.Centre + Vector3.up * place.LabelHeight;
                bool seen = place != anchor && place.Shop != null == inTown && (place.Named && !near && !inTown || place == hot || young) && cam.WorldToViewportPoint(at).z > 0;
                label.style.display = seen ? DisplayStyle.Flex : DisplayStyle.None;
                if (!seen) continue;
                var p = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, at, cam);
                label.style.left = p.x; label.style.top = p.y;
                label.text = young ? "New: " + place.Title : place.Title;
                label.EnableInClassList("label-hot", place == hot || young);
            }
            if (anchor) PlacePanel(cam);
            else if (cooking && panel.layout.width > 0) { panel.style.visibility = Visibility.Visible; panel.style.left = Mathf.Max(10, (root.layout.width - panel.layout.width) / 2); panel.style.top = 54; }
        }

        /// <summary>The window hangs over its place and never leaves the screen.</summary>
        void PlacePanel(Camera cam)
        {
            var p = RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, anchor.Centre + Vector3.up * anchor.LabelHeight, cam);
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

        /// <summary>The same press without the mouse: macOS gives the mouse only to the window in front, and the checks run in several windows.</summary>
        public void Press(string name)
        {
            var e = root.Q<VisualElement>(name);
            if (e is Button) { using var go = NavigationSubmitEvent.GetPooled(); go.target = e; e.SendEvent(go); } else { using var click = ClickEvent.GetPooled(); click.target = e; e.SendEvent(click); }
        }

        public void ClosePanel() { panel.style.display = DisplayStyle.None; anchor = null; cooking = false; }

        /// <summary>Time is shown by an hourglass: days of a building or hours of a man.</summary>
        void OpenPanel(Place place, string title, string note, int days = 0, int hours = 0)
        {
            if (anchor != place) panel.style.visibility = Visibility.Hidden;
            anchor = place; cooking = false;
            panel.Clear(); panel.RemoveFromClassList("kitchen"); panel.RemoveFromClassList("shop"); panel.RemoveFromClassList("armory");
            panel.style.display = DisplayStyle.Flex;
            var row = Row(panel, "head");
            Put(row, new Label(title), "title");
            if (note != "") Put(row, new Label(note), "soft");
            if (days + hours == 0) return;
            var time = Row(row, "time"); time.Add(new Icon("hourglass")); Put(time, new Label(days > 0 ? Days(days) : hours + " h"), "soft");
        }

        bool cooking; public bool Cooking => cooking;

        /// <summary>How long the food lasts and what it is made of. There is nothing to press: supper is taken from here by itself.</summary>
        public void ShowFood(RanchDay r)
        {
            bool was = cooking; OpenPanel(null, "Food", ""); cooking = true; panel.AddToClassList("kitchen"); if (was) panel.style.visibility = Visibility.Visible;
            int people = r.People.Count, days = r.Meals / people; Put(panel, new Label(days == 0 ? "Not enough for tonight" : "Enough for " + Days(days)), days == 0 ? "cook-sum low" : "cook-sum");
            var all = Put(panel, new VisualElement(), "larder");
            void One(string item, int own, string name, int meals) { var one = Put(all, new VisualElement(), "larder-one"); one.Add(item == "food" ? new Icon("food") : Picture(item)); Put(one, new Label(name.Split(',')[0] + (own > 1 ? " × " + own : "")), "cook-name"); Put(one, new Label(meals == 1 ? "1 meal" : meals + " meals"), "soft"); }
            if (r.Stock.food > 0) One("food", 0, "Ready food", r.Stock.food); foreach (var w in r.ToCook) One(w.item, r.Owned(w.item), w.name, w.portions * r.Owned(w.item));
        }

        public void AskWho(RanchDay r, Place place, Action<Person, Job> send)
        {
            var job = r.JobOf(place.Job);
            OpenPanel(place, place.Title, "", 0, job.Hours);
            var loot = Row(panel, "loot");
            foreach (var d in r.Chances(job))
            {
                var one = Put(loot, new VisualElement(), "drop");
                one.Add(Picture(d.item));
                Put(one, new Label(Names[d.item]), "drop-name");
                Put(one, new Label(d.percent + "%"), "drop-chance");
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

        /// <summary>What the chosen weapon can do, next to the weapon of a man or to one that lies on the ranch.</summary>
        void ShowArm(RanchDay r, Weapon arm, Action again)
        {
            var box = Put(panel, new VisualElement(), "arm");
            if (arm == null) { Put(box, new Label("Click a weapon to see what it can do"), "arm-hint"); return; }
            Put(box, new Label(arm.name), "title");
            var all = r.People.Where(p => !p.IsOwner).Select(p => (key: p.Name, who: p, other: r.ArmOf(p.Arm))).Concat(r.Arms.Where(a => r.Owned(a.id) > 0).Select(a => (key: a.id, who: (Person)null, other: a))).ToList();
            if (!all.Exists(x => x.key == against)) against = all.Count > 0 ? all[0].key : ""; var (_, man, old) = all.Find(x => x.key == against);
            Put(box, new Label("Compare with what you have"), "soft"); var chips = Row(box, "chips");
            foreach (var x in all)
            {
                var chip = Click(chips, "", x.key == against ? "chip chip-on" : "chip", () => { against = x.key; again(); }); chip.name = "chip-" + x.key;
                if (x.who != null) Put(chip, new Icon("man", x.who), "face"); else chip.Add(Picture(x.other.id)); Put(chip, new Label(x.who != null ? x.who.Name : "ranch"), "man-name");
            }
            // The chance to hit for every cell: a wide bar is the new weapon, a thin mark is the old one.
            if (arm.aim.Length > 0)
            {
                Put(box, new Label("Chance to hit on each square, %"), "soft"); var bars = Row(box, "bars"); const float high = 62;
                for (int i = 0; i < 10; i++)
                {
                    var one = Put(bars, new VisualElement(), "bar-one"); var well = Put(one, new VisualElement(), "bar-well"); int mine = i < arm.aim.Length ? arm.aim[i] : 0, theirs = old != null && i < old.aim.Length ? old.aim[i] : 0;
                    if (mine > 0) Put(well, new VisualElement(), "bar-new").style.height = mine / 100f * high; if (theirs > 0) Put(well, new VisualElement(), "bar-old").style.bottom = theirs / 100f * high - 1;
                    Put(one, new Label(mine > 0 ? mine.ToString() : "–"), "bar-number"); Put(one, new Label((i + 1).ToString()), "bar-cell");
                }
            }
            var head = Row(box, "versus"); Put(head, new Label(""), "versus-name"); Put(head, new Label("This"), "versus-new"); Put(head, new Label(man != null ? "Theirs" : "Ranch"), "versus-old");
            string Hurt(Weapon a) => a.hurt.Length > 0 && a.hurt[0] != a.damage ? string.Join(", ", a.hurt.Take(3)) : a.damage.ToString();
            void Compare(string name, int mine, int theirs, string text = null, string textOld = null) { var line = Row(box, "versus"); Put(line, new Label(name), "versus-name"); Put(line, new Label(text ?? mine.ToString()), "versus-new" + (old == null || mine == theirs ? "" : mine > theirs ? " better" : " worse")); Put(line, new Label(old == null ? "–" : textOld ?? theirs.ToString()), "versus-old"); }
            int First(Weapon a) => a == null ? 0 : a.hurt.Length > 0 ? a.hurt[0] : a.damage; int Shots(Weapon a) => a == null ? 0 : a.aim.Length == 0 || a.shots == 0 ? 99 : a.shots; string Load(Weapon a) => a == null ? null : Shots(a) == 99 ? "always" : a.shots.ToString();
            Compare("Damage", First(arm), First(old), Hurt(arm), old == null ? null : Hurt(old)); Compare("Range, squares", arm.Reach, old?.Reach ?? 0); Compare("Shots before reload", Shots(arm), Shots(old), Load(arm), Load(old));
            if (arm.hurt.Length > 0 && arm.hurt[0] != arm.damage) Put(box, new Label("Damage on squares 1, 2 and 3"), "soft"); if (arm.strength > 0) Put(box, new Label("Strength needed: " + arm.strength), "soft");
            if (old != null) Put(box, new Label((man != null ? man.Name + ": " : "On the ranch: ") + old.name), "soft arm-old");
        }

        // The window of a shop is drawn anew after every deal, so what was chosen lives here.
        bool sells, hires; Person guest; string picked, against = ""; int many = 1; Place counter;

        /// <summary>One shop: a table of goods with two tabs. A press takes a thing, below are its number and one button. Before a sale it asks once more.</summary>
        public void ShowShop(RanchDay r, Place place, Action<Ware, int> trade, Action<Person, Person> hire = null)
        {
            if (counter != place || anchor != place) { sells = place.Shop.buys_only; hires = false; guest = null; picked = null; many = 1; counter = place; }
            OpenPanel(place, place.Shop.name, place.Shop.note); panel.AddToClassList("shop");
            void Again() => ShowShop(r, place, trade, hire);
            var tabs = Row(panel, "tabs"); foreach (var (text, name, on) in new[] { ("Buy", "tab-buy", false), ("Sell", "tab-sell", true) }) if (on || !place.Shop.buys_only) Click(tabs, text, !hires && sells == on ? "tab tab-on" : "tab", () => { hires = false; sells = on; picked = null; many = 1; Again(); }).name = name;
            if (hire != null) Click(tabs, "Hire", hires ? "tab tab-on" : "tab", () => { hires = true; picked = null; Again(); }).name = "tab-hire";
            if (hires) { ShowHire(r, hire, Again); return; }
            // To buy: all that is on the shelves here. To sell: all that lies on the ranch, what this shop does not take is pale.
            var here = place.Shop.wares; var all = sells ? here.Concat(r.Market.shops.Where(s => s != place.Shop).SelectMany(s => s.wares)).Where(w => r.Owned(w.item) > 0).ToList() : here;
            var table = Put(panel, new VisualElement(), "table"); var tip = new VisualElement();
            for (int i = 0; i < Mathf.Max(8 * 4, (all.Count + 7) / 8 * 8); i++)
            {
                if (i >= all.Count) { Put(table, new VisualElement(), "cell-empty"); continue; }
                var w = all[i]; bool mine = here.Contains(w); int own = r.Owned(w.item); var cell = Click(table, "", "ware" + (w.item == picked ? " ware-on" : "") + (mine ? "" : " ware-far") + (!sells && !r.CanBuy(w) ? " ware-dear" : ""), () => { if (!mine) return; picked = w.item; many = 1; Again(); }); cell.name = "ware-" + w.item; cell.Add(Picture(w.item));
                Put(cell, new Label(sells ? own.ToString() : Money(r.PriceToBuy(w))), sells ? "ware-own" : "ware-price");
                cell.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    tip.Clear(); Put(tip, new Label(w.name), "tip-name"); void Line(string a, string b) { var l = Row(tip, "tip-line"); Put(l, new Label(a), "soft"); Put(l, new Label(b), "tip-number"); }
                    if (!mine) Line("Sold at", r.Market.shops.Find(s => s.wares.Contains(w)).name);
                    else if (sells) Line("They pay for one", Money(r.PriceToSell(w)));
                    Line("On the ranch", own.ToString()); tip.style.display = DisplayStyle.Flex; Untouchable(tip);
                    tip.style.left = Mathf.Clamp(cell.layout.x - 40, 0, 300); if (cell.layout.y > 60) { tip.style.bottom = table.layout.height - cell.layout.y + 4; tip.style.top = StyleKeyword.Auto; } else { tip.style.top = cell.layout.yMax + 4; tip.style.bottom = StyleKeyword.Auto; }
                });
                cell.RegisterCallback<PointerLeaveEvent>(_ => tip.style.display = DisplayStyle.None);
            }
            Put(table, tip, "tip"); tip.style.display = DisplayStyle.None;
            bool armory = here.Any(w => r.ArmOf(w.item) != null); panel.EnableInClassList("armory", armory); if (armory) ShowArm(r, r.ArmOf(picked), Again);
            var deal = Row(panel, "deal"); var take = here.Find(w => w.item == picked); int have = take != null ? r.Owned(take.item) : 0;
            if (take == null || sells && have == 0) { picked = null; Put(deal, new Label(all.Count == 0 ? "Nothing to sell on the ranch yet" : "Choose a ware"), "soft"); return; }
            int most = sells ? have : Mathf.Max(1, r.Cents / r.PriceToBuy(take)); many = Mathf.Clamp(many, 1, most); bool can = sells || r.CanBuy(take); Button go = null; bool sure = false;
            deal.Add(Picture(take.item)); Put(deal, new Label(take.name), "deal-name");
            void Count(string text, string name, int to) => Click(deal, text, to == many || to < 1 || to > most ? "count faded" : "count", () => { many = Mathf.Clamp(to, 1, most); Again(); }).name = name;
            Count("−", "less", many - 1); Put(deal, new Label(many.ToString()), "deal-many"); Count("+", "more", many + 1); Count(sells ? "all" : "max", "most", most);
            go = Click(deal, (sells ? "Sell " : "Buy ") + Money((sells ? r.PriceToSell(take) : r.PriceToBuy(take)) * many), "go" + (sells ? " go-sell" : "") + (can ? "" : " faded"), () =>
            {
                if (!can) return; if (!sells) { trade(take, many); return; }
                if (!sure) { sure = true; go.text = "Sell for sure?"; go.AddToClassList("sure"); return; }
                int n = many; many = 1; trade(take, -n);
            }); go.name = "deal";
        }

        /// <summary>The people in the saloon: portraits on the left, on the right the chosen one next to one of ours. Everybody is a guard, so only the numbers, the past and the pay differ.</summary>
        void ShowHire(RanchDay r, Action<Person, Person> hire, Action again)
        {
            panel.AddToClassList("armory"); var h = r.Hiring; if (guest == null || !h.Waiting.Contains(guest)) guest = h.Waiting.FirstOrDefault();
            var table = Put(panel, new VisualElement(), "table guests"); int n = 0;
            foreach (var p in h.Waiting)
            {
                var one = Click(table, "", p == guest ? "guest guest-on" : "guest", () => { guest = p; again(); }); one.name = "guest-" + n++;
                Put(one, new Icon("man", p), "face"); Put(one, new Label(p.Name), "guest-name"); Put(one, new Label(p.Surname), "guest-name"); Put(one, new Label(h.RankOf(p).name), "soft"); Put(one, new Label(p.Former ? "Worked for us" : Money(h.Price(p))), p.Former ? "guest-former" : "guest-price");
            }
            var box = Put(panel, new VisualElement(), "arm"); var deal = Row(panel, "deal");
            if (guest == null) { Put(deal, new Label("Nobody is looking for work. New people come every week"), "soft"); return; }
            Put(box, new Label(guest.Name + " " + guest.Surname), "title"); Put(box, new Label($"{h.RankOf(guest).name}, {guest.Past.name.ToLower()}"), "soft");
            var ours = r.People.Where(p => !p.IsOwner).ToList(); if (!ours.Exists(p => p.Name == against)) against = ours.Count > 0 ? ours[0].Name : ""; var old = ours.Find(p => p.Name == against);
            Put(box, new Label("Compare with"), "soft"); var chips = Row(box, "chips");
            foreach (var p in ours) { var chip = Click(chips, "", p == old ? "chip chip-on" : "chip", () => { against = p.Name; again(); }); chip.name = "chip-" + p.Name; Put(chip, new Icon("man", p), "face"); Put(chip, new Label(p.Name), "man-name"); }
            var head = Row(box, "versus"); Put(head, new Label(""), "versus-name"); Put(head, new Label(guest.Name), "versus-new"); Put(head, new Label(old?.Name ?? ""), "versus-old");
            void Line(string name, string a, string b, int better) { var l = Row(box, "versus"); Put(l, new Label(name), "versus-name"); Put(l, new Label(a), "versus-new" + (old == null || better == 0 ? "" : better > 0 ? " better" : " worse")); Put(l, new Label(b), "versus-old"); }
            for (int i = 0; i < HireRules.Stats.Length; i++) Line(HireRules.Stats[i], guest.Stats[i].ToString(), old == null ? "" : old.Stats[i].ToString(), old == null ? 0 : guest.Stats[i] - old.Stats[i]);
            Line("Pay for a trail day", Money(guest.Wage), old == null ? "" : Money(old.Wage), old == null ? 0 : old.Wage - guest.Wage);
            Put(box, new Label("Skill: " + guest.Past.skill), "soft skill"); if (old != null) Put(box, new Label(old.Name + ": " + old.Past.skill), "soft"); Put(box, new Label("Weapon: " + r.ArmOf(guest.Arm).name), "soft");
            // Both beds are taken: the new one comes only instead of the one chosen above.
            var leaves = h.Full ? old : null; bool can = h.Can(guest, leaves), sure = false; Button go = null;
            Put(deal, new Label(h.Full ? $"Beds: {h.Crew} of {h.Beds}. {leaves?.Name} will leave" : $"Beds: {h.Crew} of {h.Beds}"), "soft");
            go = Click(deal, (h.Full ? $"Take instead of {leaves?.Name} " : "Hire ") + Money(h.Price(guest)), "go go-hire" + (can ? "" : " faded"), () =>
            {
                if (!can) return; if (leaves != null && !sure) { sure = true; go.text = $"Let {leaves.Name} go for sure?"; go.AddToClassList("sure"); return; }
                var who = guest; guest = null; hire(who, leaves);
            }); go.name = "deal";
        }

        void Needs(Goods have, Goods need)
        {
            var row = Row(panel, "loot");
            foreach (var ((icon, n), (_, own)) in Parts(need).Zip(Parts(have), (a, b) => (a, b)))
            {
                if (n == 0) continue;
                var one = Put(row, new VisualElement(), "drop");
                one.Add(new Icon(icon));
                Put(one, new Label($"{Mathf.Min(own, n)} of {n}"), own < n ? "drop-name low" : "drop-name");
            }
        }

        /// <summary>What the broken thing needs and who will do it. What is missing and where to get it the player finds out himself.</summary>
        public void ShowRepair(RanchDay r, Place place, int days, Goods cost, string busy, bool can, Func<Person, bool> free, Action<Person> mend)
        {
            OpenPanel(place, place.Title, busy ?? "", days);
            if (busy != null) return;
            Needs(r.Stock, cost);
            var row = Row(panel, "men");
            foreach (var who in r.People)
            {
                var b = Click(row, "", can && free(who) ? "man" : "man faded", () => mend(who));
                b.name = "go-" + r.People.IndexOf(who); Face(b, who); Put(b, new Label(who.Name), "man-name");
            }
        }

        static string Days(int n) => n + (n == 1 ? " day" : " days");

        public void ShowWell(RanchDay r, Place place, Action dig)
        {
            if (r.WellBuilt) { OpenPanel(place, "Well", $"+{r.Numbers.WellPerDay} water every morning"); return; }
            if (r.WellGrowing) { OpenPanel(place, "Well", "", r.WellDaysLeft); return; }
            OpenPanel(place, "Well", "", r.Numbers.WellDays);
            Needs(r.Stock, r.Numbers.WellCost);
            Click(panel, "Build", r.CanDigWell ? "do" : "do faded", dig).name = "build";
        }
    }
}
