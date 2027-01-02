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
            ranch = new RanchDay(DesignData.Load(), shots < 0 ? new System.Random() : new System.Random(3), "Otis", "Eli", "Tom");
            ranch.Stock.food = 9; ranch.Stock.water = 6;
            cam = Eye.GetComponent<Camera>();
            yard = new GameObject("Двор").AddComponent<Yard>();
            yard.Build(ranch.Numbers.Trees);
            ranch.Market = DesignData.Town(); ranch.Arms = DesignData.Arms(); foreach (var p in ranch.People) if (!p.IsOwner) p.Arm = "revolver"; // as the holsters show
            ranch.Cents = DesignData.FirstMoney();
            looks = DesignData.Looks(); faces = shots < 0 ? new System.Random() : new System.Random(11);
            ranch.Owner.Looks = Looks.Owner();
            foreach (var p in ranch.People) if (!p.IsOwner) NewFace(p);
            ranch.Hiring = new Hiring(ranch, DesignData.Hire(), looks, shots < 0 ? new System.Random() : new System.Random(5));
            var homes = new[] { new Vector3(-2.2f, 0, 1), new Vector3(1, 0, -1.5f), new Vector3(3.6f, 0, 0) };
            for (int i = 0; i < homes.Length; i++) { var w = Walker.Make(yard.transform, ranch.People[i], homes[i], yard.Paths); w.FindRest = yard.FreeRest; walkers.Add(w); }
            // The hired men are free in the morning: one lies in the grass, one cuts a stick on the log.
            walkers[1].StartResting(yard.Rests.Find(r => r.Kind == Rest.Way.Lie)); walkers[2].StartResting(yard.Rests[0]);
            foreach (var (id, part) in yard.Broken) part.Place.Title = ranch.RepairOf(id).name;
            town = Town.Build(ranch.Market, looks, ranch.Owner, new System.Random(4)); var all = new List<Place>(yard.Places); all.AddRange(town.Places);
            Hud.Build(ranch, all, () => Visit(false), EndDay, by => Eye.Spin(by), Press, Fit, () => showAll = showAll > 0 ? 0 : 6, ShowPlan, () => { if (Hud.Cooking) Close(); else Larder(); }, GoTo); Hud.Shops(town.Places, freshShops);
            flag = Shapes.Ring(yard.transform, Vector3.zero, 0.3f, "#FFD66B"); flag.SetActive(false);
            Hud.Say("Drag the ground to look around. Hold Option: everything you can use lights up");
            Choose(ranch.Owner);
            Redraw();
            SetSun(8);
            if (shots >= 0 && shots + 1 < args.Length) StartCoroutine(Shots(args[shots + 1]));
            int gallery = Array.IndexOf(args, "-gallery");
            if (gallery >= 0 && gallery + 1 < args.Length) StartCoroutine(Gallery(args[gallery + 1]));
        }

        void Update()
        {
            // The day is over when everybody is done: the sun goes by the hours of all together.
            float left = 0; foreach (var p in ranch.People) left += p.HoursLeft;
            if (!night) SetSun(Mathf.MoveTowards(sunHour, 8 + ranch.Numbers.HoursInDay - left / ranch.People.Count, Time.deltaTime * 2));
            if ((puff -= Time.deltaTime) < 0) { puff = 0.45f; Bits.Smoke(yard.transform, new Vector3(5.4f, 8.3f, 14.3f)); }
            chosen.Mark(!Eye.Follow); // beside him it is clear who is chosen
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
                    if (man && !walkers.Contains(man)) man = null; // a stranger in the town
                    if (!man) now = hit.collider.GetComponentInParent<Place>();
                    if (!man && !now && hit.collider.name == "Пол") ground = hit.point;
                }
                // Open on release: a panel opened on press would catch the same click with its buttons.
                if (mouse.leftButton.wasPressedThisFrame) { pressed = now; pressedMan = man; pressedYard = !ui; pressedAt = at; }
                if (mouse.leftButton.isPressed && pressedYard && (at - pressedAt).magnitude > Mathf.Max(8, Screen.height * 0.012f)) Eye.Dragging = true;
                if (mouse.leftButton.wasReleasedThisFrame && pressedYard && !Eye.Dragging && !ui && pressed == now && pressedMan == man) { if (man) Press(man.Who); else if (now) Open(now); else if (open) Close(); else if (ground != null) { Come(ground.Value, Time.unscaledTime - lastClick < 0.35f); lastClick = Time.unscaledTime; } }
                if (!mouse.leftButton.isPressed) Eye.Dragging = false;
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { if (!open && InTown) Visit(false); Close(); }
            if (man != hotMan) { if (hotMan) hotMan.Glow(false); hotMan = man; if (man) man.Glow(true); }
            if (now != hot) { if (hot) hot.Glow(hot == open); hot = now; if (hot) hot.Glow(true); }
            var keys = Keyboard.current; if (showAll > 0) showAll -= Time.deltaTime;
            ShowAll(showAll > 0 || keys != null && keys.altKey.isPressed && Application.isFocused); Beacons();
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
            foreach (var p in InTown ? town.Places : yard.Places)
            {
                bool lit = p == hot || p == open;
                if (on && !lit) { var c = p.GetComponentInChildren<Collider>(); lit = c && c.enabled && (p.Repair == null || Seen(p)); }
                if (lit != Outline.Lit(p)) p.Glow(lit);
            }
        }

        void LateUpdate() => Hud.PlaceLabels(cam, hot ? hot : open, Eye.Follow);

        void SetSun(float hour) { sunHour = hour; SetLight((hour - 8) / 12, Dusk(hour)); }
        /// <summary>After half past five it gets dark little by little: the lamps of the town are lit, but one still sees well.</summary>
        static float Dusk(float hour) => 0.27f * Mathf.SmoothStep(0, 1, (hour - 17.5f) / 2.5f);

        /// <summary>day goes from the morning 0 to the sunset 1, dark from the sunset 0 to the middle of the night 1.</summary>
        void SetLight(float day, float dark)
        {
            float e = day * day; bool moon = dark > 0.5f; float low = Mathf.Clamp01(dark * 2), high = Mathf.Clamp01(dark * 2 - 1);
            Sun.transform.rotation = moon ? Quaternion.Euler(38, -60, 0) : Quaternion.Euler(Mathf.Lerp(Mathf.Lerp(43, 12, e), 3, low), Mathf.Lerp(-45, 62, day), 0);
            Sun.color = moon ? Shapes.Hex("#8FB0F0") : Color.Lerp(Color.Lerp(Shapes.Hex("#FFE2BC"), Shapes.Hex("#FF9450"), e), Shapes.Hex("#FF5A2E"), low); Sun.intensity = moon ? high * 0.75f : Mathf.Lerp(2.5f, 1.7f, day) * (1 - low * low);
            // The sky, the light from it and the haze change together.
            Color Sky(string morning, string evening, string night1) => Color.Lerp(Color.Lerp(Shapes.Hex(morning), Shapes.Hex(evening), e), Shapes.Hex(night1), dark).linear;
            Shader.SetGlobalColor("_SkyTop", Sky("#7FA3C4", "#6A7296", "#141D3A")); Shader.SetGlobalColor("_SkyLow", Sky("#DCD8CB", "#D8AE96", "#2C3A5E")); Shader.SetGlobalColor("_SkyWarm", Sky("#F6E3BC", "#FFB26E", "#4A5E8C"));
            Color Around(float r, float g, float b, float r1, float g1, float b1, float n) => Color.Lerp(Color.Lerp(new Color(r, g, b), new Color(r1, g1, b1), day), new Color(n * 0.55f, n * 0.72f, n * 1.2f), dark);
            RenderSettings.ambientSkyColor = Around(0.48f, 0.53f, 0.63f, 0.5f, 0.48f, 0.66f, 0.3f); RenderSettings.ambientEquatorColor = Around(0.4f, 0.4f, 0.43f, 0.5f, 0.4f, 0.42f, 0.24f); RenderSettings.ambientGroundColor = Around(0.3f, 0.23f, 0.18f, 0.3f, 0.23f, 0.18f, 0.14f);
            Shader.SetGlobalFloat("_Dark", dark); yard.Dark(dark); if (town) town.Dark(dark);
        }

        /// <summary>The first press chooses a man, the second one brings the eye to him and then back.</summary>
        void Press(Person who)
        {
            bool near = Eye.Follow, same = chosen && chosen.Who == who;
            if (!same) Choose(who);
            if (fitting) return;
            if (InTown) Visit(false);
            if (near && same) Eye.ResetView(); else if (near || same) Near();
        }

        void Near()
        {
            Eye.Follow = chosen.transform; Eye.Distance = 4.2f; Eye.Tilt = 8; Eye.Front1 = Eye.Turn;
            if (!chosen.Lies) return;
            // A lying man is looked at from above and from the side of his feet, so that the face is seen and the grass does not hide him.
            Eye.Distance = 3.6f; Eye.Tilt = 40; float side = Mathf.DeltaAngle(chosen.transform.eulerAngles.y, Eye.Turn) < 0 ? -1 : 1; Eye.Turn = Eye.Turn + Mathf.DeltaAngle(Eye.Turn, chosen.transform.eulerAngles.y + 180 - side * 35); Eye.Front1 = Eye.Turn;
        }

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
            if (chosen.Who.Doing != null || chosen.Gone) { Hud.Say(chosen.Who.Name + " is not back yet. " + Others(0)); return; }
            if (chosen.AtChores) { Hud.Say(chosen.Who.Name + " will finish the work first"); return; }
            chosen.Come(to, run);
            var at = chosen.Goal; flag.transform.localPosition = new Vector3(at.x, Land.Height(at.x, at.z), at.z); flag.SetActive(true); flagLife = 1.4f;
        }

        /// <summary>A new body and face, different from everybody around.</summary>
        void NewFace(Person p)
        {
            p.Looks = Looks.Roll(looks, faces, p.Name == "Tom" && p.Looks == null ? "african_american" : looks.Origin(faces), false, ranch.People.FindAll(o => o != p).ConvertAll(o => o.Looks));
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
            Eye.Follow = chosen.transform; Eye.Distance = 6.5f; Eye.Tilt = 18; Eye.Front1 = Eye.Turn;
        }

        PlanView plan;

        /// <summary>The frames of all future buildings over the real yard, seen from above.</summary>
        void ShowPlan()
        {
            Close(); if (fitting) return;
            bool on = plan == null; Eye.High = on; if (on) plan = new PlanView(yard.transform, yard); else { plan.Remove(); plan = null; }
            Hud.ShowPlan(on ? plan.Names : null); Eye.ResetView(); if (on) { Eye.Look = new Vector3(-14, 0, -20); Eye.Turn = 0; Eye.Tilt = 64; Eye.Distance = 165; }
        }

        void Redraw()
        {
            string name = chosen.Who.Name;
            Hud.Refresh(ranch, chosen.Who);
            yard.ShowWood(ranch.Stock.wood);
            foreach (var p in yard.Places)
                if (p.GetComponent<TreeSpot>() is TreeSpot t && t) { var w = ranch.Numbers.Plants[t.Number]; p.Title = t.IsStone ? t.By != null ? t.By + " is on it" : $"{name} will quarry it: +{w.give} stone, {w.hours} h" : t.IsHerb ? t.By != null ? t.By + " is on it" : $"{name} will pick it: +{w.give} {w.name.ToLower()}" : t.By != null ? t.By + " is on it" : $"{name} will cut it: +{w.give} wood{(w.hours > 0 ? $", {w.hours} h" : "")}"; }
            yard.ShowWell(ranch.WellGrowing ? 1 + ranch.Numbers.WellDays - ranch.WellDaysLeft : 0, ranch.WellBuilt);
            if (open) Show(open); else if (Hud.Cooking) Larder();
        }

        /// <summary>A press on the food only shows how long it lasts. Supper is cooked from the stores by itself.</summary>
        void Larder() { if (night) return; if (open) Close(); Hud.ShowFood(ranch); }

        void Open(Place p)
        {
            Close();
            if (p.GetComponent<TreeSpot>()) { Chop(p); return; }
            if (p == yard.ToTown) { Visit(true); return; }
            open = p; p.Glow(true); if (p.Shop != null && freshShops.Remove(p.Shop.id)) Hud.Shops(town.Places, freshShops); Show(p);
        }

        void Close()
        {
            if (open) open.Glow(false);
            open = null;
            Hud.ClosePanel();
        }

        void Show(Place p)
        {
            if (p.Shop != null) Hud.ShowShop(ranch, p, (ware, n) => { for (int i = 0; i < n; i++) ranch.Buy(ware); if (n < 0) ranch.Sell(ware, -n); Redraw(); }, p.Shop.id == "saloon" ? Hire : null);
            else if (p == yard.Well) Hud.ShowWell(ranch, p, Dig);
            else if (p.Repair != null)
            {
                var job = ranch.RepairOf(p.Repair); int left = ranch.RepairDaysLeft(job.id);
                Hud.ShowRepair(ranch, p, left < 0 ? job.days : left, job.cost, left == 0 ? "about to be mended" : left > 0 ? "being mended" : null, ranch.CanRepair(job.id), Free, who => MendHouse(who, p));
            }
            else if (p.GetComponent<Fence>() is Fence f && f) Hud.ShowRepair(ranch, p, 0, new Goods { wood = ranch.Numbers.FenceWood }, f.By != null ? f.By + " is on it" : null, ranch.CanMendFence, Free, who => Mend(who, p));
            else Hud.AskWho(ranch, p, (who, job) => Send(who, job, p));
        }

        /// <summary>The new man waits for us in the yard. When the house is full he takes the place of another one, who leaves.</summary>
        void Hire(Person who, Person instead)
        {
            ranch.Hiring.Hire(who, instead); int i = ranch.People.IndexOf(who); var old = instead != null ? walkers.Find(w => w.Who == instead) : null;
            var fresh = Walker.Make(yard.transform, who, old ? old.Home : new Vector3(1 + i, 0, -1), yard.Paths); fresh.FindRest = yard.FreeRest;
            if (old) { bool was = chosen == old; walkers[walkers.IndexOf(old)] = fresh; if (was) { chosen = fresh; chosen.Chosen = true; } old.Leave(); } else walkers.Add(fresh);
            Hud.Team(ranch); Hud.Say(who.Name + (instead != null ? $" joins the ranch, {instead.Name} leaves" : " joins the ranch")); Redraw();
        }

        Town town;
        bool InTown => town.gameObject.activeSelf;

        /// <summary>Opens the town or comes back. Nobody walks there and it takes no hours.</summary>
        void Visit(bool go)
        {
            if (night || go == InTown) return;
            Close(); if (plan != null) ShowPlan(); if (fitting) Fit("open"); ShowAll(false); showAll = 0;
            town.gameObject.SetActive(go); Eye.Town = go; Eye.ResetView(); Eye.Snap(); Hud.Visit(go);
        }

        /// <summary>Opened, but the player has not come in yet.</summary>
        readonly HashSet<string> freshShops = new HashSet<string>();
        /// <summary>A shop that stood closed opens its doors. Chapters and orders will call this, no rule calls it yet.</summary>
        void OpenShop(string id)
        {
            var shop = ranch.Market.shops.Find(s => s.id == id); if (shop == null || !shop.closed) return; shop.closed = false; freshShops.Add(id);
            bool there = InTown; Close(); hot = null; ShowAll(false); foreach (var p in town.Places) p.Glow(false); town.gameObject.SetActive(false); Destroy(town.gameObject); town = Town.Build(ranch.Market, looks, ranch.Owner, new System.Random(4)); town.gameObject.SetActive(there);
            Hud.Shops(town.Places, freshShops); Hud.Say((shop.en ?? shop.name) + " is open now");
        }
        /// <summary>From the list of shops right to its door.</summary>
        void GoTo(Place p) { if (night) return; Close(); Eye.GoTo(p.Centre, 24); beacon = p; beaconLife = 2.5f; }
        Place beacon; float beaconLife;
        /// <summary>The line around the shop the player has come to, points at in the list, or has not seen open yet.</summary>
        void Beacons()
        {
            if (!InTown) return; beaconLife -= Time.deltaTime; bool every = showAll > 0 || allShown;
            foreach (var p in town.Places) { bool lit = p == hot || p == open || p == Hud.Pointed || p == beacon && beaconLife > 0 || freshShops.Contains(p.Shop.id); if (!every && lit != Outline.Lit(p)) p.Glow(lit); }
        }

        bool Free(Person who) => who.Doing == null && !walkers.Find(w => w.Who == who).Gone;

        void Dig()
        {
            if (!ranch.CanDigWell) return;
            ranch.DigWell();
            Hud.Say("The well digs itself, your people are free");
            Redraw();
        }

        bool ChosenIsHere()
        {
            if (night) return false;
            if (chosen.Who.Doing == null && !chosen.Gone) return true;
            Hud.Say(chosen.Who.Name + " is not back yet. " + Others(0));
            return false;
        }

        /// <summary>Who else is at home and has the hours.</summary>
        string Others(int hours)
        {
            var free = walkers.FindAll(w => w != chosen && w.Who.Doing == null && !w.Gone && w.Who.HoursLeft >= hours).ConvertAll(w => w.Who.Name);
            return free.Count > 0 ? "Choose another: " + string.Join(" or ", free) : "Nobody else is free";
        }

        void Chop(Place p)
        {
            var tree = p.GetComponent<TreeSpot>(); var man = chosen; var who = man.Who; var at = p.transform.localPosition;
            if (tree.By != null || !ChosenIsHere()) return;
            var no = ranch.CheckTree(who, tree.Number);
            if (no == Refusal.NoHours) Hud.Say($"{who.Name} has no time today, {who.HoursLeft} h left. {Others(ranch.Numbers.Plants[tree.Number].hours)}");
            if (no != Refusal.None) return;
            ranch.StartTree(who, tree.Number);
            tree.By = who.Name;
            bool big = tree.IsTree; var plant = ranch.Numbers.Plants[tree.Number];
            man.Do(at, big ? 1.35f : tree.IsStone ? 1.45f : 0.75f, big ? 1.8f : tree.IsStone ? 1.95f : 1.2f, tree.IsHerb ? "hands" : tree.IsStone ? "pick" : "axe", big || tree.IsStone ? 5 : tree.IsHerb ? 1 : 2, () => tree.Hit(man.transform.position), () =>
            {
                ranch.Fell(tree.Number);
                tree.Fell(man.transform.position);
                Hud.Gained(who, plant.item, plant.give);
                Redraw();
            });
            Redraw();
        }

        void Mend(Person who, Place p)
        {
            var fence = p.GetComponent<Fence>(); var man = walkers.Find(w => w.Who == who);
            if (fence.By != null || night) return;
            if (who.Doing != null || man.Gone) { Hud.Say(who.Name + " is not back yet"); return; }
            if (!ranch.CanMendFence) return;
            ranch.MendFence();
            var at = p.transform.localPosition; fence.By = who.Name;
            Close();
            man.Do(at, 0.8f, 1.25f, "hammer", 3, () => Bits.Throw(yard.transform, at + Vector3.up * 0.9f, 3, "#B9854F", 0.07f), fence.Mend);
            Redraw();
        }

        /// <summary>A part of the house: a small one is ready after a few blows, a big one after its days.</summary>
        void MendHouse(Person who, Place p)
        {
            var man = walkers.Find(w => w.Who == who); var part = yard.Broken[p.Repair];
            if (night || !ranch.CanRepair(p.Repair)) return;
            if (!Free(who)) { Hud.Say(who.Name + " is not back yet"); return; }
            ranch.StartRepair(p.Repair); Close();
            var at = yard.transform.InverseTransformPoint(p.Centre); at.y = 0; bool now = ranch.RepairDaysLeft(p.Repair) == 0;
            man.Do(at, 0, 0.1f, "hammer", 4, () => Bits.Throw(yard.transform, man.transform.position + man.transform.forward * 0.6f + Vector3.up * 0.9f, 3, "#B8674A", 0.06f), () => { if (now) part.Mend(); });
            Redraw();
        }

        void Send(Person who, Job job, Place place)
        {
            if (night) return;
            var walker = walkers.Find(w => w.Who == who);
            var no = ranch.Check(who, job);
            if (walker.AtChores) { Hud.Say(who.Name + " is still busy in the yard"); return; }
            if (no == Refusal.Busy || walker.Gone) { Hud.Say(who.Name + " is not back yet"); return; }
            if (no == Refusal.NoHours) { Hud.Say($"{who.Name} has no time today: {job.Hours} h needed, {who.HoursLeft} h left"); return; }
            ranch.Start(who, job);
            walker.Go(place, job.Id == "water", yard.BarrelSpot, () => { Back(ranch.Finish(who)); Redraw(); });
            Redraw();
        }

        void Back(Haul haul)
        {
            Hud.Returned(haul);
            if (haul.Find != null) yard.ShowFind(haul.Find.id);
        }

        void EndDay() { if (night) return; StartCoroutine(NightFalls()); }

        /// <summary>The sun sets, the lamp burns under the stars, the sun comes up: about five seconds, a press of the mouse makes it quick.</summary>
        IEnumerator NightFalls()
        {
            night = true; Close(); if (fitting) Fit("open"); if (Eye.Follow) Eye.ResetView();
            bool quick = false; float from = (sunHour - 8) / 12, dusk = Dusk(sunHour);
            IEnumerator Over(float seconds, System.Action<float> show)
            {
                for (float t = 0; t < seconds; t += Time.deltaTime * (quick ? 6 : 1)) { show(Mathf.SmoothStep(0, 1, t / seconds)); yield return null; if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) quick = true; }
                show(1);
            }
            yield return Over(1.3f * (1.2f - from), k => SetLight(Mathf.Lerp(from, 1, k), dusk));
            yield return Over(1.5f, k => SetLight(1, Mathf.Lerp(dusk, 1, k)));
            Hud.Dusk(true); yield return Over(0.35f, k => { });
            int number = ranch.Day;
            foreach (var w in walkers) { w.GoHomeNow(); w.gameObject.SetActive(false); }
            var report = ranch.EndDay();
            for (int i = 0; i < ranch.Growing.Length; i++) yard.Firewood[i].GetComponent<TreeSpot>().Grow(1 - ranch.Growing[i] / (float)ranch.Numbers.Plants[i].grow_days);
            foreach (var haul in report.Late) Back(haul);
            ranch.Hiring.Morning(); foreach (string id in report.Mended) { yard.Broken[id].Mend(); Hud.Say("Done: " + ranch.RepairOf(id).name.ToLower()); } if (report.Mended.Count > 0) yard.Wings.Look();
            Hud.Dusk(false); yield return Over(1.1f, k => { });
            foreach (var w in walkers) w.gameObject.SetActive(true);
            yield return Over(1.5f, k => SetLight(1 - k, 1 - k));
            SetSun(8);
            Redraw();
            Hud.DayDone(number, report);
            night = false;
        }
    }
}
