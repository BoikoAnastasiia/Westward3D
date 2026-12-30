using UnityEngine;

namespace Westward
{
    /// <summary>Something in the yard the player can click.</summary>
    public class Place : MonoBehaviour
    {
        public string Title, Hint;
        public string[] Jobs = new string[0];
        public float LabelHeight = 3;
        /// <summary>The way there from the middle of the yard. The last point is the place of work.</summary>
        public Vector3[] Way = new Vector3[0];
        /// <summary>The man leaves the plot and comes back later.</summary>
        public bool Away;

        Transform ring;

        public static Place Add(Transform on, string title, string hint, Vector3 centre, Vector3 size, float ringWidth)
        {
            var p = on.gameObject.AddComponent<Place>();
            p.Title = title; p.Hint = hint;
            var box = on.gameObject.AddComponent<BoxCollider>();
            box.center = centre; box.size = size;
            p.ring = Shapes.Post(on, new Vector3(centre.x, 0.03f, centre.z), ringWidth, 0.04f, "#F4C95D").transform;
            p.ring.gameObject.SetActive(false);
            return p;
        }

        public void Glow(bool on) { if (ring) ring.gameObject.SetActive(on); }
    }
}
