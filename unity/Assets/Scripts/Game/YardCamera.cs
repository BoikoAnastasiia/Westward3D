using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Westward
{
    /// <summary>A drag over the ground turns, also Q and E or the right button, the wheel zooms, WASD or arrows move, space resets.</summary>
    public class YardCamera : MonoBehaviour
    {
        public float Turn = -28, Tilt = 40, Distance = 58;
        public Vector3 Look = new Vector3(5.6f, 0, 2.8f);
        /// <summary>The left button was pressed on the yard and moved. RanchGame tells clicks from drags.</summary>
        [System.NonSerialized] public bool Dragging;
        /// <summary>Stays with this man until the player moves the view.</summary>
        [System.NonSerialized] public Transform Follow;
        float turn, tilt, distance, rise = 1;
        Vector3 look;

        DepthOfField depth;
        void Start() { var all = FindFirstObjectByType<Volume>(); if (all) all.profile.TryGet(out depth); Snap(); }
        public void Snap() { turn = Turn; tilt = Tilt; distance = Distance; look = Look; Apply(); }

        public void ResetView() { Follow = null; Turn = -28; Tilt = 40; Distance = 58; Look = new Vector3(5.6f, 0, 2.8f); }

        void Update()
        {
            var keys = Keyboard.current; var mouse = Mouse.current;
            float dt = Time.unscaledDeltaTime;
            if (keys != null)
            {
                if (keys.qKey.isPressed) Turn += 90 * dt;
                if (keys.eKey.isPressed) Turn -= 90 * dt;
                float x = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1 : 0) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1 : 0);
                float z = (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1 : 0) - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1 : 0);
                if (x != 0 || z != 0) Follow = null;
                Look += Quaternion.Euler(0, Turn, 0) * new Vector3(x, 0, z) * (Distance * 0.7f * dt);
                if (keys.equalsKey.isPressed || keys.numpadPlusKey.isPressed) Distance -= 30 * dt;
                if (keys.minusKey.isPressed || keys.numpadMinusKey.isPressed) Distance += 30 * dt;
                if (keys.spaceKey.wasPressedThisFrame) ResetView();
            }
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed || Dragging)
                {
                    var d = mouse.delta.ReadValue();
                    Turn += d.x * 0.25f; Tilt -= d.y * 0.18f;
                }
                float wheel = mouse.scroll.ReadValue().y;
                if (wheel != 0) Distance *= Mathf.Exp(-Mathf.Clamp(wheel, -3, 3) * 0.06f);
            }
            if (Follow) Look = Follow.position;
            Tilt = Mathf.Clamp(Tilt, Follow ? 2 : 12, 75); Distance = Mathf.Clamp(Distance, Follow ? 1.8f : 5, 74);
            Look = new Vector3(Mathf.Clamp(Look.x, -22, 24), 0, Mathf.Clamp(Look.z, -19, 30));
            float k = 1 - Mathf.Exp(-10 * dt);
            turn = Mathf.Lerp(turn, Turn, k); tilt = Mathf.Lerp(tilt, Tilt, k);
            distance = Mathf.Lerp(distance, Distance, k); look = Vector3.Lerp(look, Look, k);
            // Beside a man the eye goes from his chest to his face.
            rise = Mathf.Lerp(rise, Follow ? Mathf.Lerp(1.68f, 1, Mathf.InverseLerp(2, 6, Distance)) : 1, k);
            Apply();
        }

        void Apply()
        {
            transform.rotation = Quaternion.Euler(tilt, turn, 0);
            transform.position = look + Vector3.up * rise - transform.forward * distance;
            if (!depth) return;
            depth.active = Follow && distance < 9; depth.gaussianStart.value = distance * 1.5f; depth.gaussianEnd.value = distance * 1.5f + 14;
        }
    }
}
