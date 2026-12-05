using UnityEngine;

namespace ITGI.Gameplay.World
{
    /// <summary>
    /// Marker for one of the 5 sequential sections of the single long route
    /// (Sticker_Peel_And_Single_Route_v1 §3.2). Sections must chain end-to-end with no gaps
    /// (section N's <see cref="zEnd"/> equals section N+1's <see cref="zStart"/>) so tests can prove
    /// the proving ground is one continuous corridor instead of the old 4 parallel lanes.
    /// </summary>
    public class SingleRouteSection : MonoBehaviour
    {
        [SerializeField] private int sectionIndex;
        [SerializeField] private float zStart;
        [SerializeField] private float zEnd;
        [SerializeField] private string sectionTitle = string.Empty;

        public int SectionIndex => sectionIndex;
        public float ZStart => zStart;
        public float ZEnd => zEnd;
        public float Length => Mathf.Max(0f, zEnd - zStart);
        public string SectionTitle => sectionTitle;

        public void Configure(int index, float startZ, float endZ, string title)
        {
            sectionIndex = index;
            zStart = startZ;
            zEnd = endZ;
            sectionTitle = title;
        }
    }
}
