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
                enemy.transform.position=Vector3.right*900;
                Verify(CanSee(0,enemy),"powered radar reveals ships at doubled 900-unit radius");
                enemy.transform.position=Vector3.right*901;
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
        void ValidateAirfieldCapture()
        {
            Verify(airfield&&airfield.team==-1&&VisionRange(airfield)==0&&actors.FindAll(a=>a.Alive&&a.airfieldGuard).Count==0,"airfield starts unclaimed without assigned defenders or vision");
            var saved=actors.ToArray();actors.Clear();actors.Add(airfield);
            var player=new GameObject("Capture player fixture").AddComponent<RTSActor>();
            var enemy=new GameObject("Capture enemy fixture").AddComponent<RTSActor>();
            player.kind=enemy.kind=RTSKind.Corvette;player.team=0;enemy.team=1;
            player.hp=enemy.hp=100;player.damage=enemy.damage=10;
            player.transform.position=AirfieldPosition+Vector3.right*210;
            enemy.transform.position=AirfieldPosition+Vector3.right*500;
            actors.Add(player);actors.Add(enemy);
            try
            {
                TickAirfield(10);Verify(airfield.team==-1&&airfieldCapture>.4f,"capture requires sustained presence");
                enemy.transform.position=AirfieldPosition+Vector3.left*210;
                float progress=airfieldCapture;TickAirfield(30);
                Verify(airfield.team==-1&&airfieldCapture==progress,"contested capture pauses");
                enemy.transform.position=AirfieldPosition+Vector3.right*500;
                TickAirfield(11);Verify(airfield.team==0&&VisionRange(airfield)==480,"player captures airfield and its vision");
                player.transform.position=AirfieldPosition+Vector3.right*500;
                enemy.transform.position=AirfieldPosition+Vector3.left*210;
                TickAirfield(21);Verify(airfield.team==1,"enemy can recapture airfield");
                CaptureAirfield(-1);TickAirfield(21);
                Verify(airfield.team==1,"enemy can claim the neutral airfield first");
                float health=airfield.hp;ApplyWeaponDamage(airfield,10000,Vector3.zero);
                Verify(airfield.hp==health,"airfield remains a capturable objective rather than a destructible building");
            }
            finally
            {
                CaptureAirfield(-1);airfieldContested=false;
                DestroyImmediate(player.gameObject);DestroyImmediate(enemy.gameObject);
                actors.Clear();actors.AddRange(saved);
            }
        }
        public void ValidateSkirmish()
        {
            ValidateMovementArrival();
            ValidateVisionRules();
            ValidateAirfieldCapture();
            difficulty=1;nextAttack=65;foreach(var team in teams)team.credits=1200;
            Verify(Count(0,RTSKind.Headquarters)==1&&Count(1,RTSKind.Headquarters)==1,"opposing command bases");
            Verify(teams[0].credits==teams[1].credits,"equal starting economies");
            Verify(!Has(0,RTSKind.Radar)&&Locked(0,RTSKind.Tech)=="","tech center available without radar");
            Verify(!Queue(0,RTSKind.Battleship),"capital ships require infrastructure");
            int credits=teams[0].credits;
            Verify(Queue(0,RTSKind.Shipyard)&&teams[0].credits==credits,"selecting a building enters placement without charging");
            TickQueues(0,100);Verify(!Has(0,RTSKind.Shipyard),"no construction before placement");
            Verify(!PlaceBuilding(0,teams[1].home),"cannot place in opposing base");
            Verify(FindPlacement(0,RTSKind.Shipyard,out var site)&&PlaceBuilding(0,site)&&!Has(0,RTSKind.Shipyard),"placement creates an unfinished shipyard");
            Verify(teams[0].credits==credits-Costs[(int)RTSKind.Shipyard],"placement charges building cost");
            var yardSite=actors.Find(a=>a.team==0&&a.kind==RTSKind.Shipyard);
            Verify(yardSite.Constructing&&Locked(0,RTSKind.Corvette)=="Shipyard required","unfinished shipyard cannot produce ships");
            TickActor(yardSite,100);Verify(Has(0,RTSKind.Shipyard),"completed shipyard becomes operational");
            Verify(FindPlacement(0,RTSKind.Power,out var cancelSite)&&StartConstruction(0,RTSKind.Power,cancelSite),"second construction site placed");
            var pending=actors.Find(a=>a.team==0&&a.kind==RTSKind.Power&&a.Constructing);
            int powerBefore=Power(0);TickActor(pending,2);int beforeRefund=teams[0].credits;
            int refund=Mathf.FloorToInt(Costs[(int)pending.kind]*pending.constructionLeft/pending.constructionTotal);
            CancelConstruction(pending);
            Verify(Power(0)==powerBefore&&!pending.Alive&&teams[0].credits==beforeRefund+refund,"unfinished power provides no output and cancels with remaining-cost refund");
            Verify(Locked(0,RTSKind.Carrier)=="Tech center required"&&!Queue(0,RTSKind.Carrier),"carrier locked without tech center");
            var techFixture=new GameObject("Carrier tech requirement fixture").AddComponent<RTSActor>();
            techFixture.kind=RTSKind.Tech;techFixture.team=0;techFixture.hp=100;actors.Add(techFixture);
            int savedCredits=teams[0].credits;teams[0].credits=2000;
            try
            {
                Verify(Queue(0,RTSKind.Carrier)&&teams[0].credits==2000-Costs[(int)RTSKind.Carrier],"tech center unlocks paid carrier production");
                Cancel(0,teams[0].ships,0);
                techFixture.hp=0;
                Verify(Locked(0,RTSKind.Carrier)=="Tech center required","losing tech center locks new carriers");
            }
            finally {teams[0].credits=savedCredits;actors.Remove(techFixture);DestroyImmediate(techFixture.gameObject);}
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
            int enemyCredits=teams[1].credits;EnemyCommander();Verify(actors.Exists(a=>a.team==1&&a.Constructing)&&teams[1].credits<enemyCredits,"enemy places and pays for its infrastructure");
            foreach(var siteActor in actors.ToArray())if(siteActor.team==1&&siteActor.Constructing)TickActor(siteActor,100);Verify(Has(1,RTSKind.Shipyard),"enemy completes its placed shipyard");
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
