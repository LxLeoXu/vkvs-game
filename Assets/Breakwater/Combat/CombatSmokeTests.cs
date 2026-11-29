using System;
using System.Collections;
using UnityEngine;
namespace Breakwater.Combat
{
    public sealed partial class CombatGameManager
    {
        public bool Testing {get;private set;}
        void Check(bool condition,string name)
        {if(!condition){Testing=false;throw new Exception("BREAKWATER COMBAT FAIL: "+name);}Debug.Log("BREAKWATER COMBAT PASS: "+name);}
        // Explicitly invoked in the disposable battle scene; campaign saves are never touched.
        public IEnumerator SmokeTests()
        {
            Testing=true;
            Check(units.Count==9 && alpha.aircraft.Count==2,"five player ships, two fighters, two enemies");
            SelectFleet();Check(selection.Count==5,"fleet selection");
            UseGroup(1,true);selection.Clear();UseGroup(1,false);
            Check(selection.Count==5,"saved fleet group recall");
            formation=2;Issue(UnitOrder.Moving,new Vector3(0,0,-25));
            Check(selection[0].destination!=selection[1].destination,"distinct formation destinations");
            var ship=selection[0];var initial=ship.transform.position;
            yield return new WaitForSeconds(3);
            Check(Vector3.Distance(initial,ship.transform.position)>5,"RTS ship navigation");
            Select(ship);EnterDirect();Check(controlled==ship,"direct ship mode");EnterRTS();
            Check(ship.order==UnitOrder.Moving,"previous ship order preserved");
            Check(ChangeAircraftType(1),"docked aircraft type selection");
            alpha.Launch();Check(!alpha.Docked&&alpha.aircraft.TrueForAll(a=>a.gameObject.activeSelf),"carrier launch");
            Check(!ChangeAircraftType(2),"aircraft type locked during flight");
            Select(alpha.Leader);EnterDirect();
            var before=ship.transform.position;var fighterStart=controlled.transform.position;
            yield return new WaitForSeconds(3);
            Check(controlled&&controlled.Air,"direct fighter mode");
            Check(Vector3.Distance(fighterStart,controlled.transform.position)>10,"direct fighter forward flight");
            Check(Vector3.Distance(before,ship.transform.position)>1,"ship AI continues during direct flight");
            Check(alpha.aircraft[1].order==UnitOrder.Following,"wingman formation");
            alpha.Return();Check(controlled==null,"return exits direct flight");
            float deadline=Time.time+40;
            while(!alpha.Docked&&Time.time<deadline)yield return null;
            Check(alpha.Docked && alpha.aircraft.TrueForAll(a=>!a.gameObject.activeSelf),"both fighters return and dock");
            var enemy=units.Find(u=>u.enemy&&u.Alive);
            Check(enemy!=null,"enemy fixture alive");
            enemy.transform.position=ship.transform.position+new Vector3(20,0,0);
            float hp=enemy.health;ship.target=enemy;ship.order=UnitOrder.Attacking;
            yield return new WaitForSeconds(4);
            Check(enemy.health<hp,"combat reduces enemy health");
            Select(ship);EnterDirect();ship.health=0;DestroyUnit(ship);
            Check(controlled==null&&!ship.gameObject.activeSelf,"destroyed controlled ship returns to RTS");
            Select(alpha.Leader);UseGroup(2,true);
            var oldLeader=alpha.Leader;oldLeader.health=0;DestroyUnit(oldLeader);
            Check(selection.Count==1&&selection[0]==alpha.Leader,"selection transfers to surviving wingman");
            selection.Clear();UseGroup(2,false);
            Check(selection.Count==1&&selection[0]==alpha.Leader,"saved squadron group survives leader loss");
            UseGroup(1,false);
            Check(!selection.Contains(ship),"group excludes destroyed ship");
            Testing=false;notice="SMOKE TEST PASS — restart battle for a fresh session.";
            Debug.Log("BREAKWATER COMBAT ALL TESTS PASSED");
        }
    }
}
