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
        bool night, pressedYard;
        Vector2 pressedAt;
        float sunHour;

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
            walkers.Add(Walker.Make(yard.transform, ranch.People[0], new Vector3(-2.2f, 0, 1), "#B8AFA0", "#5A4A3C", "#4A3526", true));
            walkers.Add(Walker.Make(yard.transform, ranch.People[1], new Vector3(1, 0, -1.5f), "#4F7C8A", "#6B5138", "#A9824F", false));
            walkers.Add(Walker.Make(yard.transform, ranch.People[2], new Vector3(4.2f, 0, 0.5f), "#B4533A", "#3F4A55", "#5B3B26", false));
            Hud.Build(ranch, yard.Places, walkers, EndDay, by => Eye.Turn += by);
            Hud.Say("Нажми на любой указатель и выбери, кто пойдёт");
            Redraw();
            SetSun(8);
            if (shots >= 0 && shots + 1 < args.Length) StartCoroutine(Shots(args[shots + 1]));
        }

        void Update()
        {
            float hour = 8 + (ranch.Numbers.HoursInDay - ranch.People[0].HoursLeft);
            SetSun(Mathf.MoveTowards(sunHour, hour, Time.deltaTime * 2));
            var mouse = Mouse.current;
            Place now = null;
            if (mouse != null && !night)
            {
                var at = mouse.position.ReadValue();
                bool ui = Hud.OverUi(at);
                if (!ui && Physics.Raycast(cam.ScreenPointToRay(at), out var hit, 300)) now = hit.collider.GetComponentInParent<Place>();
                // Open on release: a panel opened on press would catch the same click with its buttons.
                if (mouse.leftButton.wasPressedThisFrame) { pressed = now; pressedYard = !ui; pressedAt = at; }
                if (mouse.leftButton.isPressed && pressedYard && (at - pressedAt).magnitude > 8) Eye.Dragging = true;
                if (mouse.leftButton.wasReleasedThisFrame && pressedYard && !Eye.Dragging && !ui && pressed == now) { if (now) Open(now); else Close(); }
                if (!mouse.leftButton.isPressed) Eye.Dragging = false;
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
            if (now != hot) { if (hot) hot.Glow(hot == open); hot = now; if (hot) hot.Glow(true); }
        }

        void LateUpdate() => Hud.PlaceLabels(cam, hot ? hot : open);

        void SetSun(float hour)
        {
            sunHour = hour;
            float t = (hour - 8) / 12;
            Sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(50, 14, t * t), Mathf.Lerp(-45, 62, t), 0);
            Sun.color = Color.Lerp(Shapes.Hex("#FFF0D4"), Shapes.Hex("#FF9C57"), t * t);
            Sun.intensity = Mathf.Lerp(1.7f, 1.25f, t);
        }

        void Redraw()
        {
            Hud.Refresh(ranch);
            yard.ShowWell(ranch.WellGrowing ? 1 + ranch.Numbers.WellDays - ranch.WellDaysLeft : 0, ranch.WellBuilt);
            if (open) Show(open);
        }

        void Open(Place p) { Close(); open = p; p.Glow(true); Show(p); }

        void Close()
        {
            if (open) open.Glow(false);
            open = null;
            Hud.ClosePanel();
        }

        void Show(Place p)
        {
            if (p == yard.Well) Hud.ShowWell(ranch, p, Dig);
            else if (p.Job != null) Hud.AskWho(ranch, p, (who, job) => Send(who, job, p));
            else Hud.ShowFence(ranch, p, () => Mend(p));
        }

        void Dig()
        {
            if (!ranch.CanDigWell) { Hud.Say("Материалов пока не хватает"); return; }
            ranch.DigWell();
            Hud.Say("Колодец копается сам, люди свободны");
            Redraw();
        }

        void Mend(Place p)
        {
            if (!ranch.CanMendFence) { Hud.Say("Нужно дерево, оно в лесу"); return; }
            ranch.MendFence();
            Close(); hot = null;
            p.GetComponent<Fence>().Mend();
            Redraw();
        }

        void Send(Person who, Job job, Place place)
        {
            if (night) return;
            var walker = walkers.Find(w => w.Who == who);
            var no = ranch.Check(who, job);
            if (no == Refusal.Busy || walker.Busy) { Hud.Say(who.Name + " ещё не вернулся"); return; }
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
            var report = ranch.EndDay();
            foreach (var w in walkers) w.GoHomeNow();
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
            Eye.ResetView();
            yield return new WaitForSeconds(1);
            foreach (var title in new[] { "Холмы", "Ручей", "Лес", "Родник" })
            {
                yield return Tap(On(P(title)));
                Debug.Log($"SHOTS click on {title} opens: {(open ? open.Title : "nothing")}, nobody sent: {ranch.People.TrueForAll(p => p.Doing == null)}");
                yield return Shot("window");
            }
            yield return Tap(Hud.Spot("go-1"));
            Debug.Log("SHOTS click on Eli gives: " + (Eli.Doing == null ? "nothing" : Eli.Doing.Name));
            Order(Owner, "Лес"); Order(Tom, "Ручей");
            Close();
            yield return new WaitForSeconds(2.2f);
            yield return Shot("walking");
            Time.timeScale = 4;
            for (int i = 0; i < 40 && ranch.People.Exists(p => p.Doing != null); i++) yield return new WaitForSeconds(1);
            yield return new WaitForSeconds(2);
            Time.timeScale = 1;
            Order(Owner, "Лес");
            Debug.Log($"SHOTS day1 food={ranch.Stock.food} water={ranch.Stock.water} wood={ranch.Stock.wood} clay={ranch.Stock.clay} owner={Owner.HoursLeft} eli={Eli.HoursLeft}");
            var section = yard.Places.Find(p => p.Title == "Старый забор");
            Eye.Look = section.transform.position; Eye.Distance = 24;
            yield return new WaitForSeconds(1);
            yield return Tap(On(section));
            yield return Shot("fence");
            yield return Tap(Hud.Spot("mend"));
            yield return new WaitForSeconds(0.6f);
            Debug.Log($"SHOTS fence mended, wood={ranch.Stock.wood}");
            yield return Shot("fence-mended");
            Eye.ResetView();
            yield return Tap(Hud.Spot("end"));
            yield return new WaitForSeconds(1.2f);
            Debug.Log($"SHOTS click on end of day: day {ranch.Day}, says: {Hud.NewsText}");
            yield return Shot("day-done");
            for (int d = 0; d < 9 && !ranch.WellBuilt; d++)
            {
                if (ranch.CanDigWell) { Open(yard.Well); yield return Shot("well"); yield return Tap(Hud.Spot("build")); Debug.Log("SHOTS click on build: " + ranch.WellGrowing); Close(); }
                Order(Eli, ranch.Stock.stone < 8 ? "Холмы" : "Лес");
                Order(Tom, ranch.Stock.clay < 6 ? "Ручей" : ranch.Stock.stone < 8 ? "Холмы" : "Лес");
                Order(Owner, ranch.Stock.water < 6 ? "Родник" : "Лес");
                EndDay();
                yield return new WaitForSeconds(1.3f);
                Debug.Log($"SHOTS morning {ranch.Day} food={ranch.Stock.food} water={ranch.Stock.water} wood={ranch.Stock.wood} clay={ranch.Stock.clay} stone={ranch.Stock.stone} hide={ranch.Stock.hide} well={ranch.WellBuilt}, says: {Hud.NewsText}");
            }
            foreach (var job in ranch.Numbers.Jobs) foreach (var f in job.Finds) yard.ShowFind(f.id);
            Eye.Look = new Vector3(0, 0, 4); Eye.Distance = 24; Eye.Turn = -10; Eye.Tilt = 30;
            yield return new WaitForSeconds(1);
            yield return Shot("porch-with-everything");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}
