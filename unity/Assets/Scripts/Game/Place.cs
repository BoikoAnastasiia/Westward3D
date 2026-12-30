using UnityEngine;

namespace Westward
{
    /// <summary>Something in the yard the player can click.</summary>
    public class Place : MonoBehaviour
    {
        public string Title, Job;
        public float LabelHeight = 3;
        /// <summary>The name is seen all the time, otherwise only under the mouse.</summary>
        public bool Named = true;
        /// <summary>The way there from the middle of the yard. The last point is the place of work.</summary>
        public Vector3[] Way = new Vector3[0];
        /// <summary>The man goes out of sight there.</summary>
        public bool Away;

        GameObject ring;

        public static Place Add(Transform on, string title, Vector3 centre, Vector3 size, float ringRadius)
        {
            var p = on.gameObject.AddComponent<Place>();
            p.Title = title;
            p.Also(centre, size);
            if (ringRadius > 0)
            {
                p.ring = Shapes.Ring(on, new Vector3(centre.x, 0, centre.z), ringRadius, "#FFD66B");
                p.ring.SetActive(false);
            }
            return p;
        }

        /// <summary>One more part that can be clicked, for example the stream behind its sign.</summary>
        public void Also(Vector3 centre, Vector3 size)
        {
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = centre; box.size = size;
        }

        public void Glow(bool on)
        {
            if (ring) ring.SetActive(on);
            else transform.localScale = Vector3.one * (on ? 1.05f : 1);
        }
    }
}
