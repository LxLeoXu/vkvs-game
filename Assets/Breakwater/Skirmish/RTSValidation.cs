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
            player.transform.position=AirfieldPosition+Vector3.right*105;
            enemy.transform.position=AirfieldPosition+Vector3.right*500;
            actors.Add(player);actors.Add(enemy);
            try
            {
                TickAirfield(10);Verify(airfield.team==-1&&airfieldCapture>.4f,"capture requires sustained presence");
                enemy.transform.position=AirfieldPosition+Vector3.left*105;
                float progress=airfieldCapture;TickAirfield(30);
                Verify(airfield.team==-1&&airfieldCapture==progress,"contested capture pauses");
                enemy.transform.position=AirfieldPosition+Vector3.right*500;
                TickAirfield(11);Verify(airfield.team==0&&VisionRange(airfield)==AirfieldRange,"player captures airfield and its vision");
                player.transform.position=AirfieldPosition+Vector3.right*500;
                enemy.transform.position=AirfieldPosition+Vector3.left*105;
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
        void ValidateAirfieldPatrols()
        {
            var saved=actors.ToArray();actors.Clear();actors.Add(airfield);
            int playerCredits=teams[0].credits,enemyCredits=teams[1].credits;
            var target=new GameObject("Patrol target fixture").AddComponent<RTSActor>();
            target.kind=RTSKind.Corvette;target.team=1;target.hp=target.maxHp=10000;
            target.transform.position=AirfieldPosition+Vector3.right*220;actors.Add(target);
            try
            {
                Verify(Limit==900&&teams[0].home==new Vector3(-580,0,-230),"original map size and base positions restored");
                Verify(airfield.radius==72.5f&&airfield.range==240&&CaptureRadius==122.5f&&airfield.visual.localScale==Vector3.one*.5f,"airfield geometry and ranges halved");
                teams[0].credits=2000;teams[1].credits=2000;
                Verify(!BuyAirfieldPlane(0)&&teams[0].credits==2000,"neutral airfield cannot sell planes");
                CaptureAirfield(0);
                TickActor(airfield,10);Verify(carrierFlights.Count==0&&target.hp==10000,"airfield no longer launches free strikes");
                Verify(!BuyAirfieldPlane(1)&&BuyAirfieldPlane(0)&&teams[0].credits==1750,"only owner can buy and pays the plane cost");
                var plane=airfieldPatrols[0].plane;
                target.transform.position=AirfieldPosition+Vector3.right*241;
                var start=plane.transform.position;
                for(int i=0;i<120;i++)TickAirfieldPatrols(.1f);
                Verify(Vector3.Distance(start,plane.transform.position)>30&&target.hp==10000,"planes patrol automatically without attacking beyond zone");
                target.transform.position=AirfieldPosition+Vector3.right*220;
                bool insideZone=true;
                for(int i=0;i<120;i++)
                {
                    TickAirfieldPatrols(.1f);
                    insideZone&=Flat(plane.transform.position,AirfieldPosition)<=AirfieldRange;
                }
                Verify(insideZone,"patrol stays inside airfield range");
                Verify(target.hp<10000,"purchased planes engage enemies inside zone");
                target.transform.position=AirfieldPosition+Vector3.right*241;float health=target.hp;
                for(int i=0;i<60;i++)TickAirfieldPatrols(.1f);
                Verify(target.hp==health,"planes disengage when target leaves zone");
                teams[0].credits=249;Verify(!BuyAirfieldPlane(0)&&teams[0].credits==249,"cannot buy without sufficient funds");
                teams[0].credits=3000;
                while(airfieldPatrols.Count<AirfieldPlaneLimit)Verify(BuyAirfieldPlane(0),"paid patrol reinforcement");
                int credits=teams[0].credits;
                Verify(!BuyAirfieldPlane(0)&&teams[0].credits==credits,"squadron cap blocks further charges");
                CaptureAirfield(1);
                Verify(airfieldPatrols.Count==0&&!plane.activeSelf,"recapture clears old owner's patrols");
                BuyEnemyAirfieldPatrol();
                Verify(airfieldPatrols.Count==1&&airfieldPatrols[0].team==1&&teams[1].credits==1750,"AI buys its own patrol through the same economy");
                ended=true;Verify(!BuyAirfieldPlane(1),"cannot buy after match ends");ended=false;
            }
            finally
            {
                ended=false;CaptureAirfield(-1);teams[0].credits=playerCredits;teams[1].credits=enemyCredits;
                DestroyImmediate(target.gameObject);actors.Clear();actors.AddRange(saved);
            }
        }
        void ValidatePatrolCombat()
        {
            var saved=actors.ToArray();var savedSelection=selected.ToArray();actors.Clear();actors.Add(airfield);selected.Clear();
            int c0=teams[0].credits,c1=teams[1].credits;
            try
            {
                for(int owner=0;owner<2;owner++)
                {
                    CaptureAirfield(owner);teams[owner].credits=10000;
                    Verify(BuyAirfieldPlane(owner),"combat fixture purchases patrol plane");
                    var plane=airfieldPatrols[0].actor;
                    var shooter=Spawn(RTSKind.Frigate,1-owner,AirfieldPosition+Vector3.right*350);
                    shooter.range=500;
                    plane.transform.position=AirfieldPosition;
                    Verify(!CanSee(shooter.team,plane)&&NearestEnemy(shooter,500)==null,"hidden planes cannot be acquired");
                    Shoot(shooter,plane);Verify(plane.hp==100,"hidden planes cannot be shot");
                    plane.transform.position=shooter.transform.position+Vector3.left*60+Vector3.up*25;
                    shooter.range=50;
                    Shoot(shooter,plane);Verify(plane.hp==100&&NearestEnemy(shooter,50)==null,"planes outside weapon range are safe");
                    shooter.range=100;
                    Verify(NearestEnemy(shooter,100)==plane,"visible enemy planes enter normal target acquisition");
                    int team=shooter.team;shooter.team=owner;Shoot(shooter,plane);shooter.team=team;
                    Verify(plane.hp==100,"patrol planes cannot receive friendly fire");
                    shooter.order=RTSOrder.Hold;TickActor(shooter,.1f);
                    Verify(plane.hp==92,"both teams automatically fire at patrol planes");
                    Shoot(shooter,plane);Verify(plane.hp==92,"plane attacks respect weapon cooldown");
                    if(owner==1)
                    {
                        selected.Clear();selected.Add(shooter);Order(plane.transform.position,plane);
                        Verify(shooter.target==plane&&shooter.order==RTSOrder.Attack,"player can focus fire on a plane");
                        selected.Clear();
                    }
                    while(airfieldPatrols.Count<AirfieldPlaneLimit)BuyAirfieldPlane(owner);
                    var destroyedObject=plane.gameObject;
                    plane.hp=shooter.damage;shooter.shotClock=0;shooter.order=RTSOrder.Attack;shooter.target=plane;
                    TickActor(shooter,.1f);
                    Verify(!plane.Alive&&!destroyedObject.activeSelf&&airfieldPatrols.Count==AirfieldPlaneLimit-1&&shooter.target==null,"shot down plane is removed and releases target and squadron slot");
                    int credits=teams[owner].credits;
                    Verify(BuyAirfieldPlane(owner)&&teams[owner].credits==credits-AirfieldPlaneCost,"replacement plane costs credits");
                    shooter.hp=0;
                    var battery=Spawn(RTSKind.Turret,1-owner,AirfieldPosition+Vector3.right*350);
                    var replacement=airfieldPatrols[airfieldPatrols.Count-1].actor;
                    replacement.transform.position=battery.transform.position+Vector3.left*60+Vector3.up*25;
                    replacement.hp=20;TickActor(battery,.1f);
                    Verify(replacement.hp==20,"unpowered battery cannot shoot planes");
                    var power=Spawn(RTSKind.Power,1-owner,battery.transform.position+Vector3.right*100);
                    TickActor(battery,.1f);Verify(!replacement.Alive,"powered battery shoots down planes");
                    ClearAirfieldPatrols();
                    foreach(var actor in actors.ToArray())if(actor!=airfield){actors.Remove(actor);DestroyImmediate(actor.gameObject);}
                }
            }
            finally
            {
                CaptureAirfield(-1);teams[0].credits=c0;teams[1].credits=c1;
                foreach(var actor in actors)if(actor!=airfield)DestroyImmediate(actor.gameObject);
                actors.Clear();actors.AddRange(saved);selected.Clear();selected.AddRange(savedSelection);
            }
        }
        public void ValidateSkirmish()
        {
            ValidateMovementArrival();
            ValidateVisionRules();
            ValidateAirfieldCapture();
            ValidateAirfieldPatrols();
            ValidatePatrolCombat();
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
