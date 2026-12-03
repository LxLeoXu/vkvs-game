using UnityEngine;
namespace Breakwater.Skirmish
{
    public sealed class RTSActor:MonoBehaviour
    {
        public NavalRTS game;
        public RTSKind kind;
        public RTSOrder order;
        public int team,cargo;
        public float hp,maxHp,speed,range,damage,cooldown,radius,shotClock,workClock,serviceClock;
        public Vector3 goal,rally;
        public RTSActor target;
        public Transform visual;
        public Transform turretHead,barrelAssembly,muzzle;
        public LineRenderer selection,rangeLine;
        public bool repair,airfieldGuard;
        public float constructionLeft,constructionTotal;
        public GameObject scaffold;
        public bool Constructing=>constructionLeft>0;
        public bool Operational=>Alive&&!Constructing;
        public bool Alive=>hp>0;
        public bool Building=>kind<=RTSKind.Turret||kind==RTSKind.Airfield;
        public bool Armed=>damage>0;
    }
}
