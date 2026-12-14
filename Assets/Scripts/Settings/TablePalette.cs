using UnityEngine;

namespace Tactics
{
    [CreateAssetMenu(menuName = "Tactics/Table palette")]
    public sealed class TablePalette : ScriptableObject
    {
        public Material LightSquare;
        public Material DarkSquare;
        public Material Candidate;
        public Material Destination;
        public Material Selected;
        public Material Pending;
        public Material Ivory;
        public Material Charcoal;
        public Material Brass;
    }
}
