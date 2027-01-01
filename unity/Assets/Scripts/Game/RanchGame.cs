using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Westward.Rules;

namespace Westward
{
    /// <summary>Ties the rules, the yard and the screen together.</summary>
    public partial class RanchGame : MonoBehaviour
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
        LookTables looks;
        System.Random faces;
        GameObject flag;
        float flagLife;
        bool fitting;
        /// <summary>Seconds left for the light around everything that can be used.</summary>
        float showAll; bool allShown;
        float lastClick = -9;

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
            looks = DesignData.Looks(); faces = shots < 0 ? new System.Random() : new System.Random(11);
            ranch.Owner.Looks = Looks.Owner();
            foreach (var p in ranch.People) if (!p.IsOwner) NewFace(p);
            var homes = new[] { new Vector3(-2.2f, 0, 1), new Vector3(1, 0, -1.5f), new Vector3(3.6f, 0, 0) };
            for (int i = 0; i < homes.Length; i++) { var w = Walker.Make(yard.transform, ranch.People[i], homes[i], yard.Paths); w.FindRest = yard.FreeRest; walkers.Add(w); }
            // The hired men are free in the morning: one lies in the grass, one cuts a stick on the log.
            walkers[1].StartResting(yard.Rests.Find(r => r.Kind == Rest.Way.Lie)); walkers[2].StartResting(yard.Rests[0]);
            foreach (var (id, part) in yard.Broken) part.Place.Title = ranch.RepairOf(id).name;
            Hud.Build(ranch, yard.Places, EndDay, by => Eye.Turn += by, Press, Fit, () => showAll = showAll > 0 ? 0 : 6);
            flag = Shapes.Ring(yard.transform, Vector3.zero, 0.3f, "#FFD66B"); flag.SetActive(false);
            Hud.Say("Тяни мышкой за землю, чтобы осмотреться. Держи Option — светится всё, с чем можно что-то сделать");
            Choose(ranch.Owner);
            Redraw();
            SetSun(8);
            if (shots >= 0 && shots + 1 < args.Length) StartCoroutine(Shots(args[shots + 1]));
            int gallery = Array.IndexOf(args, "-gallery");
            if (gallery >= 0 && gallery + 1 < args.Length) StartCoroutine(Gallery(args[gallery + 1]));
        }

        void Update()
        {
            float hour = 8 + (ranch.Numbers.HoursInDay - ranch.People[0].HoursLeft);
            SetSun(Mathf.MoveTowards(sunHour, hour, Time.deltaTime * 2));
            if ((puff -= Time.deltaTime) < 0) { puff = 0.45f; Bits.Smoke(yard.transform, new Vector3(5.4f, 8.3f, 14.3f)); }
            if (fitting || Eye.Follow == chosen.transform) chosen.Face(Eye.transform.position);
            var mouse = Mouse.current;
            Place now = null; Walker man = null; Vector3? ground = null;
            if (flagLife > 0 && (flagLife -= Time.deltaTime) <= 0) flag.SetActive(false);
            if (flagLife > 0) flag.transform.localScale = new Vector3(1, 1, 1) * Mathf.Clamp01(flagLife * 1.6f);
            if (mouse != null && !night)
            {
                var at = mouse.position.ReadValue();
                bool ui = Hud.OverUi(at);
                if (!ui && Physics.Raycast(cam.ScreenPointToRay(at), out var hit, 300))
                {
                    man = hit.collider.GetComponentInParent<Walker>();
                    if (!man) now = hit.collider.GetComponentInParent<Place>();
                    if (!man && !now && hit.collider.name == "Пол") ground = hit.point;
                }
                // Open on release: a panel opened on press would catch the same click with its buttons.
                if (mouse.leftButton.wasPressedThisFrame) { pressed = now; pressedMan = man; pressedYard = !ui; pressedAt = at; }
                if (mouse.leftButton.isPressed && pressedYard && (at - pressedAt).magnitude > Mathf.Max(8, Screen.height * 0.012f)) Eye.Dragging = true;
                if (mouse.leftButton.wasReleasedThisFrame && pressedYard && !Eye.Dragging && !ui && pressed == now && pressedMan == man) { if (man) Press(man.Who); else if (now) Open(now); else if (open) Close(); else if (ground != null) { Come(ground.Value, Time.unscaledTime - lastClick < 0.35f); lastClick = Time.unscaledTime; } }
                if (!mouse.leftButton.isPressed) Eye.Dragging = false;
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close();
            if (man != hotMan) { if (hotMan) hotMan.Glow(false); hotMan = man; if (man) man.Glow(true); }
            if (now != hot) { if (hot) hot.Glow(hot == open); hot = now; if (hot) hot.Glow(true); }
            var keys = Keyboard.current; if (showAll > 0) showAll -= Time.deltaTime;
            ShowAll(showAll > 0 || keys != null && keys.altKey.isPressed && Application.isFocused);
        }

        /// <summary>Not behind the house: a window of the back wall does not shine through the roof.</summary>
        bool Seen(Place p)
        {
            var from = Eye.transform.position; var to = p.Centre - from;
            return !Physics.Raycast(from, to, out var hit, to.magnitude - 0.8f) || hit.collider.transform.parent == null || hit.collider.name != "Стена";
        }

        /// <summary>Everything that can be pressed gets its line at once.</summary>
        void ShowAll(bool on)
        {
            if (!on && !allShown) return;
            allShown = on;
            foreach (var p in yard.Places)
            {
                bool lit = p == hot || p == open;
                if (on && !lit) { var c = p.GetComponentInChildren<Collider>(); lit = c && c.enabled && (p.Repair == null || Seen(p)); }
                if (lit != Outline.Lit(p)) p.Glow(lit);
            }
        }

        void LateUpdate() => Hud.PlaceLabels(cam, hot ? hot : open, Eye.Follow);

        void SetSun(float hour)
        {
            sunHour = hour;
            float t = (hour - 8) / 12;
            Sun.transform.rotation = Quaternion.Euler(Mathf.Lerp(43, 12, t * t), Mathf.Lerp(-45, 62, t), 0);
            Sun.color = Color.Lerp(Shapes.Hex("#FFE2BC"), Shapes.Hex("#FF9450"), t * t); Sun.intensity = Mathf.Lerp(2.5f, 1.7f, t);
            // The sky, the light from it and the haze change together.
            Color Sky(string day, string evening) => Color.Lerp(Shapes.Hex(day), Shapes.Hex(evening), t * t).linear;
            Shader.SetGlobalColor("_SkyTop", Sky("#7FA3C4", "#6A7296")); Shader.SetGlobalColor("_SkyLow", Sky("#DCD8CB", "#D8AE96")); Shader.SetGlobalColor("_SkyWarm", Sky("#F6E3BC", "#FFB26E"));
            RenderSettings.ambientSkyColor = Color.Lerp(new Color(0.48f, 0.53f, 0.63f), new Color(0.5f, 0.48f, 0.66f), t); RenderSettings.ambientEquatorColor = Color.Lerp(new Color(0.4f, 0.4f, 0.43f), new Color(0.5f, 0.4f, 0.42f), t);
            RenderSettings.ambientGroundColor = new Color(0.3f, 0.23f, 0.18f);
        }

        /// <summary>The first press chooses a man, the second one brings the eye to him and then back.</summary>
        void Press(Person who)
        {
            bool near = Eye.Follow, same = chosen && chosen.Who == who;
            if (!same) Choose(who);
            if (fitting) return;
            if (near && same) Eye.ResetView(); else if (near || same) Near();
        }

        void Near() { if (!Eye.Follow) { Eye.Distance = 4.2f; Eye.Tilt = 8; } Eye.Follow = chosen.transform; }

        void Choose(Person who)
        {
            Close();
            if (chosen) { chosen.Mark(false); chosen.Chosen = false; }
            chosen = walkers.Find(w => w.Who == who); chosen.Mark(true); chosen.Chosen = true;
            Redraw();
            if (fitting) ShowFitting();
        }

        /// <summary>The chosen man walks where the player clicked. It costs no hours.</summary>
        void Come(Vector3 to, bool run = false)
        {
            if (night) return;
            if (chosen.Who.Doing != null || chosen.Gone) { Hud.Say(chosen.Who.Name + " ещё не вернулся. " + Others(0)); return; }
            if (chosen.AtChores) { Hud.Say(chosen.Who.Name + " сначала закончит дело"); return; }
            chosen.Come(to, run);
            var at = chosen.Goal; flag.transform.localPosition = new Vector3(at.x, Land.Height(at.x, at.z), at.z); flag.SetActive(true); flagLife = 1.4f;
        }

        /// <summary>A new body and face, different from everybody around.</summary>
        void NewFace(Person p)
        {
            p.Looks = Looks.Roll(looks, faces, p.Name == "Том" && p.Looks == null ? "african_american" : looks.Origin(faces), false, ranch.People.FindAll(o => o != p).ConvertAll(o => o.Looks));
        }

        /// <summary>A draft only: try the upgrades on before there is a workbench.</summary>
        void Fit(string what)
        {
            if (what == "open") { fitting = !fitting; if (fitting) ShowFitting(); else { Hud.CloseFitting(); Eye.ResetView(); } return; }
            var who = chosen.Who; var o = who.Outfit;
            if (who.IsOwner) return;
            if (what == "tough") o.Tough = !o.Tough; else if (what == "guard") o.Guard = !o.Guard; else if (what == "pouch") o.Pouch = !o.Pouch; else NewFace(who);
            chosen.Dress(); chosen.Mark(true); Redraw(); Hud.ShowFitting(who);
        }

        void ShowFitting()
        {
            Hud.ShowFitting(chosen.Who);
            if (chosen.Gone || chosen.AtChores) return;
            if (chosen.Rest != null) chosen.Come(chosen.Home);
            Eye.Follow = chosen.transform; Eye.Distance = 6.5f; Eye.Tilt = 18;
        }

        void Redraw()
        {
            string name = chosen.Who.Name;
            Hud.Refresh(ranch, chosen.Who);
            yard.ShowWood(ranch.Stock.wood);
            foreach (var p in yard.Places)
                if (p.GetComponent<TreeSpot>() is TreeSpot t && t) p.Title = t.By != null ? t.By + " сейчас срубит" : $"{name} срубит: +{ranch.Numbers.TreeWood} дерева, {ranch.Numbers.TreeHours} ч";
            yard.ShowWell(ranch.WellGrowing ? 1 + ranch.Numbers.WellDays - ranch.WellDaysLeft : 0, ranch.WellBuilt);
            if (open) Show(open);
        }

        void Open(Place p)
        {
            Close();
            if (p.GetComponent<TreeSpot>()) { Chop(p); return; }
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
            else if (p.Repair != null)
            {
                var job = ranch.RepairOf(p.Repair); int left = ranch.RepairDaysLeft(job.id);
                Hud.ShowRepair(ranch, p, left < 0 ? job.days : left, job.cost, left == 0 ? "сейчас починят" : left > 0 ? "чинится" : null, ranch.CanRepair(job.id), Free, who => MendHouse(who, p));
            }
            else if (p.GetComponent<Fence>() is Fence f && f) Hud.ShowRepair(ranch, p, 0, new Goods { wood = ranch.Numbers.FenceWood }, f.By != null ? f.By + " сейчас починит" : null, ranch.CanMendFence, Free, who => Mend(who, p));
            else Hud.AskWho(ranch, p, (who, job) => Send(who, job, p));
        }

        bool Free(Person who) => who.Doing == null && !walkers.Find(w => w.Who == who).Gone;

        void Dig()
        {
            if (!ranch.CanDigWell) return;
            ranch.DigWell();
            Hud.Say("Колодец копается сам, люди свободны");
            Redraw();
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
            man.Do(at, 1.35f, 1.8f, true, 5, () => tree.Hit(man.transform.position), () =>
            {
                ranch.Fell(tree.Number);
                tree.Fell(man.transform.position);
                Hud.Gained(who, "wood", ranch.Numbers.TreeWood);
                Redraw();
            });
            Redraw();
        }

        void Mend(Person who, Place p)
        {
            var fence = p.GetComponent<Fence>(); var man = walkers.Find(w => w.Who == who);
            if (fence.By != null || night) return;
            if (who.Doing != null || man.Gone) { Hud.Say(who.Name + " ещё не вернулся"); return; }
            if (!ranch.CanMendFence) return;
            ranch.MendFence();
            var at = p.transform.localPosition; fence.By = who.Name;
            Close();
            man.Do(at, 0.8f, 1.25f, false, 3, () => Bits.Throw(yard.transform, at + Vector3.up * 0.9f, 3, "#B9854F", 0.07f), fence.Mend);
            Redraw();
        }

        /// <summary>A part of the house: a small one is ready after a few blows, a big one after its days.</summary>
        void MendHouse(Person who, Place p)
        {
            var man = walkers.Find(w => w.Who == who); var part = yard.Broken[p.Repair];
            if (night || !ranch.CanRepair(p.Repair)) return;
            if (!Free(who)) { Hud.Say(who.Name + " ещё не вернулся"); return; }
            ranch.StartRepair(p.Repair); Close();
            var at = yard.transform.InverseTransformPoint(p.Centre); at.y = 0; bool now = ranch.RepairDaysLeft(p.Repair) == 0;
            man.Do(at, 0, 0.1f, false, 4, () => Bits.Throw(yard.transform, man.transform.position + man.transform.forward * 0.6f + Vector3.up * 0.9f, 3, "#B8674A", 0.06f), () => { if (now) part.Mend(); });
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
            foreach (string id in report.Mended) { yard.Broken[id].Mend(); Hud.Say("Готово: " + ranch.RepairOf(id).name.ToLower()); }
            SetSun(8);
            Redraw();
            Hud.DayDone(number, report);
            Hud.Dusk(false);
            yield return new WaitForSeconds(0.4f);
            night = false;
        }
    }
}
