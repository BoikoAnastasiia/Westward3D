using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Westward
{
    /// <summary>Flies over the whole yard by itself: a drag moves the ground under the hand, WASD or arrows do the same, the right button or Q and E turn, the wheel zooms, space resets.</summary>
    public class YardCamera : MonoBehaviour
    {
        public float Turn = -28, Tilt = 40, Distance = 58;
        public Vector3 Look = new Vector3(5.6f, 0, 2.8f);
        /// <summary>The left button was pressed on the yard and moved. RanchGame tells clicks from drags.</summary>
        [System.NonSerialized] public bool Dragging;
        /// <summary>Stays with this man until the player moves the view.</summary>
        [System.NonSerialized] public Transform Follow;
        /// <summary>Where the plan of the whole site is looked at from above, the eye may go much higher.</summary>
        [System.NonSerialized] public bool High;
        float turn, tilt, distance, rise = 1, pull;
        Vector3 look;

        DepthOfField depth; bool film = true;
        /// <summary>The warm look of old films about the South, F turns it off and on. The colours are in Setup.cs, the profile FilmLook.</summary>
        public void Film(bool on) { film = on; var v = GameObject.Find("Плёнка"); if (v) v.GetComponent<Volume>().weight = on ? 1 : 0; }
        void Start() { var all = FindFirstObjectByType<Volume>(); if (all) all.profile.TryGet(out depth); Film(film); Snap(); }
        public void Snap() { turn = Turn; tilt = Tilt; distance = Distance; look = Look; Apply(); }

        /// <summary>In the town the eye has its own small limits.</summary>
        [System.NonSerialized] public bool Town;
        public void ResetView()
        {
            Follow = null; Turn = Town ? 0 : -28; Tilt = Town ? 37 : 40; Distance = Town ? 102 : 58; Look = Town ? Westward.Town.At + new Vector3(0, 0, 13) : new Vector3(5.6f, 0, 2.8f);
        }
        /// <summary>Flies to a house of the town and looks at its front from the street.</summary>
        public void GoTo(Vector3 at, float far)
        {
            Follow = null; Turn = 0; Tilt = 20; float above = at.y - 1, sin = Mathf.Sin(Tilt * Mathf.Deg2Rad); Distance = far + above / sin; Look = new Vector3(at.x, 0, at.z + above / Mathf.Tan(Tilt * Mathf.Deg2Rad)); Inside();
        }
        /// <summary>In the yard and in the town the player turns the eye only a little to both sides of its usual place. The checks may set any turn. A battle will have no such limit.</summary>
        public const float Swing = 30;
        [System.NonSerialized] public float Front1 = float.NaN;
        float Home => Follow && !float.IsNaN(Front1) ? Front1 : High || Town ? 0 : -28;
        public void Spin(float by) { float off = Mathf.DeltaAngle(Home, Turn); Turn = Home + Mathf.Clamp(off + by, Mathf.Min(-Swing, off), Mathf.Max(Swing, off)); Inside(); }
        /// <summary>Leaves a man: back to the usual side.</summary>
        void Free() { if (!Follow) return; Follow = null; Turn = Home + Mathf.Clamp(Mathf.DeltaAngle(Home, Turn), -Swing, Swing); Inside(); }
        /// <summary>The short way round, without full circles.</summary>
        void Inside() { turn = Turn + Mathf.DeltaAngle(Turn, turn); }
        float Wide => Mathf.Lerp(76, 30, Mathf.InverseLerp(18, 100, Distance));
        float Most => High ? 175 : Town ? 104 : 90;

        /// <summary>In the town one looks along the ground only from near. The higher the eye, the steeper it looks down: the picture is always full of the town, never of the empty land behind it.</summary>
        float Least => Follow ? 2 : Town ? Mathf.Lerp(7, 31, Mathf.InverseLerp(14, 88, Distance)) : 12;

        void Update()
        {
            var keys = Keyboard.current; var mouse = Mouse.current;
            float dt = Time.unscaledDeltaTime;
            if (keys != null)
            {
                if (keys.qKey.isPressed) Spin(90 * dt);
                if (keys.eKey.isPressed) Spin(-90 * dt);
                float x = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1 : 0) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1 : 0);
                float z = (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1 : 0) - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1 : 0);
                if (x != 0 || z != 0) Free();
                Look += Quaternion.Euler(0, Turn, 0) * new Vector3(x, 0, z) * (Distance * 1.15f * dt);
                if (keys.equalsKey.isPressed || keys.numpadPlusKey.isPressed) Distance -= 30 * dt;
                if (keys.minusKey.isPressed || keys.numpadMinusKey.isPressed) Distance += 30 * dt;
                if (keys.spaceKey.wasPressedThisFrame) ResetView(); if (keys.fKey.wasPressedThisFrame) Film(!film);
            }
            if (mouse != null)
            {
                var d = mouse.delta.ReadValue();
                if (mouse.rightButton.isPressed) { Spin(d.x * 0.25f); Tilt -= d.y * 0.18f; }
                else if (Dragging && d != Vector2.zero)
                {
                    // The ground goes almost twice as far as the hand, so the yard is crossed with one movement.
                    Free(); float metres = 3.8f * distance * Mathf.Tan(GetComponent<Camera>().fieldOfView * Mathf.Deg2Rad / 2) / Screen.height;
                    Look -= Quaternion.Euler(0, turn, 0) * new Vector3(d.x, 0, d.y / Mathf.Max(0.35f, Mathf.Sin(tilt * Mathf.Deg2Rad))) * metres; look = Look;
                }
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0)
                {
                    float was = Distance; Distance = Mathf.Clamp(Distance * Mathf.Exp(-Mathf.Clamp(wheel, -3, 3) * 0.06f), Follow ? 1.8f : 4, Most);
                    // What is under the mouse comes nearer, not the middle of the screen.
                    var ray = GetComponent<Camera>().ScreenPointToRay(mouse.position.ReadValue());
                    if (!Follow && wheel > 0 && ray.direction.y < -0.05f) { var at = ray.GetPoint(-ray.origin.y / ray.direction.y); at.y = 0; if ((at - Look).magnitude < Distance * 1.5f) Look = Vector3.Lerp(at, Look, Distance / was); }
                }
            }
            float chest = 1;
            if (Follow)
            {
                // From afar the eye looks at his chest, near at his face, wherever it is: a man may stand, sit or lie.
                var man = Follow.GetComponent<Walker>(); var aim = man ? Vector3.Lerp(man.Face1, man.Chest1, Mathf.InverseLerp(2, 6, Distance)) : Follow.position + Vector3.up;
                Look = aim; chest = Mathf.Max(0.25f, aim.y - Mathf.Max(0, Land.Height(aim.x, aim.z)));
            }
            Distance = Mathf.Clamp(Distance, Follow ? 1.8f : 4, Most); Tilt = Mathf.Clamp(Tilt, Least, 75);
            Look = Town ? Westward.Town.At + new Vector3(Mathf.Clamp(Look.x, -Wide, Wide), 0, Mathf.Clamp(Look.z - Westward.Town.At.z, -22, Mathf.Lerp(56, 26, Mathf.InverseLerp(20, 100, Distance)))) : new Vector3(Mathf.Clamp(Look.x, -62, 46), 0, Mathf.Clamp(Look.z, -66, 44));
            if (Town)
            {
                // Behind the rails there is nothing to see: no corner of the picture goes further than a strip right behind them.
                var cam = GetComponent<Camera>(); float up = Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2), aside = up * cam.aspect, least = 999; var turned = Quaternion.Euler(Tilt, Turn, 0); var from = Look + Vector3.up - turned * Vector3.forward * Distance;
                foreach (int s in new[] { -1, 1 }) { var d = turned * new Vector3(s * aside, -up, 1); if (d.y < -0.01f) least = Mathf.Min(least, from.z - from.y * d.z / d.y); } least -= Westward.Town.At.z; if (least < Westward.Town.Edge1) Look.z += Westward.Town.Edge1 - least;
            }
            float k = 1 - Mathf.Exp(-10 * dt);
            turn = Mathf.Lerp(turn, Turn, k); tilt = Mathf.Lerp(tilt, Tilt, k);
            distance = Mathf.Lerp(distance, Distance, k); look = Vector3.Lerp(look, Look, k);
            rise = Mathf.Lerp(rise, chest, k);
            Apply();
        }

        void Apply()
        {
            transform.rotation = Quaternion.Euler(tilt, turn, 0);
            // Never inside a rock or under a hill.
            Vector3 from = look + Vector3.up * (rise + Mathf.Max(0, Land.Height(look.x, look.z))), back = -transform.forward; float far = distance;
            if (Physics.SphereCast(from, 0.5f, back, out var rock, distance, 1 << Yard.Rocks)) far = Mathf.Max(1.5f, rock.distance);
            float need = distance - far; pull = Mathf.Lerp(pull, need, 1 - Mathf.Exp((need > pull ? -14 : -4) * Time.unscaledDeltaTime));
            var at = from + back * (distance - pull); at.y = Mathf.Max(at.y, Land.Height(at.x, at.z) + 0.8f); transform.position = at;
            if (!depth) return;
            depth.active = Follow && distance < 9; depth.gaussianStart.value = distance * 1.5f; depth.gaussianEnd.value = distance * 1.5f + 14;
        }
    }
}
