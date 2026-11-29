using System.Collections.Generic;
using UnityEngine;
namespace Breakwater.Combat
{
    public sealed class CarrierController : MonoBehaviour
    {
        public CombatUnit unit;
        public int hangarLevel=1, aircraftCapacity=8, battleSquadronLimit=6;
        public List<SquadronController> squadrons=new List<SquadronController>();
        public int ActiveSquadrons => squadrons.FindAll(s=>!s.Docked && s.Leader).Count;
        public bool Assign(SquadronController squad)
        {
            int count=0;foreach(var s in squadrons) count+=s.aircraft.Count;
            if(count+squad.aircraft.Count>aircraftCapacity || squadrons.Contains(squad))return false;
            squadrons.Add(squad);squad.home=this;return true;
        }
    }
}
