using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Westward.Rules;

namespace Westward
{
    /// <summary>Ties the rules, the yard and the screen together.</summary>
    public class RanchGame : MonoBehaviour
    {
        public Hud Hud;
        public Light Sun;
        public YardCamera Eye;

        RanchDay ranch;
        Yard yard;
        Camera cam;
        readonly List<Walker> walkers = new List<Walker>();
        Place hot, open, pressed;
        /// <summary>The man who does what is clicked in the yard.</summary>
        Walker chosen;
        Walker hotMan, pressedMan;
        bool night, pressedYard;
        Vector2 pressedAt;
        float sunHour, puff;

        void Start()
        {
            var args = Environment.GetCommandLineArgs();
            int shots = Array.IndexOf(args, "-shots");
            // Sandbox: start with some food and water so the first evening is not a disaster.
            ranch = new RanchDay(DesignData.Load(), shots < 0 ? new System.Random() : new System.Random(3), "Отис", "Эли", "Том");
            ranch.Stock.food = 9; ranch.Stock.water = 6;
            cam = Eye.GetComponent<Camera>();
            yard = new GameObject("Двор").AddComponent<Yard>();
            yard.Build();
            walkers.Add(Walker.Make(yard.transform, ranch.People[0], new Vector3(-2.2f, 0, 1), "#E4D8BE", "#3E352E", "#E6D9B8", "#3B4763", "#C8602F", "#7D5C42"));
            walkers.Add(Walker.Make(yard.transform, ranch.People[1], new Vector3(1, 0, -1.5f), "#5F8C98", "#6B5138", "#A9824F", "#7A5A3C", "#D8C08A", "#8A5A32"));
            walkers.Add(Walker.Make(yard.transform, ranch.People[2], new Vector3(4.2f, 0, 0.5f), "#B4533A", "#3F4A55", "#5B3B26", "#4A3B30", "#8A9A6A", "#2E221B"));
            Hud.Build(ranch, yard.Places, walkers, EndDay, by => Eye.Turn += by, Choose);
            Hud.Say("Выбери человека и нажми на дерево или забор");
            Choose(ranch.Owner);
            Redraw();
            SetSun(8);
            if (shots >= 0 && shots + 1 < args.Length) StartCoroutine(Shots(args[shots + 1]));
        }

        void Update()
        {
            float hour = 8 + (ranch.Numbers.HoursInDay - ranch.People[0].HoursLeft);
            SetSun(Mathf.MoveTowards(sunHour, hour, Time.deltaTime * 2));
            if ((puff -= Time.deltaTime) < 0) { puff = 0.45f; Bits.Smoke(yard.transform, new Vector3(5.4f, 8.3f, 14.3f)); }
            var mouse = Mouse.current;
            Place now = null; Walker man = null;
            if (mouse != null && !night)
            {
                var at = mouse.position.ReadValue();
                bool ui = Hud.OverUi(at);
                if (!ui && Physics.Raycast(cam.ScreenPointToRay(at), out var hit, 300))
                {
                    man = hit.collider.GetComponentInParent<Walker>();
                    if (!man) now = hit.collider.GetComponentInParent<Place>();
                }
                // Open on release: a panel opened on press would catch the same click with its buttons.
                if (mouse.leftButton.wasPressedThisFrame) { pressed = now; pressedMan = man; pressedYard = !ui; pressedAt = at; }
                if (mouse.leftButton.isPressed && pressedYard && (at - pressedAt).magnitude > 8) Eye.Dragging = true;
                if (mouse.leftButton.wasReleasedThisFrame && pressedYard && !Eye.Dragging && !ui && pressed == now && pressedMan == man) { if (man) Choose(man.Who); else if (now) Open(now); else Close(); }
                if (!mouse.leftButton.isPressed) Eye.Dragging = false;
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
            if (man != hotMan) { if (hotMan) hotMan.Mark(hotMan == chosen); hotMan = man; if (man) man.Mark(true); }
            if (now != hot) { if (hot) hot.Glow(hot == open); hot = now; if (hot) hot.Glow(true); }
        }

        void LateUpdate() => Hud.PlaceLabels(cam, hot ? hot : open);

        void SetSun(float hour)
        {
            sunHour = hour;
            float t = (hour - 8) / 12;
            Sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(50, 14, t * t), Mathf.Lerp(-45, 62, t), 0);
            Sun.color = Color.Lerp(Shapes.Hex("#FFEBC8"), Shapes.Hex("#FF9C57"), t * t);
            Sun.intensity = Mathf.Lerp(1.75f, 1.3f, t);
        }

        void Choose(Person who)
        {
            Close();
            if (chosen) chosen.Mark(false);
            chosen = walkers.Find(w => w.Who == who); chosen.Mark(true);
            Redraw();
        }

        void Redraw()
        {
            string name = chosen.Who.Name;
            Hud.Refresh(ranch, chosen.Who);
            yard.ShowWood(ranch.Stock.wood);
            foreach (var p in yard.Places)
                if (p.GetComponent<TreeSpot>() is TreeSpot t && t) p.Title = t.By != null ? t.By + " сейчас срубит" : $"{name} срубит: +{ranch.Numbers.TreeWood} дерева, {ranch.Numbers.TreeHours} ч";
                else if (p.GetComponent<Fence>() is Fence f && f) p.Title = f.By != null ? f.By + " сейчас починит" : ranch.CanMendFence ? $"{name} починит: {ranch.Numbers.FenceWood} дерева" : $"Чтобы починить, нужно {ranch.Numbers.FenceWood} дерева";
            yard.ShowWell(ranch.WellGrowing ? 1 + ranch.Numbers.WellDays - ranch.WellDaysLeft : 0, ranch.WellBuilt);
            if (open) Show(open);
        }

        void Open(Place p)
        {
            Close();
            if (p.GetComponent<TreeSpot>()) { Chop(p); return; }
            if (p.GetComponent<Fence>()) { Mend(p); return; }
            open = p; p.Glow(true); Show(p);
        }

        void Close()
        {
            if (open) open.Glow(false);
            open = null;
            Hud.ClosePanel();
        }

        void Show(Place p)
        {
            if (p == yard.Well) Hud.ShowWell(ranch, p, Dig);
            else Hud.AskWho(ranch, p, (who, job) => Send(who, job, p));
        }

        void Dig()
        {
            if (!ranch.CanDigWell) { Hud.Say("Материалов пока не хватает"); return; }
            ranch.DigWell();
            Hud.Say("Колодец копается сам, люди свободны");
            Redraw();
        }

        /// <summary>The way from the middle of the yard to a thing, past the house and through the gates.</summary>
        static Vector3[] Route(Vector3 to, float stop)
        {
            var way = new List<Vector3>();
            if (to.x < -20) { way.Add(new Vector3(-12, 0, -1.8f)); way.Add(new Vector3(-20.4f, 0, -2.2f)); }
            else if (to.z < -15) { way.Add(new Vector3(0, 0, -11)); way.Add(new Vector3(0.4f, 0, -16.5f)); }
            else if (to.z > 3) way.Add(new Vector3(to.x < 0 ? -11.5f : 12, 0, 0.5f));
            if (to.z > 24) way.Add(new Vector3(12, 0, 22));
            var from = way.Count > 0 ? way[way.Count - 1] : new Vector3(0, 0, -3);
            way.Add(to + (from - to).normalized * stop);
            return way.ToArray();
        }

        bool ChosenIsHere()
        {
            if (night) return false;
            if (chosen.Who.Doing == null && !chosen.Gone) return true;
            Hud.Say(chosen.Who.Name + " ещё не вернулся. " + Others(0));
            return false;
        }

        /// <summary>Who else is at home and has the hours.</summary>
        string Others(int hours)
        {
            var free = walkers.FindAll(w => w != chosen && w.Who.Doing == null && !w.Gone && w.Who.HoursLeft >= hours).ConvertAll(w => w.Who.Name);
            return free.Count > 0 ? "Выбери другого: " + string.Join(" или ", free) : "Больше никто не свободен";
        }

        void Chop(Place p)
        {
            var tree = p.GetComponent<TreeSpot>(); var man = chosen; var who = man.Who; var at = p.transform.localPosition;
            if (tree.By != null || !ChosenIsHere()) return;
            var no = ranch.CheckTree(who, tree.Number);
            if (no == Refusal.NoHours) Hud.Say($"{who.Name} сегодня не успеет, осталось {who.HoursLeft} ч. {Others(ranch.Numbers.TreeHours)}");
            if (no != Refusal.None) return;
            ranch.StartTree(who, tree.Number);
            tree.By = who.Name;
            man.Do(Route(at, 1.05f), at, true, 5, () => tree.Hit(man.transform.position), () =>
            {
                ranch.Fell(tree.Number);
                tree.Fell(man.transform.position);
                Hud.Gained(who, "wood", ranch.Numbers.TreeWood);
                Redraw();
            });
            Redraw();
        }

        void Mend(Place p)
        {
            var fence = p.GetComponent<Fence>();
            if (fence.By != null || !ChosenIsHere()) return;
            if (!ranch.CanMendFence) { Hud.Say("Нужно дерево. Сруби любое дерево у двора"); return; }
            ranch.MendFence();
            var at = p.transform.localPosition; fence.By = chosen.Who.Name;
            chosen.Do(Route(at, 1), at, false, 3, () => Bits.Throw(yard.transform, at + Vector3.up * 0.9f, 3, "#B9854F", 0.07f), fence.Mend);
            Redraw();
        }

        void Send(Person who, Job job, Place place)
        {
            if (night) return;
            var walker = walkers.Find(w => w.Who == who);
            var no = ranch.Check(who, job);
            if (walker.AtChores) { Hud.Say(who.Name + " ещё занят во дворе"); return; }
            if (no == Refusal.Busy || walker.Gone) { Hud.Say(who.Name + " ещё не вернулся"); return; }
            if (no == Refusal.NoHours) { Hud.Say($"{who.Name} сегодня не успеет: нужно {job.Hours} ч, осталось {who.HoursLeft}"); return; }
            ranch.Start(who, job);
            walker.Go(place, job.Id == "water", yard.BarrelSpot, () => { Back(ranch.Finish(who)); Redraw(); });
            Redraw();
        }

        void Back(Haul haul)
        {
            Hud.Returned(haul);
            if (haul.Find != null) yard.ShowFind(haul.Find.id);
        }

        void EndDay() { if (!night) StartCoroutine(NightFalls()); }

        IEnumerator NightFalls()
        {
            night = true;
            Close();
            Hud.Dusk(true);
            yield return new WaitForSeconds(0.6f);
            int number = ranch.Day;
            foreach (var w in walkers) w.GoHomeNow();
            var report = ranch.EndDay();
            for (int i = 0; i < ranch.Growing.Length; i++) yard.Firewood[i].GetComponent<TreeSpot>().Grow(1 - ranch.Growing[i] / (float)ranch.Numbers.TreeDays);
            foreach (var haul in report.Late) Back(haul);
            SetSun(8);
            Redraw();
            Hud.DayDone(number, report);
            Hud.Dusk(false);
            yield return new WaitForSeconds(0.4f);
            night = false;
        }

        /// <summary>Plays the real game by itself, saves pictures and quits. For checks only.</summary>
        IEnumerator Shots(string folder)
        {
            Directory.CreateDirectory(folder);
            int n = 0;
            IEnumerator Shot(string name)
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{++n:00}-{name}.png"));
                yield return null; yield return null;
            }
            Place P(string title) => yard.Places.Find(p => p.Title == title);
            Person Owner = ranch.People[0], Eli = ranch.People[1], Tom = ranch.People[2];
            void Order(Person who, string title) => Send(who, ranch.JobOf(P(title).Job), P(title));
            void Look(MouseState s) => InputSystem.QueueStateEvent(Mouse.current, s);
            Vector2 On(Place p) => cam.WorldToScreenPoint(p.transform.position + Vector3.up * 0.9f);
            IEnumerator Tap(Vector2 at)
            {
                Look(new MouseState { position = at });
                yield return null; yield return null;
                Look(new MouseState { position = at }.WithButton(MouseButton.Left));
                yield return null; yield return null;
                Look(new MouseState { position = at });
                yield return null; yield return null;
            }
            yield return new WaitForSeconds(1);
            QualitySettings.vSyncCount = 0; int frames = Time.frameCount; float since = Time.realtimeSinceStartup;
            yield return new WaitForSeconds(2);
            Debug.Log($"SHOTS frames per second without limit: {(Time.frameCount - frames) / (Time.realtimeSinceStartup - since):0}");
            QualitySettings.vSyncCount = 1;
            yield return Shot("morning");
            // A drag that starts on the sign turns the yard and opens nothing.
            var spot = On(P("Родник"));
            float turned = Eye.Turn;
            for (int i = 0; i <= 12; i++)
            {
                Look(new MouseState { position = spot + Vector2.left * i * 10, delta = Vector2.left * 10 }.WithButton(MouseButton.Left));
                yield return null;
            }
            Look(new MouseState { position = spot + Vector2.left * 120 });
            yield return null; yield return null;
            Debug.Log($"SHOTS drag turns by {Eye.Turn - turned:0}, opens: {(open ? open.Title : "nothing")}");
            turned = Eye.Turn;
            yield return Tap(Hud.Spot("turn"));
            Debug.Log($"SHOTS button turns by {Eye.Turn - turned:0}");
            Eye.Look = new Vector3(20, 0, 4); Eye.Turn = 48; Eye.Tilt = 26; Eye.Distance = 44;
            yield return new WaitForSeconds(1);
            yield return Shot("stream-and-hills");
            Eye.ResetView();
            yield return new WaitForSeconds(1);
            foreach (var title in new[] { "Холмы", "Ручей", "Лес", "Родник" })
            {
                yield return Tap(On(P(title)));
                Debug.Log($"SHOTS click on {title} opens: {(open ? open.Title : "nothing")}, nobody sent: {ranch.People.TrueForAll(p => p.Doing == null)}");
                if (title == "Ручей") yield return Shot("window");
            }
            yield return Tap(Hud.Spot("go-1"));
            Debug.Log("SHOTS click on Eli gives: " + (Eli.Doing == null ? "nothing" : Eli.Doing.Name));
            Order(Tom, "Ручей");
            Close();
            yield return new WaitForSeconds(2.2f);
            yield return Shot("walking");
            Time.timeScale = 4;
            for (int i = 0; i < 40 && ranch.People.Exists(p => p.Doing != null); i++) yield return new WaitForSeconds(1);
            yield return new WaitForSeconds(2);
            Time.timeScale = 1;
            var tree = yard.Firewood[0]; int free = Owner.HoursLeft;
            Eye.Look = tree.transform.position; Eye.Distance = 26;
            yield return new WaitForSeconds(1);
            var pieces = yard.Places.FindAll(p => p.GetComponent<Fence>());
            yield return Tap(On(pieces[1]));
            Debug.Log($"SHOTS fence without wood says: {Hud.NewsText}");
            Look(new MouseState { position = On(tree) });
            yield return new WaitForSeconds(0.3f);
            yield return Shot("tree-label");
            int wood = ranch.Stock.wood;
            yield return Tap(On(tree)); yield return Tap(On(tree));
            for (int i = 0; i < 300 && ranch.Stock.wood == wood; i++) { if (i == 45) yield return Shot("chopping"); yield return new WaitForSeconds(0.1f); }
            yield return new WaitForSeconds(0.85f);
            yield return Shot("falling");
            yield return new WaitForSeconds(2);
            Debug.Log($"SHOTS one tree gives {ranch.Stock.wood - wood} wood for {free - Owner.HoursLeft} h");
            yield return Tap(On(pieces[1])); yield return Tap(On(pieces[0])); yield return Tap(On(pieces[1]));
            Debug.Log($"SHOTS two pieces ordered, wood={ranch.Stock.wood}, at work: {walkers[0].AtChores}, hours={Owner.HoursLeft}");
            Time.timeScale = 2;
            for (int i = 0; i < 300 && walkers[0].AtChores; i++) { if (i == 25) yield return Shot("mending"); yield return new WaitForSeconds(0.1f); }
            yield return new WaitForSeconds(0.6f);
            Time.timeScale = 1;
            yield return Shot("fence-mended");
            Eye.ResetView();
            yield return new WaitForSeconds(1);
            // The owner spends all his hours, then the others are chosen: one by the card, one by the figure.
            foreach (int i in new[] { 5, 6, 7, 8, 9 }) Chop(yard.Firewood[i]);
            yield return Tap(On(yard.Firewood[1]));
            Debug.Log($"SHOTS tired owner: hours={Owner.HoursLeft}, says: {Hud.NewsText}");
            yield return Tap(Hud.Spot("card-1"));
            yield return Tap(On(yard.Firewood[3]));
            Debug.Log($"SHOTS card chooses {chosen.Who.Name}, chops: {walkers[1].AtChores}, hours={Eli.HoursLeft}");
            yield return Tap(On(yard.Firewood[3]));
            Debug.Log($"SHOTS second click on the same tree, hours={Eli.HoursLeft}");
            yield return Tap(cam.WorldToScreenPoint(walkers[2].transform.position + Vector3.up * 1.2f));
            yield return Tap(On(yard.Firewood[4]));
            Debug.Log($"SHOTS figure chooses {chosen.Who.Name}, chops: {walkers[2].AtChores}, hours={Tom.HoursLeft}");
            yield return new WaitForSeconds(1.5f);
            Look(new MouseState { position = On(yard.Firewood[2]) });
            yield return new WaitForSeconds(0.3f);
            yield return Shot("three-choppers");
            wood = ranch.Stock.wood;
            for (int i = 0; i < 100 && (walkers[1].AtChores || walkers[2].AtChores); i++) yield return new WaitForSeconds(0.2f);
            Debug.Log($"SHOTS Eli and Tom are done: {!walkers[1].AtChores && !walkers[2].AtChores}, wood {wood} -> {ranch.Stock.wood}");
            yield return Tap(Hud.Spot("end"));
            yield return new WaitForSeconds(1.2f);
            Debug.Log($"SHOTS click on end of day: day {ranch.Day}, says: {Hud.NewsText}");
            yield return Shot("day-done");
            for (int d = 0; d < 9 && !ranch.WellBuilt; d++)
            {
                if (ranch.CanDigWell) { Open(yard.Well); yield return Shot("well"); yield return Tap(Hud.Spot("build")); Debug.Log("SHOTS click on build: " + ranch.WellGrowing); Close(); }
                Order(Eli, ranch.Stock.stone < 8 ? "Холмы" : "Лес");
                Order(Tom, ranch.Stock.clay < 6 ? "Ручей" : ranch.Stock.stone < 8 ? "Холмы" : "Лес");
                if (ranch.Stock.water < 6) Order(Owner, "Родник"); else if (d < 8) { Choose(Owner); Chop(yard.Firewood[1 + d]); }
                EndDay();
                yield return new WaitForSeconds(1.3f);
                Debug.Log($"SHOTS morning {ranch.Day} food={ranch.Stock.food} water={ranch.Stock.water} wood={ranch.Stock.wood} clay={ranch.Stock.clay} stone={ranch.Stock.stone} hide={ranch.Stock.hide} well={ranch.WellBuilt}, says: {Hud.NewsText}");
            }
            foreach (var job in ranch.Numbers.Jobs) foreach (var f in job.Finds) yard.ShowFind(f.id);
            Eye.Look = new Vector3(0, 0, 4); Eye.Distance = 24; Eye.Turn = -10; Eye.Tilt = 30; foreach (var l in walkers) l.transform.localRotation = Quaternion.Euler(0, 190, 0);
            yield return new WaitForSeconds(1);
            yield return Shot("porch-with-everything");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}
