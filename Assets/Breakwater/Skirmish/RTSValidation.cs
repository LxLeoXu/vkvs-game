#if UNITY_EDITOR
using System;
using UnityEngine;
namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        void Verify(bool value,string label){if(!value)throw new Exception("RTS CHECK FAILED: "+label);Debug.Log("RTS CHECK PASSED: "+label);}
        void ValidateMovementArrival()
        {
            var fixture=new GameObject("Movement regression fixture");
            var ship=fixture.AddComponent<RTSActor>();ship.radius=8;ship.hp=ship.maxHp=210;
            var origin=new Vector3(0,0,-800);
            try
            {
                foreach(float speed in new[]{18f,28f,42f})
                foreach(float angle in new[]{0f,90f,180f,270f})
                foreach(float distance in new[]{5f,12f,30f,60f})
                foreach(float dt in new[]{1f/60,1f/30,.1f})
                {
                    ship.speed=speed;ship.order=RTSOrder.Move;
                    ship.transform.position=origin;ship.transform.rotation=Quaternion.Euler(0,angle,0);
                    var goal=origin+Vector3.forward*distance;
                    for(int step=0;step<1200&&ship.order!=RTSOrder.Hold;step++)MoveActor(ship,goal,dt);
                    if(ship.order!=RTSOrder.Hold||Flat(ship.transform.position,goal)>4.01f)
                        throw new Exception("Arrival failed: speed="+speed+" angle="+angle+" distance="+distance+" dt="+dt);
                }
                Verify(true,"ships arrive from close, side, and rear destinations at multiple frame rates");
            }
            finally { DestroyImmediate(fixture); }
        }
        void ValidateVisionRules()
        {
            var saved=actors.ToArray();actors.Clear();
            RTSActor Fixture(RTSKind kind,int team,Vector3 position)
            {
                var actor=new GameObject("Vision fixture").AddComponent<RTSActor>();
                actor.kind=kind;actor.team=team;actor.hp=actor.maxHp=100;actor.transform.position=position;
                actors.Add(actor);return actor;
            }
            try
            {
                var scout=Fixture(RTSKind.Corvette,0,Vector3.zero);
                var enemy=Fixture(RTSKind.Corvette,1,Vector3.right*181);
                var enemyBuilding=Fixture(RTSKind.Headquarters,1,Vector3.right*800);
                Verify(CanSee(0,scout)&&CanSee(0,enemyBuilding)&&!CanSee(0,enemy),"own units and enemy buildings visible; distant ships hidden");
                enemy.transform.position=Vector3.right*180;
                Verify(CanSee(0,enemy)&&CanSee(1,scout),"shared symmetric vision at sight boundary");
                enemy.transform.position=Vector3.right*400;
                var radar=Fixture(RTSKind.Radar,0,Vector3.zero);
                Verify(!CanSee(0,enemy),"unpowered radar has only local sight");
                var power=Fixture(RTSKind.Power,0,Vector3.zero);
                Verify(CanSee(0,enemy),"powered radar reveals distant ships");
                enemy.transform.position=Vector3.right*451;
                Verify(!CanSee(0,enemy),"radar sight has a finite radius");
                enemy.transform.position=Vector3.right*400;power.hp=0;
                Verify(!CanSee(0,enemy),"power loss removes extended radar sight");
                power.hp=100;radar.hp=0;
                Verify(!CanSee(0,enemy),"destroyed radar stops revealing ships");
                scout.range=500;scout.damage=50;scout.shotClock=0;
                Shoot(scout,enemy);
                Verify(enemy.hp==100&&NearestEnemy(scout,500)==null,"hidden ships cannot be acquired or fired upon");
            }
            finally
            {
                foreach(var actor in actors)DestroyImmediate(actor.gameObject);
                actors.Clear();actors.AddRange(saved);
            }
        }
        public void ValidateSkirmish()
        {
            ValidateMovementArrival();
            ValidateVisionRules();
            difficulty=1;nextAttack=65;foreach(var team in teams)team.credits=1200;
            Verify(Count(0,RTSKind.Headquarters)==1&&Count(1,RTSKind.Headquarters)==1,"opposing command bases");
            Verify(teams[0].credits==teams[1].credits,"equal starting economies");
            Verify(!Queue(0,RTSKind.Battleship),"capital ships require infrastructure");
            int credits=teams[0].credits;
            Verify(Queue(0,RTSKind.Shipyard)&&teams[0].credits==credits-Costs[(int)RTSKind.Shipyard],"construction deducts credits");
            TickQueues(0,100);Verify(teams[0].build[0].left==0&&!Has(0,RTSKind.Shipyard),"completed structure waits for placement");
            Verify(!PlaceReady(0,teams[1].home),"cannot place in opposing base");
            Verify(FindPlacement(0,RTSKind.Shipyard,out var site)&&PlaceReady(0,site)&&Has(0,RTSKind.Shipyard),"legal placement creates destructible shipyard");
            credits=teams[0].credits;Verify(Queue(0,RTSKind.Corvette),"ship production queued");
            Cancel(0,teams[0].ships,0);Verify(teams[0].credits==credits,"cancel returns paid credits");
            Verify(Queue(0,RTSKind.Corvette),"ship can be requeued");int before=Count(0,RTSKind.Corvette);
            TickQueues(0,100);Verify(Count(0,RTSKind.Corvette)==before+1,"production launches ship");
            var produced=actors.FindLast(a=>a.team==0&&a.kind==RTSKind.Corvette);
            Verify(produced.order==RTSOrder.Move,"produced ship follows rally point");
            var worker=actors.Find(a=>a.team==0&&a.kind==RTSKind.Harvester);var refinery=actors.Find(a=>a.team==0&&a.kind==RTSKind.Refinery);
            worker.transform.position=ore[0].position;worker.order=RTSOrder.Harvest;
            int resource=ore[0].remaining;TickHarvester(worker,.5f);Verify(worker.cargo==12&&ore[0].remaining==resource-12,"harvester mines finite resources");
            worker.transform.position=refinery.transform.position+Vector3.back*60;worker.order=RTSOrder.Return;credits=teams[0].credits;TickHarvester(worker,.1f);
            Verify(teams[0].credits==credits+12&&worker.cargo==0,"only delivered cargo generates income");
            Verify(Queue(0,RTSKind.Frigate),"second ship queued");
            var power=actors.Find(a=>a.team==0&&a.kind==RTSKind.Power);power.hp=0;
            float left=teams[0].ships[0].left;TickQueues(0,2);Verify(Mathf.Approximately(teams[0].ships[0].left,left-1),"destroyed power slows production");power.hp=power.maxHp;
            int enemyCredits=teams[1].credits;EnemyCommander();Verify(teams[1].build.Count>0&&teams[1].credits<enemyCredits,"enemy commander pays for its infrastructure");
            TickQueues(1,100);Verify(Has(1,RTSKind.Shipyard),"enemy places completed shipyard");
            EnemyCommander();Verify(teams[1].ships.Count>0,"enemy produces reinforcements through its queue");
            var defender=actors.Find(a=>a.team==1&&a.kind==RTSKind.Corvette);
            produced.transform.position=teams[1].home+Vector3.right*100;EnemyCommander();Verify(defender.order==RTSOrder.Attack&&defender.target,"enemy responds to base attack");
            produced.transform.position=teams[0].home;
            Spawn(RTSKind.Destroyer,1,teams[1].home+Vector3.right*70);Spawn(RTSKind.Frigate,1,teams[1].home+Vector3.back*100);
            foreach(var a in actors)if(a.team==1&&!a.Building&&a.Armed){a.order=RTSOrder.Hold;a.target=null;}
            elapsed=200;EnemyCommander();Verify(actors.Exists(a=>a.team==1&&a.order==RTSOrder.Assault),"enemy launches coordinated assault");
            var victim=actors.Find(a=>a.team==1&&a.kind==RTSKind.Power);produced.transform.position=victim.transform.position+Vector3.right*20;victim.hp=1;produced.shotClock=0;Shoot(produced,victim);
            Verify(!victim.Alive&&!victim.gameObject.activeSelf,"buildings take weapon damage and are destroyed");
            Debug.Log("BREAKWATER SKIRMISH ALL TESTS PASSED");
        }
    }
}
#endif
