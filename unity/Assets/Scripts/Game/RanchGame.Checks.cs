using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Westward.Rules;

namespace Westward
{
    /// <summary>The self-playing checks. A player never sees them.</summary>
    public partial class RanchGame
    {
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
            // Its own mouse: the hand of the person at the computer and other windows must not disturb the check.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var hand = Mouse.current; var mouse = InputSystem.AddDevice<Mouse>("Проверка"); if (hand != null) InputSystem.DisableDevice(hand); mouse.MakeCurrent();
            void Look(MouseState s) => InputSystem.QueueStateEvent(mouse, s);
            Vector2 On(Place p) => cam.WorldToScreenPoint(p.Centre + Vector3.up * (p.Repair == null ? 0.9f : 0));
            IEnumerator Tap(Vector2 at)
            {
                // A few frames and a real moment for each step: two copies at once may be slow.
                IEnumerator Moment() { for (int i = 0; i < 2; i++) yield return null; yield return new WaitForSecondsRealtime(0.06f); yield return null; }
                Look(new MouseState { position = at }); yield return Moment();
                Look(new MouseState { position = at }.WithButton(MouseButton.Left)); yield return Moment();
                Look(new MouseState { position = at }); yield return Moment();
            }
            IEnumerator TapOn(string name) { if (Application.isFocused) yield return Tap(Hud.Spot(name)); else { Hud.Press(name); yield return null; yield return null; } }
            IEnumerator First()
            {
                yield return new WaitForSeconds(1);
                QualitySettings.vSyncCount = 0; int frames = Time.frameCount; float since = Time.realtimeSinceStartup;
                yield return new WaitForSeconds(2);
                Debug.Log($"SHOTS frames per second without limit: {(Time.frameCount - frames) / (Time.realtimeSinceStartup - since):0}");
                Application.targetFrameRate = 60; // without waiting for the screen: a covered window must not stop the check
                yield return Shot("morning");
                // A drag that starts on the sign turns the yard and opens nothing.
                var spot = On(P("Spring"));
                float turned = Eye.Turn; var looked = Eye.Look;
                for (int i = 0; i <= 12; i++)
                {
                    Look(new MouseState { position = spot + Vector2.left * i * 10, delta = Vector2.left * 10 }.WithButton(MouseButton.Left));
                    yield return null;
                }
                Look(new MouseState { position = spot + Vector2.left * 120 });
                yield return null; yield return null;
                Debug.Log($"SHOTS drag moves the camera by {(Eye.Look - looked).magnitude:0.0} m, turns by {Eye.Turn - turned:0}, opens: {(open ? open.Title : "nothing")}");
                Eye.ResetView(); yield return new WaitForSeconds(1); turned = Eye.Turn;
                yield return TapOn("turn");
                Debug.Log($"SHOTS button turns by {Eye.Turn - turned:0}");
                Eye.Look = new Vector3(30, 0, 0); Eye.Turn = 48; Eye.Tilt = 26; Eye.Distance = 48;
                yield return new WaitForSeconds(1);
                yield return Shot("stream-and-hills");
                Eye.ResetView();
                yield return new WaitForSeconds(1);
                foreach (var title in new[] { "Hills", "Coleman Creek", "Forest", "Spring" })
                {
                    yield return Tap(On(P(title)));
                    Debug.Log($"SHOTS click on {title} opens: {(open ? open.Title : "nothing")}, nobody sent: {ranch.People.TrueForAll(p => p.Doing == null)}");
                    if (title == "Coleman Creek") yield return Shot("window");
                }
                yield return TapOn("go-1");
                Debug.Log("SHOTS click on Eli gives: " + (Eli.Doing == null ? "nothing" : Eli.Doing.Name));
                Order(Tom, "Coleman Creek");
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
                yield return new WaitForSeconds(0.3f); yield return Shot("fence-no-wood"); int had = ranch.Stock.wood;
                yield return TapOn("go-0"); Debug.Log($"SHOTS fence without wood: window {(open ? open.Title : "none")}, says: {Hud.NewsText}, mending: {pieces[1].GetComponent<Fence>().By ?? "nobody"}, wood {had}");
                Close();
                Eye.Look = new Vector3(2, 0, 8); Eye.Distance = 34; yield return new WaitForSeconds(1);
                foreach (string id in new[] { "corner", "breach", "roof_corner", "roof_left", "window_0", "window_2", "door" })
                {
                    var part = yard.Broken[id].Place; yield return Tap(On(part)); yield return new WaitForSeconds(0.3f);
                    Debug.Log($"SHOTS house {id}: window {(open ? open.Title : "none")}"); if (id == "corner" || id == "roof_left" || id == "window_2") yield return Shot("house-" + id); Close();
                }
                ranch.Stock.clay += 8; foreach (string id in new[] { "breach", "corner" }) { Open(yard.Broken[id].Place); yield return new WaitForSeconds(0.2f); yield return TapOn("go-0"); }
                Time.timeScale = 4; for (int i = 0; i < 300 && walkers[0].AtChores; i++) yield return new WaitForSeconds(0.1f); Time.timeScale = 1;
                Debug.Log($"SHOTS wall: breach left {ranch.RepairDaysLeft("breach")} days, corner {ranch.RepairDaysLeft("corner")}, clay {ranch.Stock.clay}"); yield return Shot("breach-mended"); ranch.Stock.clay = 0;
                showAll = 2; yield return new WaitForSeconds(0.5f); yield return Shot("everything-glows");
            }
            IEnumerator Woods()
            {
                var tree = yard.Firewood[0]; int free = Owner.HoursLeft; var pieces = yard.Places.FindAll(p => p.GetComponent<Fence>()); Eye.Distance = 26;
                Eye.Look = tree.transform.position; yield return new WaitForSeconds(1);
                Look(new MouseState { position = On(tree) });
                yield return new WaitForSeconds(0.3f);
                yield return Shot("tree-label");
                int wood = ranch.Stock.wood;
                yield return Tap(On(tree)); yield return Tap(On(tree));
                Time.timeScale = 2; for (int i = 0; i < 400 && ranch.Stock.wood == wood; i++) { if (i == 70) yield return Shot("chopping"); yield return new WaitForSeconds(0.1f); }
                Time.timeScale = 1; yield return new WaitForSeconds(0.85f);
                yield return Shot("falling");
                yield return new WaitForSeconds(2);
                Debug.Log($"SHOTS one tree gives {ranch.Stock.wood - wood} wood for {free - Owner.HoursLeft} h");
                foreach (int i in new[] { ranch.Numbers.Trees + 1, ranch.Numbers.Trees + 10, ranch.Numbers.Trees + 19 })
                {
                    var plant = yard.Firewood[i]; Eye.Look = plant.transform.position; Eye.Distance = 14; yield return new WaitForSeconds(1); Look(new MouseState { position = cam.WorldToScreenPoint(plant.Centre) }); yield return new WaitForSeconds(0.2f); yield return Shot("plant-label"); string title = plant.Title; yield return Tap(cam.WorldToScreenPoint(plant.Centre));
                    Time.timeScale = 3; for (int q = 0; q < 400 && walkers[0].Walks; q++) yield return null; Time.timeScale = 1; yield return new WaitForSeconds(0.45f); yield return Shot("plant-taken"); for (int q = 0; q < 60 && walkers[0].AtChores; q++) yield return new WaitForSeconds(0.1f);
                    Debug.Log($"SHOTS {title}: wood {ranch.Stock.wood}, yarrow {ranch.Stock.yarrow}, hours {Owner.HoursLeft}, stone {ranch.Stock.stone}, grows {ranch.Growing[i]} days");
                }
                Eye.Look = tree.transform.position; Eye.Distance = 26; yield return new WaitForSeconds(1);
                yield return Tap(On(pieces[1])); yield return new WaitForSeconds(0.3f); yield return Shot("fence-window"); yield return TapOn("go-0");
                yield return Tap(On(pieces[0])); yield return new WaitForSeconds(0.3f); yield return TapOn("go-0");
                yield return Tap(On(pieces[1])); yield return new WaitForSeconds(0.3f); Close();
                Debug.Log($"SHOTS two pieces ordered, wood={ranch.Stock.wood}, at work: {walkers[0].AtChores}, hours={Owner.HoursLeft}");
                // He comes back from the far rocks, and the fence has to be walked around through the gates.
                Time.timeScale = 6; bool seen = false;
                for (int i = 0; i < 700 && walkers[0].AtChores; i++) { if (!seen && !walkers[0].Walks && i > 20) { seen = true; Time.timeScale = 1; yield return Shot("mending"); Time.timeScale = 6; } yield return new WaitForSeconds(0.1f); }
                yield return new WaitForSeconds(0.6f);
                Time.timeScale = 1;
                yield return Shot("fence-mended");
                Eye.ResetView();
                yield return new WaitForSeconds(1);
                // A click on the ground: he goes there, around things, and spends no hours.
                Vector2 Ground(float x, float z) => cam.WorldToScreenPoint(yard.transform.TransformPoint(new Vector3(x, Land.Height(x, z), z)));
                int before = Owner.HoursLeft; var me = walkers[0];
                foreach (var to in new[] { new Vector3(4, 0, -5), new Vector3(-3, 0, -4) })
                {
                    yield return Tap(Ground(to.x, to.z)); bool went = me.Walks; if (!went) Debug.Log($"SHOTS no walk: {(Physics.Raycast(cam.ScreenPointToRay(Mouse.current.position.ReadValue()), out var what, 300) ? what.collider.name + " of " + what.collider.transform.parent?.name : "nothing")}, chores {me.AtChores}, open {(open ? open.Title : "none")}"); if (to.x > 0) { yield return new WaitForSeconds(0.4f); yield return Shot("goes-where-clicked"); }
                    Time.timeScale = 3; for (int i = 0; i < 200 && me.Walks; i++) yield return new WaitForSeconds(0.1f); Time.timeScale = 1;
                    var gap = me.transform.localPosition - to; gap.y = 0;
                    Debug.Log($"SHOTS click on ground {to}: went {went}, missed by {gap.magnitude:0.0} m, hours spent {before - Owner.HoursLeft}");
                }
            }
            // The whole fence is new: he must go out on every side, and only through the gates. Then the speed of the town.
            IEnumerator Gates()
            {
                var me = walkers[0]; var gates = new System.Collections.Generic.List<Fence>();
                foreach (var p in yard.Places) if (p.GetComponent<Fence>() is Fence f && f) { f.Mend(); if (f.IsGate) gates.Add(f); }
                yield return new WaitForSeconds(1); Eye.Distance = 50; yield return new WaitForSeconds(1); yield return Shot("whole-fence"); Eye.ResetView();
                Time.timeScale = 5;
                foreach (var to in new[] { new Vector3(0, 0, -18), new Vector3(-22, 0, -2), new Vector3(24, 0, -10), new Vector3(24, 0, 7), new Vector3(12, 0, 26) })
                    foreach (var goal in new[] { to, new Vector3(0, 0, -2) })
                    {
                        me.Come(goal); int across = 0, through = 0; var last = me.transform.localPosition; bool shot = false; float since = Time.time;
                        while (me.Walks && Time.time - since < 90)
                        {
                            yield return null; var now = me.transform.localPosition; bool In(Vector3 q) => q.x > -19 && q.x < 21.5f && q.z > -14 && q.z < 23.5f;
                            var gate = gates.Find(g => { var d = g.transform.localPosition - now; d.y = 0; return d.magnitude < 2.6f; });
                            if (In(now) != In(last)) { if (gate) through++; else across++; if (gate && !shot && goal.z < -15) { shot = true; Time.timeScale = 1; Eye.Look = me.transform.position; Eye.Distance = 14; yield return new WaitForSeconds(0.2f); yield return Shot("through-the-gate"); Time.timeScale = 5; } }
                            last = now;
                        }
                        var gap = me.transform.localPosition - goal; gap.y = 0; Debug.Log($"SHOTS gates to {goal}: through gates {through}, through boards {across}, missed by {gap.magnitude:0.0} m");
                    }
                Time.timeScale = 1; QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
                IEnumerator Speed(string what) { yield return new WaitForSeconds(1.5f); int frames = Time.frameCount; float from = Time.realtimeSinceStartup; yield return new WaitForSeconds(3); Debug.Log($"SHOTS speed {what}: {(Time.frameCount - frames) / (Time.realtimeSinceStartup - from):0}"); }
                Eye.ResetView(); yield return Speed("ranch"); Visit(true); yield return Speed("town"); Eye.Distance = 50; yield return Speed("town from afar");
            }
            IEnumerator Near()
            {
                var me = walkers[0]; Time.timeScale = 3; me.Come(new Vector3(0, 0, 21)); int through = 0;
                for (int i = 0; i < 3000 && me.Walks; i++) { if (!yard.Paths.Free(me.transform.localPosition)) through++; yield return null; }
                Debug.Log($"SHOTS behind the house: stands at {me.transform.localPosition}, frames inside walls {through}");
                me.Come(new Vector3(0, 0, -2)); while (me.Walks) yield return null; Time.timeScale = 1;
                // The owner is already chosen: one press on him brings the eye near, the next one back.
                Vector2 Body(Walker w) => cam.WorldToScreenPoint(w.transform.position + Vector3.up * 1.2f);
                yield return Tap(Body(me)); yield return new WaitForSeconds(1.5f); yield return Shot("owner-near");
                Debug.Log($"SHOTS press on the owner: near {Eye.Follow == me.transform}, distance {Eye.Distance:0.0}");
                yield return Tap(Body(me)); yield return new WaitForSeconds(1.5f); Debug.Log($"SHOTS second press: far {!Eye.Follow}, distance {Eye.Distance:0}");
                yield return TapOn("plan"); yield return new WaitForSeconds(1.2f); yield return Shot("plan"); yield return TapOn("plan"); yield return new WaitForSeconds(0.8f);
                walkers[1].StartResting(yard.Rests.Find(x => x.Kind == Rest.Way.Lie)); Press(Eli); Press(Eli); yield return new WaitForSeconds(1.5f); yield return Shot("lying-near"); Eye.ResetView(); Choose(Owner); yield return new WaitForSeconds(1);
                yield return TapOn("card-0"); yield return new WaitForSeconds(1); Debug.Log($"SHOTS press on his card: near {Eye.Follow == me.transform}"); Eye.ResetView(); yield return new WaitForSeconds(1);
            }
            // The town as the player sees it: the camera is never moved here.
            IEnumerator Shops()
            {
                Place T(string id) => town.Places.Find(x => x.Shop.id == id);
                yield return Tap(On(P("Campo"))); yield return new WaitForSeconds(1.5f); yield return Shot("town"); Debug.Log($"SHOTS press on the signpost: in the town {InTown}, money {ranch.Cents}");
                ranch.Stock.wood = 4; Redraw();
                // The middle of what is seen of this house, and how many points of the screen belong to it.
                (Vector2 at, int seen) Seen(string id)
                {
                    var mine = new System.Collections.Generic.List<Vector2>(); const int step = 12;
                    for (int x = step; x < Screen.width; x += step) for (int y = step; y < Screen.height; y += step) { var q = new Vector2(x, y); if (!Hud.OverUi(q) && Physics.Raycast(cam.ScreenPointToRay(q), out var hit, 300) && hit.collider.GetComponentInParent<Place>() == T(id)) mine.Add(q); }
                    if (mine.Count == 0) return (Vector2.zero, 0); var mid = Vector2.zero; foreach (var q in mine) mid += q / mine.Count; var best = mine[0]; foreach (var q in mine) if ((q - mid).sqrMagnitude < (best - mid).sqrMagnitude) best = q; return (best, mine.Count * step * step);
                }
                IEnumerator Visit(string id) { var (at, seen) = Seen(id); yield return Tap(at); yield return new WaitForSeconds(0.4f); Debug.Log($"SHOTS press on {id}: opens {(open ? open.Title : "nothing")}, right {open == T(id)}, seen {seen} points"); }
                foreach (string id in new[] { "mason", "smith", "bank", "saloon", "grocery", "chemist", "guns", "tanner" }) { yield return Visit(id); Close(); yield return null; }
                yield return Visit("carpenter"); yield return new WaitForSeconds(0.4f); yield return Shot("shop"); int wasWood = ranch.Stock.wood;
                yield return TapOn("tab-sell"); yield return new WaitForSeconds(0.2f); yield return TapOn("ware-wood"); yield return new WaitForSeconds(0.2f); yield return TapOn("more"); yield return new WaitForSeconds(0.2f); yield return Shot("shop-sell"); yield return TapOn("deal"); int asked = ranch.Stock.wood; yield return TapOn("deal"); yield return new WaitForSeconds(0.3f); Debug.Log($"SHOTS sells wood: {wasWood} -> after the first press {asked} -> after the second {ranch.Stock.wood}, money {ranch.Cents}"); Close();
                // The gun shop: the numbers of a rifle next to the revolver of Eli, then next to the rifle that lies on the ranch.
                ranch.Chest["rifle"] = 1; yield return Visit("guns"); Debug.Log($"SHOTS gun shop: window {(open ? open.Title : "none")}, under the mouse {(Physics.Raycast(cam.ScreenPointToRay(Mouse.current.position.ReadValue()), out var what, 300) ? what.collider.name + " of " + what.collider.transform.parent?.name : "nothing")}, screen {Hud.OverUi(Mouse.current.position.ReadValue())}"); yield return Shot("arms"); yield return TapOn("ware-rifle"); yield return new WaitForSeconds(0.3f); yield return Shot("arm-rifle"); yield return TapOn("ware-shotgun"); yield return null; yield return TapOn("chip-rifle"); yield return new WaitForSeconds(0.3f); yield return Shot("arm-shotgun"); ranch.Chest.Remove("rifle"); Close();
                yield return Visit("market"); yield return Shot("shop-market"); yield return TapOn("ware-eggs"); yield return new WaitForSeconds(0.2f); Look(new MouseState { position = Hud.Spot("ware-corn") }); yield return new WaitForSeconds(0.3f); yield return Shot("shop-tip"); yield return TapOn("deal"); yield return null; Debug.Log($"SHOTS buys eggs: has {ranch.Owned("eggs")}, money {ranch.Cents}"); Close();
                // The saloon: the tab with the people, both beds are taken, so the new one comes instead of Eli after a second press.
                int had = ranch.Cents; ranch.Cents = 50000; Redraw(); yield return Visit("saloon"); Debug.Log($"SHOTS saloon: window {(open ? open.Title : "none")}");
                yield return TapOn("tab-hire"); yield return new WaitForSeconds(0.3f); yield return Shot("hire"); var guests = ranch.Hiring.Waiting.ToArray(); yield return TapOn("guest-1"); yield return new WaitForSeconds(0.2f); yield return TapOn("guest-0"); yield return new WaitForSeconds(0.2f);
                int bill = ranch.Hiring.Price(guests[0]); yield return TapOn("deal"); bool early = ranch.People.Contains(guests[0]); yield return new WaitForSeconds(0.2f); yield return Shot("hire-sure"); yield return TapOn("deal"); yield return new WaitForSeconds(0.5f); yield return Shot("hired");
                Debug.Log($"SHOTS hires {guests[0].Name}: after the first press {early}, after the second {ranch.People.Contains(guests[0])}, Eli left {!ranch.People.Contains(Eli)}, paid {50000 - ranch.Cents} of {bill}, walkers {walkers.Count}, people {ranch.People.Count}"); Close(); ranch.Cents = had; Redraw();
                Eye.ResetView(); yield return new WaitForSeconds(0.9f); SetSun(20); yield return new WaitForSeconds(0.5f); yield return Shot("town-evening"); SetSun(8);
                yield return TapOn("back"); yield return new WaitForSeconds(1); Debug.Log($"SHOTS back on the ranch: {!InTown}");
            }
            // Parts that run side by side, -shops is the town: the yard, -woods is trees, plants and the fence, -near is the eye and the plan, -later starts from the clothes.
            bool Part(string key) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), key) >= 0;
            if (Part("-gates")) { yield return new WaitForSeconds(1); n = 70; yield return Gates(); Application.Quit(); yield break; }
            if (Part("-woods")) { yield return new WaitForSeconds(1); Application.targetFrameRate = 60; n = 50; yield return Woods(); Application.Quit(); yield break; }
            if (Part("-shops")) { yield return new WaitForSeconds(1); Application.targetFrameRate = 60; n = 80; yield return Shops(); Application.Quit(); yield break; }
            if (Part("-near")) { yield return new WaitForSeconds(1); Application.targetFrameRate = 60; n = 21; yield return Near(); Application.Quit(); yield break; }
            if (Part("-later")) { yield return new WaitForSeconds(1); QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; n = 30; }
            else { yield return First(); Application.Quit(); yield break; }
            int wood;
            // Upgrades on the clothes, on and off.
            Choose(Eli);
            yield return TapOn("fit"); yield return new WaitForSeconds(1.5f);
            foreach (var part in new[] { "tough", "pouch", "guard" }) yield return TapOn("fit-" + part);
            Time.timeScale = 3; while (chosen.Walks) yield return null; Time.timeScale = 1; yield return new WaitForSeconds(1); yield return Shot("fitting");
            var o = chosen.Who.Outfit; string face = chosen.Who.Looks.HairColour + chosen.Who.Looks.Height;
            yield return TapOn("fit-face");
            Debug.Log($"SHOTS fitting {chosen.Who.Name}: {o.Tough} {o.Pouch} {o.Guard}, new face {face != chosen.Who.Looks.HairColour + chosen.Who.Looks.Height}");
            foreach (var part in new[] { "tough", "pouch", "guard" }) yield return TapOn("fit-" + part);
            yield return TapOn("fit"); Choose(Owner);
            yield return new WaitForSeconds(1);
            // The free ones find a rest by themselves.
            Time.timeScale = 10; yield return new WaitForSeconds(60); Time.timeScale = 1;
            Debug.Log($"SHOTS resting: {string.Join(", ", walkers.ConvertAll(w => w.Who.Name + " " + (w.Rest == null ? "stands" : w.Rest.Kind.ToString())))}");
            yield return Shot("rest");
            // The owner spends all his hours, then the others are chosen: one by the card, one by the figure.
            foreach (int i in new[] { 5, 6, 7, 8, 9 }) Chop(yard.Firewood[i]);
            yield return Tap(On(yard.Firewood[1]));
            Debug.Log($"SHOTS tired owner: hours={Owner.HoursLeft}, says: {Hud.NewsText}");
            yield return TapOn("card-1");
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
            Time.timeScale = 4; for (int i = 0; i < 300 && (walkers[1].AtChores || walkers[2].AtChores); i++) yield return new WaitForSeconds(0.2f); Time.timeScale = 1;
            Debug.Log($"SHOTS Eli and Tom are done: {!walkers[1].AtChores && !walkers[2].AtChores}, wood {wood} -> {ranch.Stock.wood}");
            yield return TapOn("end");
            yield return new WaitForSeconds(2.9f); yield return Shot("sunset"); yield return new WaitForSeconds(0.9f); yield return Shot("night"); while (night) yield return null;
            Debug.Log($"SHOTS click on end of day: day {ranch.Day}, says: {Hud.NewsText}");
            yield return Shot("day-done");
            for (int d = 0; d < 9 && !ranch.WellBuilt; d++)
            {
                if (ranch.CanDigWell) { Open(yard.Well); yield return Shot("well"); yield return TapOn("build"); Debug.Log("SHOTS click on build: " + ranch.WellGrowing); Close(); }
                Order(Eli, ranch.Stock.stone < 8 ? "Hills" : "Forest");
                Order(Tom, ranch.Stock.clay < 6 ? "Coleman Creek" : ranch.Stock.stone < 8 ? "Hills" : "Forest");
                if (ranch.Stock.water < 6) Order(Owner, "Spring"); else if (d < 8) { Choose(Owner); Chop(yard.Firewood[1 + d]); }
                EndDay(); Time.timeScale = 4; while (night) yield return null; Time.timeScale = 1;
                Debug.Log($"SHOTS morning {ranch.Day} food={ranch.Stock.food} water={ranch.Stock.water} wood={ranch.Stock.wood} clay={ranch.Stock.clay} stone={ranch.Stock.stone} hide={ranch.Stock.hide} well={ranch.WellBuilt}, says: {Hud.NewsText}");
            }
            foreach (var job in ranch.Numbers.Jobs) foreach (var f in job.Finds) yard.ShowFind(f.id);
            Eye.Look = new Vector3(0, 0, 4); Eye.Distance = 24; Eye.Turn = -10; Eye.Tilt = 30; foreach (var l in walkers) l.transform.localRotation = Quaternion.Euler(0, 190, 0);
            yield return new WaitForSeconds(1);
            yield return Shot("porch-with-everything");
            yield return new WaitForSeconds(0.5f);
            Application.Quit();
        }

        /// <summary>Pictures of many different people, of every movement step by step, of the upgrades and of all pastimes.</summary>
        IEnumerator Gallery(string folder)
        {
            Directory.CreateDirectory(folder); int n = 0; Hud.Hide(); Eye.enabled = false; bool moves = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-moves") >= 0, people = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-people") >= 0;
            foreach (var w in walkers) w.gameObject.SetActive(false);
            IEnumerator Shot(string name, Vector3 at, float turn, float tilt, float far)
            {
                Eye.transform.rotation = Quaternion.Euler(tilt, turn, 0); Eye.transform.position = at - Eye.transform.forward * far;
                yield return new WaitForSeconds(0.25f); yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{++n:00}-{name}.png")); yield return null; yield return null;
            }
            IEnumerator Town1() { town.gameObject.SetActive(true); yield return new WaitForSeconds(0.3f); var t0 = Town.At; yield return new WaitForSeconds(2); yield return Shot("town", t0 + new Vector3(1.2f, 0, 0.6f), 0, 40, 67); foreach (var (id, dist) in new[] { ("mason", 20f), ("smith", 18), ("bank", 22), ("saloon", 24), ("carpenter", 20), ("tanner", 20), ("grocery", 20), ("chemist", 20), ("guns", 20), ("market", 17) }) { var one = town.Places.Find(x => x.Shop.id == id); yield return Shot("town-" + id, one.transform.position + Vector3.up * 2.6f, id == "market" ? 0 : Mathf.DeltaAngle(0, one.transform.eulerAngles.y) * 0.8f, 24, dist * 0.85f); } yield return Shot("town-church", t0 + new Vector3(0, 5, 11), 0, 18, 34); var women = town.Women(); for (int i = 0; i < women.Count; i++) yield return Shot("town-woman" + i, women[i].position + Vector3.up * 0.9f, women[i].eulerAngles.y + 155, 12, 5); foreach (var (c, number) in town.Carts()) yield return Shot("town-cart" + number, c.position + Vector3.up, c.eulerAngles.y + 128, 30, 11); var lit = town.Places.Find(x => x.Shop.id == "grocery"); lit.Glow(true); yield return Shot("town-lit", t0 + new Vector3(18, 2, -4), 20, 30, 26); lit.Glow(false); town.gameObject.SetActive(false); }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-town") >= 0) { Hud.Hide(); yield return new WaitForSeconds(1); yield return Town1(); Application.Quit(); yield break; }
            var show = Shapes.Group("Показ", yard.transform, Vector3.zero);
            Walker One(Looks l, Outfit o, Vector3 at, bool owner = false)
            {
                var w = Walker.Make(show, new Person { Name = "Показ" + show.childCount, IsOwner = owner, Looks = l, Outfit = o }, at, yard.Paths); w.Chosen = true; return w;
            }
            void Clear() { foreach (Transform t in show) { t.gameObject.SetActive(false); Destroy(t.gameObject); } }
            // A row of the owners (or of fat men), each in his own moment.
            IEnumerator Row(string name, float turn, bool owner, params System.Func<Build, Stance>[] all)
            {
                var fat = new Looks { Height = 1, Girth = 1.5f, Age = "middle", Skin = "#D9A27C", HairColour = "#5A3A24", Scarf = "#A33B2A", Face = 77 };
                for (int i = 0; i < all.Length; i++) { var w = One(owner ? Looks.Owner() : fat, new Outfit(), new Vector3((i - (all.Length - 1) / 2f) * 1.25f, 0, -4), owner); w.transform.localRotation = Quaternion.Euler(0, turn, 0); w.Freeze(all[i]); }
                yield return Shot(name, new Vector3(0, 0.95f, -4), 0, 5, all.Length * 1.27f); Clear();
            }
            System.Func<Build, Stance> Gesture(int what) => b => { for (float t = 0; t < 900; t += 0.25f) if (Stance.Doing(t, 0) == what && Mathf.Repeat(t, 8.5f) > (what == 6 ? 1.9f : 1.6f)) return Stance.Stand(t, 0, b); return default; };
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-corner") >= 0)
            {
                // The trial corner of the yard: as the player sees it, nearer, and beside the barrels.
                yield return Shot("corner-far", new Vector3(-2, 1, 5), -28, 34, 26); yield return Shot("corner", new Vector3(-3.4f, 1.2f, 5), -24, 20, 11); yield return Shot("corner-barrels", new Vector3(-5.2f, 0.8f, 5), -32, 20, 4.6f); yield return Shot("corner-porch", new Vector3(-0.6f, 1.3f, 5), 28, 14, 6.5f);
                yield return Shot("yard", new Vector3(5.6f, 1, 2.8f), -28, 40, 58); yield return Shot("ruin", new Vector3(5.5f, 2, 7), -32, 30, 17); yield return Shot("breach", new Vector3(7.6f, 1.4f, 6.5f), -30, 16, 8.5f); yield return Shot("back", new Vector3(0, 2, 12), 150, 32, 30); yield return Shot("cliffs", new Vector3(30, 2, 10), 50, 30, 40);
                // What glows under the mouse.
                IEnumerator Lit(string name, Vector3 at, float turn, float tilt, float far, params string[] ids) { foreach (string id in ids) yard.Broken[id].Place.Glow(true); yield return Shot(name, at, turn, tilt, far); foreach (string id in ids) yard.Broken[id].Place.Glow(false); }
                yield return Lit("lit-corner", new Vector3(5.5f, 2, 7), -32, 30, 17, "corner"); yield return Lit("lit-roof", new Vector3(2, 4, 8), -28, 36, 24, "roof_left"); yield return Lit("lit-window", new Vector3(-4, 1.8f, 6), -10, 20, 11, "window_0", "door");
                var near = One(Looks.Owner(), new Outfit(), new Vector3(0, 0, -4), true); near.Chosen = false; near.Glow(true); yard.Firewood[0].Glow(true); yard.Places.Find(x => x.GetComponent<Fence>()).Glow(true); yield return Shot("lit-man", new Vector3(0, 1, -4), -20, 22, 7);
                Eye.Look = new Vector3(1, 0, 3); showAll = 9; yield return null; yield return Shot("lit-all", new Vector3(1, 1, 3), -28, 40, 50); showAll = 0; near.Glow(false); Clear();
                yield return Shot("valley", new Vector3(-4, 0, -6), -28, 42, 90); yield return Shot("meadow", new Vector3(-34, 0, -30), -30, 36, 70); yield return Shot("groves", new Vector3(-36, 0, 10), -28, 36, 48); yield return Shot("water", new Vector3(41, 0, -24), 24, 30, 24); foreach (var vein in yard.Firewood.FindAll(x => x.GetComponent<TreeSpot>().IsStone)) yield return Shot("vein", vein.transform.position + Vector3.up * 1.1f, vein.transform.eulerAngles.y + 205, 12, 6); yield return Shot("spring", new Vector3(15, 0, 32), -12, 30, 24); yield return Shot("cave", new Vector3(13.4f, 1, 47), -10, 22, 13); foreach (var p in yard.Places) if (p.GetComponent<Fence>() is Fence mended && mended) mended.Mend(); yield return new WaitForSeconds(0.7f); yield return Shot("fence-all", new Vector3(1, 0, 4), -28, 42, 62); yield return Shot("gate", new Vector3(0.4f, 1, -14), -32, 20, 10); yield return Shot("wicket", new Vector3(12.1f, 1, 23.5f), -24, 20, 9); Time.maximumDeltaTime = 9; Time.timeScale = 90; yield return new WaitForSecondsRealtime(4); Time.timeScale = 1; Time.maximumDeltaTime = 0.1f; yield return Shot("water-late", new Vector3(41, 0, -24), 24, 30, 24);
                yield return Town1();
                yield return Shot("dooryard", new Vector3(0, 0, -4), -28, 34, 24); yield return Shot("tools", new Vector3(6.6f, 0.6f, -6.2f), -30, 18, 6); yield return Shot("flowers", new Vector3(-8, 0, -18), -20, 24, 12);
                foreach (var (name, make) in new (string, System.Action<Vector3, int>)[] { ("trees-near", (at, i) => { if (i == 0) Plants.Fir(show, at, 1, 1); else if (i == 1) Plants.Pine(show, at, 0.9f, 1); else if (i == 2) Plants.Aspen(show, at, 1, 1); else if (i == 3) Plants.Cottonwood(show, at, 1, 1); else Plants.Juniper(show, at, 1.4f, 1); }) }) { for (int i = 0; i < 5; i++) make(new Vector3(-9 + i * 4.6f, 0, -27), i); yield return Shot(name, new Vector3(0, 3.2f, -27), 0, 6, 27); Clear(); }
                Application.Quit(); yield break;
            }
            if (moves || !people)
            {
                yield return Row("gestures", 180, true, Gesture(0), Gesture(2), Gesture(4), Gesture(5), Gesture(6), Gesture(7)); yield return Row("gestures-side", 125, true, Gesture(0), Gesture(2), Gesture(4), Gesture(5), Gesture(6), Gesture(7)); yield return Row("gestures-fat", 180, false, Gesture(0), Gesture(2), Gesture(4), Gesture(3), Gesture(6), Gesture(7));
                System.Func<Build, Stance> Go(int i, float fast) => b => Stance.Walk(i / 8f, fast, Mathf.Lerp(1.4f, 2.75f, fast), false, b); var steps = new System.Func<Build, Stance>[8];
                foreach (float fast in new[] { 0f, 1f }) { for (int i = 0; i < 8; i++) steps[i] = Go(i, fast); yield return Row(fast > 0 ? "run" : "walk", 90, true, steps); }
                for (int i = 0; i < 8; i++) { float k = new[] { 0, 0.2f, 0.36f, 0.5f, 0.66f, 0.85f, 0.94f, 0.999f }[i]; steps[i] = b => Stance.Chop(k, b); }
                yield return Row("chop", 180, true, steps); yield return Row("chop-side", 90, true, steps);
                yield return Row("work", 135, true, b => Stance.Nail(0.62f, b), b => Stance.Nail(0.999f, b), b => Stance.Walk(0.1f, 0.5f, 2, true, b), b => Stance.Walk(0.1f, 1, 2.7f, false, b).ToolOnShoulder(), b => Stance.Walk(0.4f, 0.6f, 2, false, b).SackOnShoulder());
                foreach (var way in new[] { Rest.Way.Whittle, Rest.Way.Doze, Rest.Way.Lie }) { var rest = yard.Rests.Find(r => r.Kind == way); var w = One(Looks.Owner(), new Outfit(), rest.At, true); w.StartResting(rest); yield return Shot(way.ToString(), rest.At + Vector3.up * 0.5f, way == Rest.Way.Lie ? rest.Turn + 125 : 28, 22, 3.6f); w.gameObject.SetActive(false); }
                { var trunk = yard.Firewood[0].transform.localPosition; var w = One(Looks.Owner(), new Outfit(), trunk + new Vector3(1.6f, 0, 0), true); w.Do(trunk, 1.35f, 1.8f, "axe", 50, () => { }, () => { }); yield return new WaitForSeconds(0.45f); for (int i = 0; i < 2; i++) yield return Shot("chop-tree", w.transform.position + Vector3.up, 205, 10, 4); Clear(); }
            }
            if (moves)
            {
                // Hands from near: on the clothes, not in them; fists around the things.
                var thin = new Looks { Height = 1, Girth = 0.82f, Age = "young", Skin = "#E2B08C", HairColour = "#5A3A24", Scarf = "#8C5A78", Face = 5 }; var fat = new Looks { Height = 1, Girth = 1.5f, Age = "middle", Skin = "#D9A27C", HairColour = "#5A3A24", Scarf = "#A33B2A", Face = 77 };
                foreach (int what in new[] { 2, 0 })
                {
                    int i = 0; foreach (var l in new[] { Looks.Owner(), thin, fat }) { var w = One(l, new Outfit(), new Vector3((i++ - 1) * 0.95f, 0, -4), i == 1); w.transform.localRotation = Quaternion.Euler(0, 165, 0); w.Freeze(Gesture(what)); }
                    yield return Shot(what == 2 ? "near-folded" : "near-belt", new Vector3(0, what == 2 ? 1.25f : 1.05f, -4), 0, 6, 2.6f); Clear();
                }
                foreach (var (l, t, turn) in new[] { (thin, 0.1f, 0f), (thin, 0.7f, 0f), (fat, 0.1f, 0f), (thin, 0.7f, 70f) }) { var w = One(l, new Outfit(), new Vector3(0, 0, -4)); w.transform.localRotation = Quaternion.Euler(0, 180, 0); w.Freeze(b => Stance.Whittle(t, 0.5f, b), true); yield return Shot("near-whittle", new Vector3(0, 0.9f, -4.25f), turn, 32, 1.5f); Clear(); }
                Application.Quit(); yield break;
            }
            var dice = new System.Random(5); var all = new System.Collections.Generic.List<Looks>();
            string[] from = { "english", "african_american", "mexican", "irish", "chinese", "scandinavian", "german" };
            for (int i = 0; i < 14; i++) all.Add(Looks.Roll(looks, dice, from[i % 7], i == 3 || i == 9, all));
            // How much the hips and the head go up and down while a man walks: two or three centimetres, not ten.
            { var w = One(Looks.Owner(), new Outfit(), new Vector3(-6, 0, -9), true); w.Come(new Vector3(6, 0, -9)); yield return new WaitForSeconds(1.2f); float low = 9, high = -9; for (float s = 0; s < 3; s += Time.deltaTime) { float y = w.Face1.y; low = Mathf.Min(low, y); high = Mathf.Max(high, y); yield return null; } Debug.Log($"SHOTS gait: walks {w.Walks}, the head moves by {(high - low) * 100:0.0} cm"); Clear(); }
            One(Looks.Owner(), new Outfit(), new Vector3(0, 0, -4), true); yield return Shot("owner-face", new Vector3(0, 1.68f, -4), 24, -4, 1.3f); yield return Shot("owner-back", new Vector3(0, 1.1f, -4), 215, 6, 3.6f); Clear();
            for (int half = 0; half < 2; half++)
            {
                for (int i = 0; i < 7; i++) One(all[half * 7 + i], new Outfit(), new Vector3((i - 3) * 1.05f, 0, -4));
                yield return Shot("people", new Vector3(0, 1.05f, -4), 0, 6, 6.6f); yield return Shot("faces", new Vector3(-1.6f, 1.7f, -4), 0, 4, 2.6f); yield return Shot("faces", new Vector3(1.6f, 1.7f, -4), 0, 4, 2.6f); yield return Shot("holster", new Vector3(-1.6f, 1, -4), 72, 8, 2.2f); yield return Shot("holster-back", new Vector3(1.6f, 1.2f, -4), 130, 8, 2.6f); Clear();
            }
            // From the shortest to the tallest, from the thinnest to the fattest.
            { int i = 0; foreach (var (tall, wide, age, beard) in new[] { (0.88f, 0.8f, "middle", "none"), (0.89f, 1.56f, "old", "full"), (0.97f, 1.26f, "middle", "none"), (1f, 1f, "young", "none"), (1.06f, 1.5f, "middle", "full"), (1.12f, 0.8f, "old", "none"), (1.12f, 1.58f, "young", "none") }) One(new Looks { Height = tall, Girth = wide, Age = age, Beard = beard, Grey = age == "old" ? 0.75f : 0, Skin = "#D9A27C", HairColour = "#5A3A24", Scarf = looks.scarves[i], Face = i * 7919 + 11 }, new Outfit(), new Vector3((i++ - 3) * 1.15f, 0, -4)); }
            yield return Shot("sizes", new Vector3(0, 1.05f, -4), 0, 6, 8); Clear();
            for (int turn = 0; turn < 2; turn++)
            {
                for (int i = 0; i < 5; i++) One(all[0], new Outfit { Tough = i == 1 || i == 4, Pouch = i == 2 || i == 4, Guard = i == 3 || i == 4 }, new Vector3((i - 2) * 1.2f, 0, -4)).transform.localRotation = Quaternion.Euler(0, turn == 0 ? 165 : 20, 0);
                yield return Shot("upgrades", new Vector3(0, 1.05f, -4), 0, 8, 5.4f);
                if (turn == 0) yield return Shot("upgrades-close", new Vector3(1.8f, 1.15f, -4), 0, 6, 3.4f);
                Clear();
            }
            Application.Quit();
        }
    }
}
