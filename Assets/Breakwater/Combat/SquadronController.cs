using System.Collections.Generic;
using UnityEngine;
namespace Breakwater.Combat
{
    public sealed class SquadronController : MonoBehaviour
    {
        public string squadronId = "alpha", displayName = "Squadron Alpha";
        public List<CombatUnit> aircraft = new List<CombatUnit>();
        public CarrierController home;
        public int aircraftType;
        public UnitOrder order = UnitOrder.Docked;
        public string wingmanOrder = "FOLLOW";
        public Vector3 goal;
        public CombatUnit target;
        public CombatUnit Leader => aircraft.Find(a => a && a.Alive);
        public bool Docked => order == UnitOrder.Docked;
        public int AliveCount => aircraft.FindAll(a => a && a.Alive).Count;
        public void Command(UnitOrder next, Vector3 point, CombatUnit victim = null)
        {
            if (Docked || !Leader) return;
            order = next; goal = point; target = victim; wingmanOrder = "FOLLOW";
            for (int i=0;i<aircraft.Count;i++)
            {
                var a=aircraft[i]; if (!a.Alive) continue;
                a.follow=null;
                a.Command(next, point + new Vector3(i*10,0,-i*10), victim);
            }
        }
        public void Tick()
        {
            if (!Leader || Docked) return;
            if (order == UnitOrder.Returning)
            {
                if (!home || !home.unit.Alive) { Command(UnitOrder.Defending, Leader.transform.position); return; }
                bool landed=true;
                foreach(var a in aircraft) if(a.Alive)
                {
                    a.destination=home.unit.transform.position;
                    if(CombatUnit.FlatDistance(a.transform.position,a.destination)>18) landed=false;
                }
                if(landed && (!Leader.game.controlled || Leader.game.controlled.squadron != this)) Dock();
                return;
            }
            int slot=0;
            foreach(var a in aircraft)
            {
                if(!a.Alive || a==Leader)continue;
                slot++;
                if(wingmanOrder=="ATTACK" && target && target.Alive) {a.order=UnitOrder.Attacking;a.target=target;continue;}
                if(wingmanOrder=="DEFEND")
                {
                    var threat=a.game.NearestEnemy(Leader,a.stats.range);
                    if(threat){a.order=UnitOrder.Attacking;a.target=threat;continue;}
                }
                // Return, attack and patrol orders retain their own navigation outside direct flight.
                if(Leader.Direct || order==UnitOrder.Moving || order==UnitOrder.Following || order==UnitOrder.Idle)
                {a.order=UnitOrder.Following;a.follow=Leader;a.followOffset=new Vector3(10*slot,0,-12*slot);}
            }
        }
        public void Launch()
        {
            if(!Docked || !home || !home.unit.Alive || !Leader)return;
            if(Leader.game.ActiveSquadrons>=Leader.game.battleSquadronLimit)
            {Leader.game.notice="Battle squadron limit reached.";return;}
            order=UnitOrder.Moving;
            float lane=(home.squadrons.IndexOf(this)-1.5f)*22;
            for(int i=0;i<aircraft.Count;i++)if(aircraft[i].Alive)
            {
                var a=aircraft[i];a.order=UnitOrder.Idle;a.gameObject.SetActive(true);
                a.transform.position=home.unit.transform.position+new Vector3(lane+i*12,15,25+i*12);
                a.Command(UnitOrder.Moving,home.unit.transform.position+new Vector3(lane+i*12,15,70));
            }
        }
        public void Return()
        {
            if(!home || !home.unit.Alive)return;
            if(Leader && Leader.game.controlled && Leader.game.controlled.squadron==this)Leader.game.EnterRTS();
            Command(UnitOrder.Returning, home.unit.transform.position);
        }
        void Dock()
        {
            order=UnitOrder.Docked;
            foreach(var a in aircraft)if(a.Alive){a.order=UnitOrder.Docked;a.target=null;a.gameObject.SetActive(false);}
        }
    }
}
