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
            // A click on the ground: he goes there, around things, and spends no hours.
            Vector2 Ground(float x, float z) => cam.WorldToScreenPoint(yard.transform.TransformPoint(new Vector3(x, Land.Height(x, z), z)));
            int before = Owner.HoursLeft; var me = walkers[0];
            foreach (var to in new[] { new Vector3(4, 0, -5), new Vector3(-3, 0, -4) })
            {
                yield return Tap(Ground(to.x, to.z)); bool went = me.Walks; if (to.x > 0) { yield return new WaitForSeconds(0.4f); yield return Shot("goes-where-clicked"); }
                for (int i = 0; i < 100 && me.Walks; i++) yield return new WaitForSeconds(0.1f);
                var gap = me.transform.localPosition - to; gap.y = 0;
                Debug.Log($"SHOTS click on ground {to}: went {went}, missed by {gap.magnitude:0.0} m, hours spent {before - Owner.HoursLeft}");
            }
            me.Come(new Vector3(0, 0, 21)); int through = 0;
            for (int i = 0; i < 3000 && me.Walks; i++) { if (!yard.Paths.Free(me.transform.localPosition)) through++; yield return null; }
            Debug.Log($"SHOTS behind the house: stands at {me.transform.localPosition}, frames inside walls {through}");
            me.Come(new Vector3(0, 0, -2)); while (me.Walks) yield return null;
            // Upgrades on the clothes, on and off.
            yield return Tap(Hud.Spot("fit")); yield return new WaitForSeconds(1.5f);
            foreach (var part in new[] { "tough", "pouch", "guard" }) yield return Tap(Hud.Spot("fit-" + part));
            while (chosen.Walks) yield return null; yield return new WaitForSeconds(1); yield return Shot("fitting");
            var o = chosen.Who.Outfit; string face = chosen.Who.Looks.HairColour + chosen.Who.Looks.Height;
            yield return Tap(Hud.Spot("fit-face"));
            Debug.Log($"SHOTS fitting {chosen.Who.Name}: {o.Tough} {o.Pouch} {o.Guard}, new face {face != chosen.Who.Looks.HairColour + chosen.Who.Looks.Height}");
            foreach (var part in new[] { "tough", "pouch", "guard" }) yield return Tap(Hud.Spot("fit-" + part));
            yield return Tap(Hud.Spot("fit")); Choose(Owner);
            yield return new WaitForSeconds(1);
            // The free ones find a rest by themselves.
            Time.timeScale = 10; yield return new WaitForSeconds(60); Time.timeScale = 1;
            Debug.Log($"SHOTS resting: {string.Join(", ", walkers.ConvertAll(w => w.Who.Name + " " + (w.Rest == null ? "stands" : w.Rest.Kind.ToString())))}");
            yield return Shot("rest");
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

        /// <summary>Pictures of many different people, of the upgrades and of all pastimes.</summary>
        IEnumerator Gallery(string folder)
        {
            Directory.CreateDirectory(folder); int n = 0; Hud.Hide(); Eye.enabled = false;
            foreach (var w in walkers) w.gameObject.SetActive(false);
            IEnumerator Shot(string name, Vector3 at, float turn, float tilt, float far)
            {
                Eye.transform.rotation = Quaternion.Euler(tilt, turn, 0); Eye.transform.position = at - Eye.transform.forward * far;
                yield return new WaitForSeconds(0.25f); yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{++n:00}-{name}.png")); yield return null; yield return null;
            }
            var show = Shapes.Group("Показ", yard.transform, Vector3.zero);
            Walker One(Looks l, Outfit o, Vector3 at, bool owner = false)
            {
                var w = Walker.Make(show, new Person { Name = "Показ" + show.childCount, IsOwner = owner, Looks = l, Outfit = o }, at, yard.Paths); w.Chosen = true; return w;
            }
            void Clear() { foreach (Transform t in show) { t.gameObject.SetActive(false); Destroy(t.gameObject); } }
            var dice = new System.Random(5); var all = new System.Collections.Generic.List<Looks>();
            string[] from = { "english", "african_american", "mexican", "irish", "chinese", "scandinavian", "german" };
            for (int i = 0; i < 14; i++) all.Add(Looks.Roll(looks, dice, from[i % 7], i == 3 || i == 9, all));
            foreach (int i in new[] { 5, 8 }) while (all[i].Build != "stout") all[i] = Looks.Roll(looks, dice, from[i % 7], false);
            while (all[4].Build != "thin") all[4] = Looks.Roll(looks, dice, from[4], false);
            for (int half = 0; half < 2; half++)
            {
                for (int i = 0; i < 7; i++) One(all[half * 7 + i], new Outfit(), new Vector3((i - 3) * 1.05f, 0, -4));
                yield return Shot("people", new Vector3(0, 1.05f, -4), 0, 8, 6.6f);
                yield return Shot("faces", new Vector3(-1.6f, 1.75f, -4), 0, 4, 2.6f); yield return Shot("faces", new Vector3(1.6f, 1.75f, -4), 0, 4, 2.6f);
                Clear();
            }
            One(Looks.Owner(), new Outfit(), new Vector3(-1, 0, -4), true); var back = One(Looks.Owner(), new Outfit(), new Vector3(0.4f, 0, -4), true); back.transform.localRotation = Quaternion.Euler(0, 20, 0);
            yield return Shot("owner", new Vector3(-0.3f, 1.1f, -4), 0, 8, 5); yield return Shot("owner-face", new Vector3(-1, 1.8f, -4), 18, 4, 2);
            Clear();
            for (int turn = 0; turn < 2; turn++)
            {
                for (int i = 0; i < 5; i++) One(all[0], new Outfit { Tough = i == 1 || i == 4, Pouch = i == 2 || i == 4, Guard = i == 3 || i == 4 }, new Vector3((i - 2) * 1.2f, 0, -4)).transform.localRotation = Quaternion.Euler(0, turn == 0 ? 165 : 20, 0);
                yield return Shot("upgrades", new Vector3(0, 1.05f, -4), 0, 8, 5.4f);
                if (turn == 0) yield return Shot("upgrades-close", new Vector3(1.8f, 1.15f, -4), 0, 6, 4);
                Clear();
            }
            var kinds = new[] { Rest.Way.Lie, Rest.Way.Whittle, Rest.Way.Doze };
            for (int i = 0; i < 3; i++)
            {
                var rest = yard.Rests.Find(r => r.Kind == kinds[i]); var w = One(all[i * 2 + 1 == 3 ? 4 : i * 2], new Outfit(), rest.At); w.StartResting(rest);
                yield return Shot(kinds[i].ToString(), rest.At + Vector3.up * 0.5f, kinds[i] == Rest.Way.Lie ? rest.Turn + 125 : 28, 24, 4.6f);
            }
            var stout = all.Find(l => l.Build == "stout" && !l.Woman) ?? all[0];
            for (int i = 0; i < 4; i++) { var w = One(i % 2 == 0 ? all[0] : stout, new Outfit(), new Vector3(-4 + i * 1.4f, 0, -5)); w.Come(new Vector3(4 + i * 1.4f, 0, -5)); }
            yield return new WaitForSeconds(0.35f); yield return Shot("run", new Vector3(0.5f, 1, -5), 0, 10, 8);
            Clear();
            var tree = yard.Firewood[0].transform.localPosition; var man = One(all[0], new Outfit(), tree + new Vector3(1.6f, 0, 0)); man.Do(tree, 1.35f, 1.8f, true, 50, () => { }, () => { });
            yield return new WaitForSeconds(0.45f); for (int i = 0; i < 2; i++) yield return Shot("chop", man.transform.position + Vector3.up, 205, 12, 5);
            Clear();
            var own = One(Looks.Owner(), new Outfit(), new Vector3(0, 0, -5), true); own.Come(new Vector3(5, 0, -5));
            yield return new WaitForSeconds(0.3f); yield return Shot("owner-run", new Vector3(2.4f, 1, -5), 0, 10, 6);
            Application.Quit();
        }
    }
}
