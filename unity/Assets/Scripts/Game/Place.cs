using UnityEngine;

namespace Westward
{
    /// <summary>Something in the yard the player can click.</summary>
    public class Place : MonoBehaviour
    {
        public string Title, Job;
        /// <summary>A house of the town, see town.json.</summary>
        public Westward.Rules.Shop Shop;
        /// <summary>The broken part of the house, see repairs in ranch.json.</summary>
        public string Repair;
        /// <summary>The middle of the thing, when it does not stand in its own zero.</summary>
        public Vector3 Middle;
        public Vector3 Centre => transform.TransformPoint(Middle);
        public float LabelHeight = 3;
        /// <summary>The name is seen all the time, otherwise only under the mouse.</summary>
        public bool Named = true;
        /// <summary>The way there from the middle of the yard. The last point is the place of work.</summary>
        public Vector3[] Way = new Vector3[0];
        /// <summary>The man goes out of sight there.</summary>
        public bool Away;

        /// <summary>What the glowing line goes around. Empty means everything inside.</summary>
        public Transform[] Parts = new Transform[0];

        public static Place Add(Transform on, string title, Vector3 centre, Vector3 size)
        {
            var p = on.gameObject.AddComponent<Place>();
            p.Title = title;
            p.Also(centre, size);
            return p;
        }

        /// <summary>One more part that can be clicked, for example the stream behind its sign.</summary>
        public void Also(Vector3 centre, Vector3 size)
        {
            var box = gameObject.AddComponent<BoxCollider>();
            box.center = centre; box.size = size;
        }

        /// <summary>Nothing moves or grows, only a glowing line around what will change.</summary>
        public void Glow(bool on) => Outline.Set(this, on, Parts);
    }
}
