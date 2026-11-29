using UnityEngine;
namespace BreakwaterKit
{
    /// <summary>
    /// Lightweight metadata only; upgrade and placement gameplay are future work.
    /// Attach future UI/production systems to these stable, uniquely named anchors.
    /// </summary>
    public sealed class BreakwaterBuildingSpot : MonoBehaviour
    {
        public string buildingId = "Building_01";
        public string modelId = "";
        [Min(0)] public int currentLevel = 1;
        public bool isUpgradeable = true;
        public Vector2 footprint = new Vector2(20,20);
    }
}
