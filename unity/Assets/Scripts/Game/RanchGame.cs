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
            // Sandbox: start with some food and water so the first evening is not a disaster.
            ranch = new RanchDay(DesignData.Load(), "Хозяин", "Эли", "Том");
            ranch.Stock.food = 9; ranch.Stock.water = 6;
            cam = Eye.GetComponent<Camera>();
            yard = new GameObject("Двор").AddComponent<Yard>();
            yard.Build();
            walkers.Add(Walker.Make(yard.transform, ranch.People[0], new Vector3(-2.2f, 0, 1), "#B8AFA0", "#5A4A3C", "#4A3526", true));
            walkers.Add(Walker.Make(yard.transform, ranch.People[1], new Vector3(1, 0, -1.5f), "#4F7C8A", "#6B5138", "#A9824F", false));
            walkers.Add(Walker.Make(yard.transform, ranch.People[2], new Vector3(4.2f, 0, 0.5f), "#B4533A", "#3F4A55", "#5B3B26", false));
            Hud.Build(ranch, yard.Places, EndDay, by => Eye.Turn += by);
            Hud.Say("Нажми на родник или указатель и выбери, кто пойдёт.");
            Redraw();
            SetSun(8);
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-shots");
            if (i >= 0 && i + 1 < args.Length) StartCoroutine(Shots(args[i + 1]));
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
                if (!ui && Physics.Raycast(cam.ScreenPointToRay(at), out var hit, 300)) now = hit.collider.GetComponent<Place>();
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
            if (p == yard.Well) Hud.ShowWell(ranch, p, Dig, Close);
            else Hud.AskWho(ranch, p, (who, job) => Send(who, job, p), Close);
        }

        void Dig()
        {
            if (!ranch.CanDigWell) { Hud.Say("Материалов пока не хватает."); return; }
            ranch.DigWell();
            Hud.Say("Начали копать колодец. Это идёт само, люди свободны.");
            Redraw();
        }

        void Send(Person who, Job job, Place place)
        {
            if (night) return;
            switch (ranch.Check(who, job))
            {
                case Refusal.Busy: Hud.Say(who.Name + " ещё не вернулся."); return;
                case Refusal.NoHours:
                    Hud.Say($"{who.Name} сегодня уже не успеет: нужно {Hud.Hours(job.Hours(who))}, осталось {who.HoursLeft}. Можно завтра.");
                    return;
            }
            var walker = walkers.Find(w => w.Who == who);
            if (walker.Busy) { Hud.Say(who.Name + " ещё не вернулся."); return; }
            ranch.Start(who, job);
            Hud.Say($"{who.Name}: {job.Name.ToLower()}. Осталось {Hud.Hours(who.HoursLeft)}.");
            walker.Go(place, job.Id == "water", yard.BarrelSpot, () =>
            {
                var got = ranch.Finish(who);
                Hud.Say($"{who.Name} вернулся: {Hud.LootText(got)}.");
                Redraw();
            });
            Redraw();
        }

        void EndDay() { if (!night) StartCoroutine(NightFalls()); }

        IEnumerator NightFalls()
        {
            night = true;
            Close();
            var r = ranch.EndDay();
            string text = r.HungryNight && r.ThirstyNight ? "На ужин не хватило еды и воды." : r.HungryNight ? "На ужин не хватило еды."
                : r.ThirstyNight ? "На ужин не хватило воды." : $"Поужинали: еда -{ranch.People.Count}, вода -{ranch.People.Count}.";
            if (r.WellDone) text += "\nКолодец готов!";
            if (r.WellCloser) text += "\nКолодец стал ближе на день.";
            Hud.Night(true, $"{text}\n\nДень {ranch.Day}");
            yield return new WaitForSeconds(0.5f);
            foreach (var w in walkers) w.GoHomeNow();
            SetSun(8);
            Redraw();
            yield return new WaitForSeconds(1.6f);
            Hud.Night(false, "");
            Hud.Say(text.Replace("\n", " ") + " Утро, у всех снова по 12 часов.");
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
            void Order(Person who, string job, string place) => Send(who, ranch.JobOf(job), P(place));
            yield return new WaitForSeconds(1);
            yield return Shot("morning");
            IEnumerator Tap(Vector2 at)
            {
                var m = Mouse.current;
                InputSystem.QueueStateEvent(m, new MouseState { position = at });
                yield return null; yield return null;
                InputSystem.QueueStateEvent(m, new MouseState { position = at }.WithButton(MouseButton.Left));
                yield return null; yield return null;
                InputSystem.QueueStateEvent(m, new MouseState { position = at });
                yield return null; yield return null;
            }
            // A drag that starts on the spring turns the yard and opens nothing.
            var spot = (Vector2)cam.WorldToScreenPoint(P("Родник").transform.position);
            float turned = Eye.Turn;
            for (int i = 0; i <= 12; i++)
            {
                InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = spot + Vector2.left * i * 10, delta = Vector2.left * 10 }.WithButton(MouseButton.Left));
                yield return null;
            }
            InputSystem.QueueStateEvent(Mouse.current, new MouseState { position = spot + Vector2.left * 120 });
            yield return null; yield return null;
            Debug.Log($"SHOTS drag turns by {Eye.Turn - turned:0}, opens: {(open ? open.Title : "nothing")}");
            turned = Eye.Turn;
            yield return Tap(Hud.TurnSpot);
            Debug.Log($"SHOTS button turns by {Eye.Turn - turned:0}");
            Eye.ResetView();
            yield return new WaitForSeconds(1);
            yield return Tap(cam.WorldToScreenPoint(P("Родник").transform.position + Vector3.up * 0.3f));
            Debug.Log($"SHOTS click on the spring opens: {(open ? open.Title : "nothing")}, nobody sent: {ranch.People.TrueForAll(p => p.Doing == null)}");
            yield return Shot("who-goes");
            yield return Tap(Hud.ButtonSpot("Эли"));
            Debug.Log("SHOTS click on Eli gives: " + (Eli.Doing == null ? "nothing" : Eli.Doing.Name));
            if (Eli.Doing == null) Order(Eli, "water", "Родник");
            Open(P("Лес")); yield return Shot("forest"); Open(P("Ручей")); yield return Shot("stream");
            Order(Owner, "hunt", "Лес"); Order(Tom, "wood", "Лес");
            Close();
            yield return new WaitForSeconds(1.6f);
            yield return Shot("walking");
            Eye.Turn = 60; Eye.Distance = 38; Eye.Look = new Vector3(2, 0, 6);
            Time.timeScale = 4;
            yield return new WaitForSeconds(20);
            Time.timeScale = 1;
            Order(Owner, "hunt", "Лес");
            yield return Shot("evening-turned");
            Debug.Log($"SHOTS day1 food={ranch.Stock.food} water={ranch.Stock.water} wood={ranch.Stock.wood} owner={Owner.HoursLeft} eli={Eli.HoursLeft}");
            Eye.ResetView();
            yield return Tap(Hud.ButtonSpot("Завершить"));
            Debug.Log("SHOTS click on end of day: day " + ranch.Day);
            if (ranch.Day == 1) EndDay();
            yield return new WaitForSeconds(1);
            yield return Shot("night");
            yield return new WaitForSeconds(1.5f);
            for (int d = 0; d < 6 && !ranch.WellBuilt; d++)
            {
                if (!ranch.WellGrowing && ranch.CanDigWell) { Open(yard.Well); yield return Shot("well-ready"); yield return Tap(Hud.ButtonSpot("Построить")); Debug.Log("SHOTS click on build: " + ranch.WellGrowing); }
                Order(Owner, "hunt", "Лес");
                Order(Eli, ranch.Stock.stone < 8 && !ranch.WellGrowing ? "stone" : "hunt", ranch.Stock.stone < 8 && !ranch.WellGrowing ? "Холмы" : "Лес");
                Order(Tom, d == 0 ? "wood" : d == 1 ? "clay" : "stone", d == 0 ? "Лес" : d == 1 ? "Ручей" : "Холмы");
                if (ranch.WellGrowing) yield return Shot("digging");
                EndDay();
                yield return new WaitForSeconds(2.6f);
                Debug.Log($"SHOTS morning {ranch.Day} food={ranch.Stock.food} water={ranch.Stock.water} wood={ranch.Stock.wood} clay={ranch.Stock.clay} stone={ranch.Stock.stone} well={ranch.WellBuilt}");
            }
            Eye.Look = new Vector3(8, 0, 3); Eye.Distance = 24;
            yield return new WaitForSeconds(1);
            yield return Shot("end");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }
    }
}
