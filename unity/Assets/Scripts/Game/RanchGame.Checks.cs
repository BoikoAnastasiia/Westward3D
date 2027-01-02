using System.Collections;
using System.IO;
using System.Linq;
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
                foreach (string id in new[] { "mason", "smith", "bank", "saloon", "grocery", "chemist", "guns", "tanner", "church" }) { yield return Visit(id); Close(); yield return null; }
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
                // The bank takes gold, the church has its fair.
                Eye.ResetView(); yield return new WaitForSeconds(0.5f); ranch.Stock.dust = 3; ranch.Stock.nugget = 1; int purse = ranch.Cents; Redraw(); yield return Visit("bank"); yield return TapOn("ware-nugget"); yield return new WaitForSeconds(0.2f); yield return Shot("bank"); yield return TapOn("deal"); yield return null; yield return TapOn("deal"); yield return new WaitForSeconds(0.2f); Debug.Log($"SHOTS bank paid {ranch.Cents - purse} for a nugget, left {ranch.Stock.nugget}"); Close();
                yield return Visit("church"); yield return TapOn("ware-quilt"); yield return new WaitForSeconds(0.2f); yield return Shot("church"); Close();
                // The list of shops: a press flies there, a new shop shines in the list and in the town.
                foreach (var id in new[] { "smith", "church" }) { yield return TapOn("to-" + id); yield return new WaitForSeconds(1.6f); var there = town.Places.Find(x => x.Shop.id == id); var v = cam.WorldToViewportPoint(there.Centre); Debug.Log($"SHOTS list of shops: {id} at {v.x:0.00} {v.y:0.00} of the screen"); yield return Shot("list-" + id); }
                OpenShop("books"); yield return new WaitForSeconds(0.6f); Eye.ResetView(); yield return new WaitForSeconds(1.2f); yield return Shot("new-shop"); var books = town.Places.Find(x => x.Shop.id == "books"); Debug.Log($"SHOTS new shop: in the town {books != null}, lit {books && Outline.Lit(books)}"); yield return TapOn("to-books"); yield return new WaitForSeconds(1.6f); yield return Shot("new-shop-near"); Open(books); yield return new WaitForSeconds(0.5f); Debug.Log($"SHOTS new shop after the visit: {freshShops.Count} new"); Close();
                yield return TapOn("back"); yield return new WaitForSeconds(1); Debug.Log($"SHOTS back on the ranch: {!InTown}");
                // The food: a press shows how long it lasts, supper is taken from the stores by itself.
                ranch.Stock.food = 1; ranch.Chest["corn"] = 2; ranch.Chest["potato"] = 1; ranch.Chest["eggs"] = 3; ranch.Chest["pumpkin"] = 1; Redraw(); Larder(); yield return new WaitForSeconds(0.5f); yield return Shot("food"); int meals = ranch.Meals; Close();
                EndDay(); while (night) yield return null; yield return new WaitForSeconds(0.3f); yield return Shot("food-morning"); Debug.Log($"SHOTS food: meals {meals} -> {ranch.Meals}, people {ranch.People.Count}, {Hud.NewsText}");
            }
            // Parts that run side by side, -shops is the town: the yard, -woods is trees, plants and the fence, -near is the eye and the plan, -later starts from the clothes.
            bool Part(string key) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), key) >= 0;
            if (Part("-gates")) { yield return new WaitForSeconds(1); n = 70; yield return Gates(); Application.Quit(); yield break; }
            if (Part("-woods")) { yield return new WaitForSeconds(1); Application.targetFrameRate = 60; n = 50; yield return Woods(); Application.Quit(); yield break; }
            if (Part("-wings"))
            {
                // Birds on the roofs and in the air, butterflies at the flowers, in the yard and in the town.
                Hud.Hide(); Eye.enabled = false; n = 120;
                IEnumerator See(string name, Vector3 at, float turn, float tilt, float far) { Eye.transform.rotation = Quaternion.Euler(tilt, turn, 0); Eye.transform.position = at - Eye.transform.forward * far; yield return null; yield return Shot(name); }
                foreach (bool there in new[] { false, true })
                {
                    Visit(there); yield return new WaitForSeconds(1); Eye.enabled = false; var w = there ? town.Wings : yard.Wings; string where = there ? "town" : "yard"; var zero = w.transform.position; int least = 99, most = 0; float since = Time.time;
                    Debug.Log($"SHOTS wings {where}: places to sit {w.Perches}"); yield return See(where + "-far", zero + new Vector3(0, 2, 4), 0, 34, 52);
                    var seat = w.Spot(0, false); float heading = w.Heading + 130; foreach (var (bird, name) in new[] { (seat, "bird-sits"), (w.Spot(2, false), "butterfly"), (w.Spot(3, false), "bee"), (w.Spot(4, false), "beetle") }) yield return See(where + "-" + name, zero + bird, name == "bird-sits" ? heading : 20, name == "bird-sits" ? 12 : 30, name == "bird-sits" ? 3.2f : name == "beetle" ? 1 : 1.6f);
                    bool shot = false; while (Time.time - since < 17) { least = Mathf.Min(least, w.Sitting); most = Mathf.Max(most, w.Sitting); if (!shot && w.Sitting < 9 && Time.time - since > 5) { var p = w.Spot(0, true); if (p.y > 4) { shot = true; yield return See(where + "-bird-flies", zero + p, 20, 25, 7); } } yield return null; }
                    Debug.Log($"SHOTS wings {where}: sitting from {least} to {most}"); yield return See(where + "-later", zero + new Vector3(0, 2, 4), 0, 34, 52);
                }
                Application.Quit(); yield break;
            }
            if (Part("-city"))
            {
                // The town as the player sees it from three sides and every corner of it from near. The train comes at once.
                n = 200; yield return new WaitForSeconds(1); Visit(true); yield return new WaitForSeconds(2); yield return Shot("city"); Hud.Hide(); foreach (float a in new[] { -30f, 30 }) { Eye.Turn = a; Eye.Snap(); yield return new WaitForSeconds(0.3f); yield return Shot("city-turn"); }
                foreach (var (x, z, turn, tilt, far) in new[] { (0f, -22f, 0f, 37f, 30f), (-60, -22, 30, 20, 60), (60, -22, -30, 60, 124), (20, 0, 30, 16, 124) }) { Eye.Look = town.transform.position + new Vector3(x, 0, z); Eye.Turn = turn; Eye.Tilt = tilt; Eye.Distance = far; yield return new WaitForSeconds(1.2f); yield return Shot("city-edge"); } // nothing is seen behind the rails
                Eye.enabled = false; var zero = town.transform.position; IEnumerator See(string name, float x, float y, float z, float turn, float tilt, float far) { Eye.transform.rotation = Quaternion.Euler(tilt, turn, 0); Eye.transform.position = zero + new Vector3(x, Town.High(x, z) + y, z) - Eye.transform.forward * far; yield return null; yield return null; yield return Shot(name); }
                yield return See("city-main-left", -38, 3, 8, 0, 22, 34); yield return See("city-main-mid", -4, 3, 8, 0, 22, 34); yield return See("city-main-right", 30, 3, 8, 0, 22, 34); yield return See("city-up-left", -50, 3, 32, 0, 24, 34); yield return See("city-up-mid", 2, 4, 34, 0, 24, 38); yield return See("city-up-right", 42, 3, 32, 0, 24, 34); yield return See("city-far-left", -35, 3, 52, 0, 26, 36); yield return See("city-far-right", 30, 3, 52, 0, 26, 36);
                yield return See("city-ruin", -40.5f, 1.5f, 37, -14, 24, 17); yield return See("city-market", -6.5f, 1, -14, 0, 32, 26); for (int i = 0; i < 6; i++) yield return See("city-stall" + i, -6.5f + (i - 2.5f) * 5, 1.2f, -17.25f, 8, 22, 6.5f); for (int i = 0; i < 6; i++) yield return See("city-stall" + (i + 6), -6.5f + (i - 2.5f) * 5, 1.2f, -10.75f, 8, 22, 6.5f);
                yield return See("city-stable", -45, 2, -17, 12, 24, 24); yield return See("city-station", 34, 2, -18, -8, 22, 26); yield return See("city-paddock", -29, 1, -17, 0, 30, 16); yield return See("city-trough", -26.9f, 0.5f, -13.5f, 20, 36, 4.5f); var cats1 = town.GetComponentInChildren<Cats>(); for (int i = 5; i < 8; i++) { var c = cats1.Spot(i); yield return See("city-porch-cat" + i, c.x, c.y - Town.High(c.x, c.z) + 0.2f, c.z, 0, 30, 14); }
                foreach (var c in town.GetComponentsInChildren<Cart>()) { c.enabled = false; var p = c.Tail; yield return See("city-cart", p.x, 1.2f, p.z, c.Team.eulerAngles.y + 245, 16, 11); c.enabled = true; } yield return See("city-donkeys", -23.5f, 1, -11, 20, 18, 6);
                var train = town.GetComponentInChildren<Train>(); train.Now(); yield return new WaitForSeconds(13.5f); yield return See("city-train", 0, 2, -25.5f, 0, 24, 34); yield return new WaitForSeconds(7); yield return See("city-train-stop", 26, 1.8f, -25.5f, 25, 12, 15); yield return See("city-train-side", 20, 1.5f, -25.5f, 0, 10, 30); yield return See("city-train-far", 0, 0, 13, 0, 37, 118); yield return See("city-train-roof", 10, 3, -25.5f, 20, 40, 14); Eye.Film(true); yield return See("city-film-far", 0, 0, 13, 0, 37, 90); yield return See("city-film-street", -4, 3, 8, 0, 22, 34); Eye.Film(false); yield return See("city-plain-far", 0, 0, 13, 0, 37, 90);
                Debug.Log($"SHOTS city: lamps {FindObjectsByType<Light>(FindObjectsSortMode.None).Length}, walkers {town.GetComponentsInChildren<Walker>().Length}, renderers {town.GetComponentsInChildren<Renderer>().Length}, points {town.GetComponentsInChildren<MeshFilter>().Sum(m => m.sharedMesh ? m.sharedMesh.vertexCount : 0) / 1000}k"); Application.Quit(); yield break;
            }
            if (Part("-carts"))
            {
                Visit(true); yield return new WaitForSeconds(1); for (int i = 0; i < 4; i++) { Cart.Held = 0; var (passes, bad, where, stood) = town.Run(5); Debug.Log($"SHOTS carts: five minutes, passed {passes} times, in one another {bad} steps, stood {stood:F0} s, behind a slow one {Cart.Held:F0} s. {where}"); yield return null; } Application.Quit(); yield break;
            }
            if (Part("-stuck"))
            {
                // Nobody stands in a post or in a table, nobody walks through them.
                n = 400; yield return new WaitForSeconds(1); Visit(true); yield return new WaitForSeconds(1); Hud.Hide(); int pressed = 0; var stuck = town.Stuck(); var all = new System.Collections.Generic.SortedDictionary<string, int>(); Debug.Log("SHOTS stuck at once: " + string.Join("; ", stuck())); Time.timeScale = 4;
                for (int i = 0; i < 160; i++) { yield return new WaitForSeconds(1); foreach (var who in stuck()) all[who] = all.TryGetValue(who, out int c) ? c + 1 : 1; pressed += town.Pressed; } Time.timeScale = 1; Debug.Log($"SHOTS people inside one another: {pressed} pairs in 160 looks"); Debug.Log($"SHOTS stuck in 160 s: {all.Count} places: " + string.Join("; ", all.Select(a => a.Key + " x" + a.Value)));
                Eye.enabled = false; var zero = town.transform.position; for (int i = 0; i < 3; i++) { Eye.transform.rotation = Quaternion.Euler(34, 0, 0); Eye.transform.position = zero + new Vector3(-17 + i * 10.5f, 1.2f, -11.5f) - Eye.transform.forward * 13; yield return null; yield return null; yield return Shot("stuck-stalls"); }
                Application.Quit(); yield break;
            }
            if (Part("-fair"))
            {
                // What is new in the town from near, then a row of houses out of the set.
                n = 330; yield return new WaitForSeconds(1); Visit(true); yield return new WaitForSeconds(2); Hud.Hide(); Eye.enabled = false; var zero = town.transform.position; IEnumerator See(string name, float x, float y, float z, float turn, float tilt, float far) { Eye.transform.rotation = Quaternion.Euler(tilt, turn, 0); Eye.transform.position = zero + new Vector3(x, Town.High(x, z) + y, z) - Eye.transform.forward * far; yield return null; yield return null; yield return Shot("fair-" + name); }
                yield return See("graves", -71.5f, 0.6f, 14.5f, 14, 30, 17); yield return See("graves-near", -71.5f, 0.5f, 12, -12, 22, 8); yield return See("circus", 71.5f, 2, -14, -10, 18, 22); yield return See("clown", 70.6f, 1, -18, 8, 10, 6);
                foreach (var h in Town.Spots) if (h.id is "furniture" or "cabaret" || h.sale) yield return See("house-" + h.id + (h.sale ? "-sale" : ""), h.x, h.floors > 1 ? 3 : 2, h.z, 12, 20, h.floors > 1 ? 21 : 16);
                yield return See("station", 34, 2.5f, -21, -14, 16, 24); yield return See("station-side", 26, 2.5f, -21, 30, 22, 20); yield return See("track", 2, 0.3f, -29, 20, 34, 7); yield return See("stones", -3, 0.3f, -14, 15, 38, 9);
                town.Samples(new Vector3(-50, 30, -160), 1, 14); town.Samples(new Vector3(-50, 30, -250), 2, 14); for (int i = 0; i < 4; i++) { Eye.transform.rotation = Quaternion.Euler(24, 0, 0); Eye.transform.position = zero + new Vector3(i % 2 == 0 ? -26 : 30, 32.5f, i < 2 ? -160 : -250) - Eye.transform.forward * 46; yield return null; yield return null; yield return Shot("fair-kit" + i); }
                Application.Quit(); yield break;
            }
            if (Part("-cats"))
            {
                // Cats on the ground and on the roofs, a quarrel, the nests.
                Hud.Hide(); n = 140; Visit(true); yield return new WaitForSeconds(1); Eye.enabled = false; var zero = town.transform.position; var w = town.Cats;
                IEnumerator See(string name, Vector3 at, float turn, float tilt, float far) { Eye.transform.rotation = Quaternion.Euler(tilt, turn, 0); Eye.transform.position = zero + at - Eye.transform.forward * far; yield return null; yield return Shot(name); }
                Debug.Log($"SHOTS cats: nests {town.Wings.Nests.Count}, on the roofs at first {w.OnRoofs}"); foreach (var at in town.Wings.Nests) yield return See("nest", at + Vector3.up * 0.2f, 15, 32, 4);
                for (int i = 0; i < 5; i++) yield return See("cat-" + i, w.Spot(i) + Vector3.up * 0.3f, 25 + i * 40, 22, 3);
                w.Meet(); float since = Time.time; while (!w.Arched(out _) && Time.time - since < 3) yield return null; if (w.Arched(out var spot)) yield return See("cats-arch", spot + Vector3.up * 0.3f, 10, 16, 3.2f); yield return new WaitForSeconds(2.2f); yield return See("cats-fight", spot + Vector3.up * 0.3f, 10, 16, 3.2f);
                int least = 9, most = 0, stuck = 0, all1 = 0, driven = 0, crashed = 0, passes = Cart.Passes; var where = Vector3.zero; since = Time.time; Time.timeScale = 4; while (Time.time - since < 100) { all1++; driven += town.Driven; crashed += town.Crashed; if (w.Inside(out var bad)) { stuck++; where = bad; } least = Mathf.Min(least, w.OnRoofs); most = Mathf.Max(most, w.OnRoofs); yield return null; } Time.timeScale = 1; Debug.Log($"SHOTS cats: on the roofs from {least} to {most}, fights {w.Fights} in a hundred seconds, inside things in {stuck} of {all1} frames, last at {where}; people inside carts {driven} times, carts passed {Cart.Passes - passes} times and stood in one another in {crashed} frames"); for (int i = 0; i < 5; i++) yield return See("cat-later-" + i, w.Spot(i) + Vector3.up * 0.3f, 205, 30, 5);
                Application.Quit(); yield break;
            }
            if (Part("-ride"))
            {
                // As the player sees it: the eye flies around the town, near and far, for half a minute. Every late frame is written down.
                var pipe = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; Visit(true); if (Part("-dusk")) SetSun(20); yield return new WaitForSecondsRealtime(3); Eye.Follow = null;
                var way = new (Vector3 at, float turn, float tilt, float far)[] { (new Vector3(-15, 0, -5), 20, 24, 6), (new Vector3(-3, 0, -9), 60, 20, 9), (new Vector3(12, 0, -12), -60, 16, 6), (new Vector3(8, 0, 5), 20, 18, 12), (new Vector3(0, 0, -8), 0, 30, 24), (new Vector3(1.4f, 0, 0), 0, 40, 77) };
                float begin = Time.realtimeSinceStartup, scale = pipe.renderScale; int frames = 0, late = 0, gc = System.GC.CollectionCount(0), step = -1, part = 0; float partBegin = begin;
                while (Time.realtimeSinceStartup - begin < 30)
                {
                    float t = Time.realtimeSinceStartup - begin; int k = Mathf.Min((int)(t / 5), way.Length - 1);
                    if (k != step) { if (step >= 0) Debug.Log($"SHOTS ride {step}: {part / (Time.realtimeSinceStartup - partBegin):0} frames a second, picture {pipe.renderScale:0.00}"); part = 0; partBegin = Time.realtimeSinceStartup; step = k; Eye.Look = Town.At + way[k].at; Eye.Tilt = way[k].tilt; Eye.Distance = way[k].far; }
                    Eye.Turn = way[k].turn + (t - k * 5) * 30; yield return null; frames++; part++; float d = Time.unscaledDeltaTime * 1000; bool scaled = Mathf.Abs(pipe.renderScale - scale) > 0.001f; scale = pipe.renderScale; int now = System.GC.CollectionCount(0);
                    if (d > 24) { late++; if (late < 25) Debug.Log($"SHOTS ride late {t:0.0} s: {d:0} ms{(now != gc ? ", rubbish collected" : "")}{(scaled ? ", picture changed" : "")}"); } gc = now;
                }
                Debug.Log($"SHOTS ride {step}: {part / (Time.realtimeSinceStartup - partBegin):0} frames a second, picture {pipe.renderScale:0.00}"); Debug.Log($"SHOTS ride: {frames / 30f:0} frames a second, late {late}"); Application.Quit(); yield break;
            }
            if (Part("-pen"))
            {
                // The horses in the paddock: what they do in six minutes, then how it looks.
                Hud.Hide(); n = 500; Visit(true); yield return new WaitForSeconds(1); Eye.enabled = false; var zero = town.transform.position; var mid1 = zero + new Vector3(-29.5f, Town.High(-29.5f, -17) + 0.7f, -17); var herd = town.Herd;
                IEnumerator See(string name, Vector3 at, float turn, float tilt, float far) { Eye.transform.rotation = Quaternion.Euler(tilt, turn, 0); Eye.transform.position = at - Eye.transform.forward * far; yield return null; yield return null; yield return Shot("pen-" + name); }
                Eye.transform.rotation = Quaternion.Euler(30, 0, 0); Eye.transform.position = mid1 - Eye.transform.forward * 15;
                for (int i = 0; i < 4; i++) { yield return See("wide", mid1, 0, 32, 13); yield return new WaitForSeconds(1.5f); }
                int shown = 0; float from = Time.time; var got = new System.Collections.Generic.HashSet<string>(); Time.timeScale = 2; while (Time.time - from < 90) { yield return null; foreach (var h in herd.Horses) { string now = h.Speed > 0.6f ? "walk" : h.Down > 0.98f ? h.Now.ToString() : h.Resting ? "rest" : h.Busy; if (now == null || got.Contains(now) || shown > 12) continue; got.Add(now); shown++; yield return See("does-" + now, h.Root.position + Vector3.up * 0.85f, h.Root.eulerAngles.y + 245, 12, 4.4f); } }
                Time.timeScale = 1; Application.Quit(); yield break;
            }
            if (Part("-herd"))
            {
                Hud.Hide(); Visit(true); yield return new WaitForSeconds(1); Eye.enabled = false; var mid1 = town.transform.position + new Vector3(-29.5f, 0, -17); Eye.transform.rotation = Quaternion.Euler(30, 0, 0); Eye.transform.position = mid1 - Eye.transform.forward * 15; var herd = town.Herd; float from = Time.time, real = Time.realtimeSinceStartup; Time.timeScale = 6; while (Time.realtimeSinceStartup - real < 35) yield return null; Time.timeScale = 1;
                Debug.Log($"SHOTS herd: {Time.time - from:0} s, {herd.Trips} walks, " + string.Join(", ", herd.Did.Select(q => q.Key + " " + q.Value)) + $", nearest {herd.Nearest:0.00} m, hoofs slip {herd.Horses.Max(h => h.Worst) * 100:0.0} cm, in {herd.Horses.Max(h => h.Slips):0.0} % of looks"); foreach (var h in herd.Horses) Debug.Log("SHOTS herd worst: " + h.Why); Application.Quit(); yield break;
            }
            if (Part("-zoo"))
            {
                // The animals, the vegetables, the cobbles and the well from near.
                Hud.Hide(); n = 170; Visit(true); yield return new WaitForSeconds(2); Eye.enabled = false; var zero = town.transform.position;
                IEnumerator See(string name, Vector3 at, float turn, float tilt, float far) { Eye.transform.rotation = Quaternion.Euler(tilt, turn, 0); Eye.transform.position = zero + at - Eye.transform.forward * far; yield return null; yield return null; yield return Shot("zoo-" + name); }
                Vector3 Place1(Component c) => c.transform.position - zero;
                var hens = town.GetComponentsInChildren<Hen>(); for (int i = 0; i < hens.Length; i += 2) yield return See("hen-" + i, Place1(hens[i]) + Vector3.up * 0.25f, hens[i].transform.eulerAngles.y + 215 + i * 20, 18, 1.5f);
                for (int i = 0; i < 5; i++) yield return See("cat-" + i, town.Cats.Spot(i) + Vector3.up * 0.25f, 20 + i * 70, 18, 2);
                town.Cats.Meet(); float since = Time.time; while (!town.Cats.Arched(out _) && Time.time - since < 3) yield return null; if (town.Cats.Arched(out var spot)) yield return See("cats-arch", spot + Vector3.up * 0.3f, 10, 16, 2.6f); yield return new WaitForSeconds(2.2f); yield return See("cats-fight", spot + Vector3.up * 0.3f, 10, 16, 2.6f);
                foreach (var m in town.GetComponentsInChildren<Transform>().Where(t => t.name == "Лошадь" && !t.GetComponentInParent<Cart>()).Take(2)) { yield return See("horse", Place1(m) + Vector3.up * 1.15f, m.eulerAngles.y + 250, 12, 4.6f); yield return See("horse-tail", Place1(m) + Vector3.up * 0.95f - m.forward * 0.95f, m.eulerAngles.y + 40, 10, 2.4f); yield return See("horse-head", m.Find("Body/Neck/Head").position - zero + new Vector3(0, -0.15f, 0), m.eulerAngles.y + 215, 8, 1.9f); }
                foreach (var c in town.GetComponentsInChildren<Cart>().Take(5)) { c.enabled = false; var m = c.Team.GetChild(0); yield return See("cart", Place1(m) + Vector3.up * 1.1f, m.eulerAngles.y + 245, 14, 5); c.enabled = true; }
                yield return See("market", new Vector3(0, 0.9f, -6), 0, 28, 5.5f); for (int i = -1; i <= 1; i++) yield return See("food" + i, new Vector3(i * 4.2f, 0.95f, -6.2f), 0, 42, 2.6f); yield return See("well", new Vector3(-3.4f, 0.3f, -14.6f), 20, 50, 4); yield return See("square", new Vector3(0, 0, -7), 0, 40, 26); yield return See("whole", new Vector3(1.4f, 0, 0), 0, 40, 77);
                yield return See("smithy", new Vector3(-10.3f, 2, 8.5f), -5, 16, 13); yield return See("books", new Vector3(-30.9f, 2.2f, 10.2f), -30, 24, 11); yield return See("books-near", new Vector3(-31.3f, 1.2f, 10.6f), -26, 12, 5); yield return See("roofs", new Vector3(-21, 5, 9), -10, 32, 10); yield return See("bell", new Vector3(0, 8.8f, 12), 12, 4, 7); yield return See("sacks", new Vector3(24, 0.7f, -3.8f), 46, 14, 6);
                IEnumerator At1(string name, string id, float x, float y, float z, float tilt, float far, float side = 0) { var (_, at, turn) = Town.SiteOf(id); yield return See(name, at + Quaternion.Euler(0, turn, 0) * new Vector3(x, y, z), turn + side, tilt, far); }
                yield return At1("logs", "carpenter", 2.9f, 0.6f, -3.2f, 24, 6, 25); yield return At1("hides", "tanner", -0.4f, 1.1f, -3.2f, 8, 5.2f); yield return At1("door-mason", "mason", 0, 1.4f, -0.4f, 14, 7); yield return At1("door-books", "books", 0, 1.2f, -0.4f, 14, 6); yield return At1("door-bank", "bank", 0, 1.8f, -0.4f, 10, 8); yield return At1("mortar", "chemist", 2.65f, 3.6f, -2.9f, 6, 3, 35); yield return At1("boot", "tanner", -3.3f, 3.4f, -2.9f, 6, 3, -35); yield return See("backs", new Vector3(-6, 1, 12), 180, 30, 34);
                foreach (var id in new[] { "saloon", "guns", "grocery", "carpenter" }) yield return At1("sign-" + id, id, 0, id == "saloon" ? 7.1f : id == "carpenter" ? 3.6f : id == "guns" ? 5 : 4.4f, -0.3f, 2, 7); yield return See("well-roof", new Vector3(-3.4f, 2.5f, -14.6f), 24, 34, 4.2f);
                foreach (var c in town.GetComponentsInChildren<Cart>().Skip(1).Take(1)) { c.enabled = false; var b = c.transform.Find("Кузов"); yield return See("wagon", Place1(b) + Vector3.up * 1.4f, b.eulerAngles.y + 62, 12, 7); yield return See("wagon-near", Place1(b) + Vector3.up * 1.2f, b.eulerAngles.y + 75, 8, 3.6f); c.enabled = true; }
                {
                    // Hands in the clothes: everybody in the town for eight seconds.
                    var all2 = town.GetComponentsInChildren<Walker>(); int seen = 0, deep1 = 0, shown = 0; float worst = 0; string whose = ""; float from1 = Time.time; while (Time.time - from1 < 8) { yield return new WaitForEndOfFrame(); Walker bad1 = null; foreach (var w in all2) { float d = w.Sunk; if (d > 0.05f) bad1 = w; seen++; if (d > 0.015f) deep1++; if (d > worst) { worst = d; whose = w.Who.Name + (w.Who.Outfit.Dress > 0 ? " in a dress" : ""); } } if (bad1 && shown < 4) { shown++; float keep = Time.timeScale; Time.timeScale = 0; yield return See("hand-" + shown, Place1(bad1) + Vector3.up * 1.1f, bad1.transform.eulerAngles.y + (shown % 2 == 0 ? 120 : 200), 8, 2.6f); Time.timeScale = keep; from1 += 0.01f; yield return new WaitForSeconds(0.4f); } }
                    Debug.Log($"SHOTS hands: {all2.Length} people, deeper than 1.5 cm in {100f * deep1 / seen:0.0} % of looks, worst {worst * 100:0.0} cm, {whose}");
                    Eye.ResetView(); float home1 = Eye.Turn; Eye.Spin(500); float right1 = Eye.Turn - home1; Eye.Spin(-500); Debug.Log($"SHOTS the eye turns from {Eye.Turn - home1:0} to {right1:0} degrees"); Eye.Spin(30);
                }
                int walk = 0; foreach (var w in town.GetComponentsInChildren<Walker>().Where(w => w.Who.Outfit.Dress == 0).Take(6)) yield return See("man" + walk++, Place1(w) + Vector3.up * 0.95f, w.transform.eulerAngles.y + (walk % 2 == 0 ? 215 : 150), 6, 3);
                SetSun(18.5f); yield return See("dusk-whole", new Vector3(1.4f, 0, 0), 0, 40, 77); SetSun(20); yield return See("night-whole", new Vector3(1.4f, 0, 0), 0, 40, 77); yield return See("night-square", new Vector3(0, 1, -4), 0, 24, 26); yield return See("night-street", new Vector3(-14, 1.6f, 4), -20, 14, 14); SetSun(8);
                foreach (var b in new[] { town.Wings }) { int near = 0; var all = b.Places(); for (int i = 0; i < all.Count; i++) for (int k = 0; k < i; k++) if ((all[i] - all[k]).magnitude < 0.8f) near++; Debug.Log($"SHOTS zoo birds: {all.Count}, pairs too near {near}"); }
                Application.Quit(); yield break;
            }
            if (Part("-close"))
            {
                // Speed of the town near the ground, where the player looks at the animals and the people. A tiny picture shows what the processor alone needs.
                Smooth.Free = true; var pipe = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; float scale = pipe.renderScale; Visit(true); yield return new WaitForSecondsRealtime(3);
                var counts = new[] { "Draw Calls Count", "SetPass Calls Count", "Vertices Count", "Shadow Casters Count" }.Select(c => (c, rec: Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, c))).ToArray();
                IEnumerator Time1(string name)
                {
                    yield return new WaitForSecondsRealtime(0.3f); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; int f = 0; float all = 0, worst = 0; double main = 0, draw = 0, gpu = 0; var t = new FrameTiming[1];
                    while (all < 0.8f) { FrameTimingManager.CaptureFrameTimings(); yield return null; float d = Time.unscaledDeltaTime; f++; all += d; worst = Mathf.Max(worst, d); if (FrameTimingManager.GetLatestTimings(1, t) > 0) { main += t[0].cpuMainThreadFrameTime; draw += t[0].cpuRenderThreadFrameTime; gpu += t[0].gpuFrameTime; } }
                    Debug.Log($"SHOTS close {name}: {all / f * 1000:0.0} ms, worst {worst * 1000:0} ms, main {main / f:0.0}, drawing {draw / f:0.0}, card {gpu / f:0.0}; " + string.Join(", ", counts.Select(c => c.c.Split(' ')[0] + " " + c.rec.LastValue)));
                }
                var spots = new (string name, Vector3 at, float turn, float tilt, float far)[] { ("whole", new Vector3(1.4f, 0, 0), 0, 40, 77), ("square", new Vector3(0, 0, -9), 0, 30, 24), ("market", new Vector3(-3, 0, -9), 10, 22, 8), ("bank", new Vector3(8, 0, 5), 20, 18, 12), ("street", new Vector3(12, 0, -12), -60, 16, 6) };
                Eye.Follow = null;
                foreach (var (name, at, turn, tilt, far) in spots) { Eye.Look = Town.At + at; Eye.Turn = turn; Eye.Tilt = tilt; Eye.Distance = far; Eye.Snap(); yield return Time1(name); pipe.renderScale = 0.2f; yield return Time1(name + ", tiny picture"); pipe.renderScale = scale; }
                var sp = spots[System.Environment.GetCommandLineArgs().Contains("-whole") ? 0 : 2]; Eye.Look = Town.At + sp.at; Eye.Turn = sp.turn; Eye.Tilt = sp.tilt; Eye.Distance = sp.far; Eye.Snap();
                foreach (var g in town.GetComponentsInChildren<SkinnedMeshRenderer>(true).GroupBy(r => r.name == "Фигура вдали" ? "whole" : r.name.Contains("вдали") ? "far" : r.name == "Тень" ? "shadow" : "near")) Debug.Log($"SHOTS close skins {g.Key}: {g.Count()}, points {g.Sum(r => r.sharedMesh.vertexCount) / 1000}k");
                IEnumerator Without(string name, System.Action<bool> put) { put(false); yield return Time1("market without " + name); put(true); }
                var all1 = town.GetComponentsInChildren<Renderer>(); System.Action<bool> Named(System.Func<Renderer, bool> what) { var some = all1.Where(r => r && r.enabled && what(r)).ToArray(); return on => { foreach (var r in some) if (r) r.enabled = on; }; }
                foreach (var g in all1.Where(r => r).GroupBy(r => { var t = r.transform; while (t.parent && t.parent != town.transform) t = t.parent; return t.name; }).OrderByDescending(g => g.Sum(r => r is SkinnedMeshRenderer b1 ? b1.sharedMesh.vertexCount : r.TryGetComponent<MeshFilter>(out var f1) && f1.sharedMesh ? f1.sharedMesh.vertexCount : 0)).Take(45)) Debug.Log($"SHOTS close parts {g.Key}: {g.Count()}, points {g.Sum(r => r is SkinnedMeshRenderer b ? b.sharedMesh.vertexCount : r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh ? f.sharedMesh.vertexCount : 0) / 1000}k");
                yield return Without("grass", Named(r => r.name.Contains("рава"))); yield return Without("people", Named(r => r is SkinnedMeshRenderer)); yield return Without("small animals", Named(r => r.GetComponentInParent<Wings>() || r.GetComponentInParent<Cats>())); yield return Without("ground", Named(r => r.sharedMaterial && r.sharedMaterial.name == "Ground")); yield return Without("trees and flowers", Named(r => r.sharedMaterial && r.sharedMaterial.name == "Sprig"));
                yield return Without("shadows", on => Sun.shadows = on ? LightShadows.Soft : LightShadows.None); var post = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(Camera.main); yield return Without("colour and glow", on => post.renderPostProcessing = on); yield return Without("smooth edges", on => post.antialiasing = on ? UnityEngine.Rendering.Universal.AntialiasingMode.SubpixelMorphologicalAntiAliasing : UnityEngine.Rendering.Universal.AntialiasingMode.None);
                foreach (var data in Resources.FindObjectsOfTypeAll<UnityEngine.Rendering.Universal.ScriptableRendererFeature>()) yield return Without(data.name, on => data.SetActive(on));
                foreach (var w in town.GetComponentsInChildren<MonoBehaviour>().Select(m => m.GetType()).Distinct()) yield return Without("the work of " + w.Name, on => { foreach (var m in town.GetComponentsInChildren(w, true)) ((MonoBehaviour)m).enabled = on; });
                Application.Quit(); yield break;
            }
            if (Part("-speed"))
            {
                // Real speed on a big screen: milliseconds for a frame, the slowest one, with parts switched off one by one.
                Smooth.Free = true; var pipe = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline; float scale = pipe.renderScale; int msaa = pipe.msaaSampleCount;
                IEnumerator Time1(string name) { yield return new WaitForSecondsRealtime(0.4f); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; int f = 0; float all = 0, worst = 0; double main = 0, gpu = 0; var ft = new FrameTiming[1]; while (all < 1.3f) { FrameTimingManager.CaptureFrameTimings(); yield return null; if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { main += ft[0].cpuMainThreadFrameTime; gpu += ft[0].gpuFrameTime; } float d = Time.unscaledDeltaTime; f++; all += d; worst = Mathf.Max(worst, d); } Debug.Log($"SHOTS speed {name}: {f / all:0} frames, {all / f * 1000:0.0} ms, worst {worst * 1000:0} ms, main {main / f:0.0}, card {gpu / f:0.0}"); }
                Debug.Log($"SHOTS speed screen {Screen.width}x{Screen.height}, scale {scale}, msaa {msaa}"); yield return new WaitForSeconds(2);
                yield return Time1("yard"); Visit(true); yield return new WaitForSeconds(1); yield return Time1("town"); Debug.Log($"SHOTS speed eye {Eye.Distance:0}, tilt {Eye.Tilt:0}, shadows to {pipe.shadowDistance:0}, lanterns {Shader.GetGlobalFloat("_LanternCount")}");
                var bones = town.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled).ToArray(); foreach (var r in bones) r.enabled = false; yield return Time1("town, people hidden"); foreach (var r in bones) r.enabled = true;
                var moving = town.GetComponentsInChildren<Walker>(); foreach (var w in moving) w.enabled = false; yield return Time1("town, people frozen"); foreach (var w in moving) w.enabled = true;
                var carts = town.GetComponentsInChildren<Cart>(); foreach (var w in carts) w.gameObject.SetActive(false); yield return Time1("town, no carts"); foreach (var w in carts) w.gameObject.SetActive(true);
                Sun.shadows = LightShadows.None; yield return Time1("town, no shadows"); Sun.shadows = LightShadows.Soft;
                var grass = town.GetComponentsInChildren<MeshRenderer>().Where(r => r.name.Contains("рава") || r.name.Contains("Газон") || r.name.Contains("Lawn")).ToArray(); foreach (var r in grass) r.enabled = false; yield return Time1($"town, no grass ({grass.Length})"); foreach (var r in grass) r.enabled = true;
                pipe.msaaSampleCount = 1; yield return Time1("town, msaa 1"); pipe.msaaSampleCount = 2; yield return Time1("town, msaa 2"); pipe.renderScale = 0.6f; yield return Time1("town, msaa 2, scale 0.6"); pipe.renderScale = 0.5f; yield return Time1("town, msaa 2, scale 0.5"); pipe.msaaSampleCount = msaa; yield return Time1("town, msaa 4, scale 0.5");
                pipe.renderScale = scale; Visit(false); Smooth.Free = false; Application.targetFrameRate = 60; yield return new WaitForSeconds(5); yield return Time2(); Application.Quit(); yield break;
                IEnumerator Time2() { int f = 0; float all = 0; while (all < 2) { yield return null; f++; all += Time.unscaledDeltaTime; } Debug.Log($"SHOTS speed as the player has it, yard: {f / all:0} frames, scale {pipe.renderScale:0.00}"); Visit(true); yield return new WaitForSecondsRealtime(5); f = 0; all = 0; while (all < 2) { yield return null; f++; all += Time.unscaledDeltaTime; } Debug.Log($"SHOTS speed as the player has it, town: {f / all:0} frames, scale {pipe.renderScale:0.00}"); ScreenCapture.CaptureScreenshot(Path.Combine(folder, "speed-town.png")); yield return new WaitForSeconds(1); }
            }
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
            // Any places as a player can see them: -views "x,z,turn,tilt,distance;..." with the eye of the player and its limits, "!" before x sets the eye free. -ranch looks at the ranch, -hud leaves the buttons, -hour tells the time.
            int views = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-views");
            if (views >= 0)
            {
                string[] line = System.Environment.GetCommandLineArgs(); bool home = System.Array.IndexOf(line, "-ranch") >= 0; int hour = System.Array.IndexOf(line, "-hour"); if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current); if (System.Array.IndexOf(line, "-hud") >= 0) Hud.Show(); foreach (var w in walkers) w.gameObject.SetActive(true);
                yield return new WaitForSeconds(1); if (!home) Visit(true); if (hour >= 0) { night = true; SetSun(float.Parse(line[hour + 1], System.Globalization.CultureInfo.InvariantCulture)); } yield return new WaitForSeconds(3);
                foreach (string one in line[views + 1].Split(';'))
                {
                    bool loose = one.StartsWith("!"); var v = System.Array.ConvertAll(one.TrimStart('!').Split(','), q => float.Parse(q, System.Globalization.CultureInfo.InvariantCulture)); var at = (home ? Vector3.zero : Town.At) + new Vector3(v[0], 0, v[1]); Eye.enabled = !loose;
                    if (loose) { float high = home ? Land.Height(v[0], v[1]) : Town.High(v[0], v[1]); yield return Shot("view", at + Vector3.up * (high + 1), v[2], v[3], v[4]); continue; }
                    Eye.Follow = null; Eye.Look = at; Eye.Turn = v[2]; Eye.Tilt = v[3]; Eye.Distance = v[4]; Eye.Snap(); yield return new WaitForSeconds(1.5f); yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{++n:00}-view.png")); yield return null; yield return null; Debug.Log($"SHOTS view {n}: look {Eye.Look - at + new Vector3(v[0], 0, v[1]):F0}, tilt {Eye.Tilt:0}, distance {Eye.Distance:0}");
                }
                Application.Quit(); yield break;
            }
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
                var fat = new Looks { Height = 1, Nose = 1, Jaw = 1, Shoulders = 1, Girth = 1.5f, Age = "middle", Skin = "#D9A27C", HairColour = "#5A3A24", Scarf = "#A33B2A", Face = 77 };
                for (int i = 0; i < all.Length; i++) { var w = One(owner ? Looks.Owner() : fat, new Outfit(), new Vector3((i - (all.Length - 1) / 2f) * 1.25f, 0, -4), owner); w.transform.localRotation = Quaternion.Euler(0, turn, 0); w.Freeze(all[i]); }
                yield return Shot(name, new Vector3(0, 0.95f, -4), 0, 5, all.Length * 1.27f); Clear();
            }
            System.Func<Build, Stance> Gesture(int what) => b => { for (float t = 0; t < 900; t += 0.25f) if (Stance.Doing(t, 0) == what && Mathf.Repeat(t, 8.5f) > (what == 6 ? 1.9f : 1.6f)) return Stance.Stand(t, 0, b); return default; };
            bool Arg(string a) => System.Array.IndexOf(System.Environment.GetCommandLineArgs(), a) >= 0;
            if (Arg("-heads"))
            {
                // Faces near, each alone in the picture, the hat is off where it hides the eyes.
                yield return new WaitForSecondsRealtime(3); string[] beards = { "stubble", "none", "moustache", "full", "none", "none", "none", "goatee", "none", "none", "none", "none" }, kin = { "", "african", "", "", "", "african", "asian", "", "asian", "", "asian", "african" }, age1 = { "middle", "middle", "young", "old", "young", "middle", "middle", "middle", "young", "middle", "middle", "young" }, skin1 = { "#D9A27C", "#6B4632", "#E0B08C", "#CF9A76", "#E3B592", "#7A5040", "#D0A27A", "#D9A27C", "#D0A27A", "#D9A27C", "#D0A27A", "#7A5040" };
                for (int i = 0; i < 12; i++)
                {
                    bool woman = i is 4 or 5 or 6 or > 7; var l = new Looks { Height = 1, Nose = 1, Jaw = 1, Shoulders = 1, Girth = 1, Age = age1[i], Woman = woman, Kin = kin[i], Grey = i == 3 ? 0.7f : 0, Hair = woman ? i == 5 ? "braid" : "bun" : "short", Skin = skin1[i], HairColour = i is 1 or 5 or 6 ? "#1E1612" : "#5A3A24", Beard = beards[i], Scarf = looks.scarves[i % looks.scarves.Length], Face = i * 7919 + 23 };
                    var w = One(l, woman ? new Outfit { Unarmed = true, Dress = i % 4 + 1, Head = "bare" } : new Outfit(), new Vector3(0, 0, -4)); w.transform.localRotation = Quaternion.Euler(0, i % 2 == 0 ? 180 : 205, 0); w.Freeze(b => Stance.Stand(0, 0, b, true)); yield return Shot("head", show.InverseTransformPoint(w.Eyes) + new Vector3(0, -0.02f, 0), 0, 4, 0.8f); Clear();
                }
                Application.Quit(); yield break;
            }
            if (Arg("-fight"))
            {
                // The movements of a battle: a strip of moments for every action, then a film of them all. The weapon shoots to the right of the picture.
                yield return new WaitForSecondsRealtime(3); if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current); var cast = new[] { new Looks { Height = 1, Nose = 1, Jaw = 1, Shoulders = 1, Girth = 1, Age = "middle", Skin = "#D9A27C", HairColour = "#5A3A24", Scarf = "#A33B2A", Face = 77, Beard = "stubble", Hair = "short" }, new Looks { Height = 1, Nose = 1, Jaw = 1, Shoulders = 1, Girth = 1.25f, Age = "middle", Kin = "african", Skin = "#6B4632", HairColour = "#1E1612", Scarf = "#3E6F8C", Face = 5177, Beard = "moustache", Hair = "short" } };
                var acts = new (string name, Armed w, float seconds, System.Func<float, Build, Stance> how)[]
                {
                    ("ready-rifle", Armed.Rifle, 1.6f, (k, b) => Stance.Ready(Armed.Rifle, k * 1.6f, b)), ("shoot-rifle", Armed.Rifle, 1.9f, (k, b) => Stance.Shoot(Armed.Rifle, k, b)), ("reload-rifle", Armed.Rifle, 2.4f, (k, b) => Stance.Reload(Armed.Rifle, k, false, b)),
                    ("shoot-revolver", Armed.Revolver, 1.6f, (k, b) => Stance.Shoot(Armed.Revolver, k, b)), ("hip-shot", Armed.Revolver, 1.1f, (k, b) => Stance.HipShot(k, b)), ("fan", Armed.Revolver, 1.5f, (k, b) => Stance.Fan(k, b)), ("reload-revolver", Armed.Revolver, 2.4f, (k, b) => Stance.Reload(Armed.Revolver, k, true, b)),
                    ("cover", Armed.Revolver, 1.4f, (k, b) => Stance.Cover(Armed.Revolver, k * 1.4f, 0, 0, b)), ("cover-shot", Armed.Rifle, 2, (k, b) => Stance.CoverShot(Armed.Rifle, k, b)), ("prone-rifle", Armed.Rifle, 2, (k, b) => Stance.Prone(Armed.Rifle, k * 2, k < Stance.Hit ? 0 : Mathf.Exp(-(k - Stance.Hit) * 9), b)), ("prone-revolver", Armed.Revolver, 2, (k, b) => Stance.Prone(Armed.Revolver, k * 2, k < Stance.Hit ? 0 : Mathf.Exp(-(k - Stance.Hit) * 9), b)),
                    ("throw", Armed.None, 1.2f, (k, b) => Stance.Throw(k, b)), ("slash", Armed.Machete, 1.1f, (k, b) => Stance.Slash(k, b)), ("shove", Armed.None, 1, (k, b) => Stance.Shove(k, b)), ("struck", Armed.Revolver, 1, (k, b) => Stance.Struck(Armed.Revolver, k, 1, b)), ("fall", Armed.None, 1.7f, (k, b) => Stance.Fall(k, b)),
                };
                // Ready movements of the whole body. what: name, weapon, the seconds of the movement from and to (backwards too), how long he takes the new pose, when he shoots.
                if (Arg("-motion"))
                {
                    Motion M(string n) => Motion.Get(n); var end = M("rise").Seconds; float lift1 = 14;
                    var scenes = new (string name, Armed w, float from, float to, float speed, float blend, float shot, float lift)[]
                    {
                        ("cover", Armed.Rifle, 0, 2.2f, 1, 0, -1, 0), ("rise", Armed.Rifle, end, end, 1, 0.55f, 0.95f, lift1), ("rifle", Armed.Rifle, 0.1f, 1, 1, 0.7f, 0.95f, 0), ("rise", Armed.Rifle, end, 0.05f, 1.15f, 0.6f, -1, 0), ("rise", Armed.Rifle, 0.03f, 0.03f, 1, 0.3f, 0.7f, 12), ("rise", Armed.Rifle, 0.05f, end, 1.1f, 0.3f, -1, 0),
                        ("draw", Armed.Revolver, 0, 1.5f, 1, 0.5f, 0.72f, 0), ("bow", Armed.Bow, 0, 2.2f, 1, 0.5f, 1.8f, 7),
                    };
                    var looks2 = cast[Arg("-other") ? 1 : 0]; var hero = One(looks2, new Outfit(), new Vector3(0, 0, -4)); float side1 = Arg("-front") ? 150 : 62; hero.transform.localRotation = Quaternion.Euler(0, side1, 0); Time.captureFramerate = 30; int shown = 0; float far1 = Arg("-near") ? 3.4f : 4; Eye.transform.rotation = Quaternion.Euler(Arg("-near") ? 12 : 28, 0, 0); Eye.transform.position = new Vector3(0, 0.95f, -4) - Eye.transform.forward * far1; bool begun = false;
                    string only = System.Array.Find(System.Environment.GetCommandLineArgs(), x => x.StartsWith("-only-"));
                    foreach (var a in scenes.Where(x => only == null || only.Contains(x.name)))
                    {
                        float way = Mathf.Abs(a.to - a.from) / a.speed, long1 = Mathf.Max(way, a.shot + 0.9f) + 0.25f; bool fired = false; if (begun && a.blend > 0) hero.Blend(a.blend); begun = true;
                        for (float t = 0; t < long1; t += 1 / 30f)
                        {
                            float at = a.from + Mathf.Sign(a.to - a.from) * Mathf.Min(way, t * a.speed), since = t - a.shot, kick = a.shot < 0 || since < 0 || a.w == Armed.Bow ? 0 : Mathf.Exp(-since * 8) * Mathf.Min(1, since * 30 + 0.35f); bool bow1 = a.w == Armed.Bow;
                            var armed = a.w == Armed.Revolver && t < 0.24f ? Armed.None : a.w; hero.Play(M(a.name), at, armed, new Skeleton.Fit { Lift = a.lift, Kick = kick }, 1 / 30f, bow1 && t > 0.15f && since < 0 ? Mathf.SmoothStep(0, 1, (t - 0.15f) / 0.3f) : 0, bow1 && since < 0);
                            if (!fired && a.shot >= 0 && since >= 0) { fired = true; if (!bow1) Bits.Smoke(show, show.InverseTransformPoint(hero.Muzzle(a.w).position), 0.55f); }
                            yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"motion-{shown++:0000}.png")); yield return null;
                        }
                    }
                    Application.Quit(); yield break;
                }
                if (Arg("-strip")) foreach (var a in acts)
                {
                    var at1 = new[] { 0.05f, 0.3f, 0.43f, 0.62f, 0.95f }; for (int i = 0; i < 5; i++) { var w = One(cast[i % 2], new Outfit(), new Vector3((i - 2) * 1.75f, 0, -4)); w.transform.localRotation = Quaternion.Euler(0, 62, 0); w.Act(a.how(at1[i], w.Build), 1, a.w, 0); }
                    yield return Shot(a.name, new Vector3(0, 0.75f, -4), 0, 26, 8); Clear();
                }
                if (Arg("-film"))
                {
                    var w = One(cast[0], new Outfit(), new Vector3(0, 0, -4)); w.transform.localRotation = Quaternion.Euler(0, 62, 0); Time.captureFramerate = 30; int f = 0; Eye.transform.rotation = Quaternion.Euler(28, 0, 0); Eye.transform.position = new Vector3(0, 1.15f, -4) - Eye.transform.forward * 4;
                    foreach (var a in acts)
                    {
                        bool shot = false; for (float t = 0; t < a.seconds + 0.35f; t += 1 / 30f)
                        {
                            float k = Mathf.Clamp01(t / a.seconds); w.Act(a.how(k, w.Build), 26, a.w, 1 / 30f);
                            if (!shot && k >= Stance.Hit && (a.name.Contains("shot") || a.name.Contains("shoot") || a.name.Contains("prone"))) { shot = true; Bits.Smoke(show, show.InverseTransformPoint(w.Muzzle(a.w).position), 0.55f); }
                            yield return new WaitForEndOfFrame(); ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"film-{f++:0000}.png")); yield return null;
                        }
                    }
                }
                Application.Quit(); yield break;
            }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-cast") >= 0)
            {
                // Everybody who can be met is looked at from the front, from the side and from behind before he gets into the game.
                IEnumerator Turned(string name, System.Collections.Generic.List<(Looks, Outfit)> who)
                {
                    foreach (var (way, turn) in new[] { ("front", 180), ("side", 90), ("back", 20) })
                    {
                        for (int i = 0; i < who.Count; i++) One(who[i].Item1, who[i].Item2, new Vector3((i - (who.Count - 1) / 2f) * 1.1f, 0, -4)).transform.localRotation = Quaternion.Euler(0, turn, 0);
                        yield return Shot(name + "-" + way, new Vector3(0, 0.95f, -4), 0, 8, who.Count * 1.13f); Clear();
                    }
                }
                Looks Body(float girth, string age, bool woman, int i) { var l = new Looks { Height = 0.95f + i % 3 * 0.04f, Girth = girth, Age = age, Woman = woman, Grey = age == "old" ? 0.75f : 0, Hair = woman ? i % 2 == 0 ? "bun" : "braid" : "short", Skin = "#D9A27C", HairColour = "#5A3A24", Scarf = looks.scarves[i], Face = i * 7919 + 11 }; return l; }
                var sizes = new[] { 0.8f, 1f, 1.2f, 1.35f, 1.5f, 1.58f }; string[] heads = { "bonnet", "straw", "apron", "straw", "bare", "bonnet" }, ages = { "young", "middle", "old", "middle", "young", "old" };
                var men = new System.Collections.Generic.List<(Looks, Outfit)>(); var women = new System.Collections.Generic.List<(Looks, Outfit)>(); var hired = new System.Collections.Generic.List<(Looks, Outfit)>(); var town1 = new System.Collections.Generic.List<(Looks, Outfit)>();
                for (int i = 0; i < 6; i++) { men.Add((Body(sizes[i], ages[i], false, i), new Outfit())); women.Add((Body(sizes[i], ages[i], true, i), new Outfit { Unarmed = true, Dress = i + 1, Head = heads[i] })); hired.Add((Body(sizes[i], ages[i], true, i), new Outfit())); town1.Add((Body(sizes[i], ages[i], false, i), new Outfit { Unarmed = true, Suit = new[] { 1, 5, 2, 6, 3, 8 }[i], Head = i % 2 == 0 || i == 3 ? "bowler" : "" })); }
                yield return new WaitForSecondsRealtime(3); // the light of the yard is not ready in the first moment
                yield return Turned("men", men); yield return Turned("women", women); yield return Turned("hired-women", hired); yield return Turned("townsmen", town1);
                // Faces near, and the stout man from all sides.
                for (int k = 0; k < 2; k++) { var line = k == 0 ? women : men; for (int i = 0; i < 6; i++) One(line[i].Item1, line[i].Item2, new Vector3((i - 2.5f) * 0.9f, 0, -4)).transform.localRotation = Quaternion.Euler(0, 180, 0); yield return Shot(k == 0 ? "faces-women" : "faces-men", new Vector3(0, 1.52f, -4), 0, 3, 3.1f); Clear(); }
                for (int i = 0; i < 4; i++) One(men[5].Item1, men[5].Item2, new Vector3((i - 1.5f) * 1.25f, 0, -4)).transform.localRotation = Quaternion.Euler(0, new[] { 180, 130, 90, 15 }[i], 0); yield return Shot("stout", new Vector3(0, 0.95f, -4), 0, 5, 4.9f); Clear();
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-few") >= 0) { Application.Quit(); yield break; }
                // The people of the town just as they are.
                town.gameObject.SetActive(true); yield return null; var folk = new System.Collections.Generic.List<(Looks, Outfit)>(); foreach (var w in town.GetComponentsInChildren<Walker>()) if (!w.Who.IsOwner) folk.Add((w.Who.Looks, w.Who.Outfit)); town.gameObject.SetActive(false);
                for (int k = 0; k < folk.Count; k += 7) yield return Turned("town-" + k, folk.GetRange(k, Mathf.Min(7, folk.Count - k)));
                Application.Quit(); yield break;
            }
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
                var thin = new Looks { Height = 1, Girth = 0.82f, Age = "young", Skin = "#E2B08C", HairColour = "#5A3A24", Scarf = "#8C5A78", Face = 5 }; var fat = new Looks { Height = 1, Nose = 1, Jaw = 1, Shoulders = 1, Girth = 1.5f, Age = "middle", Skin = "#D9A27C", HairColour = "#5A3A24", Scarf = "#A33B2A", Face = 77 };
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
