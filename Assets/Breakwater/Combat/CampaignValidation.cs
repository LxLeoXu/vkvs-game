#if UNITY_EDITOR
using System;
using UnityEngine;
namespace Breakwater.Combat
{
    public sealed partial class CombatGameManager
    {
        public void ValidateCampaign()
        {
            Check(campaignMode&&islands.Count==4&&patrols.Count==3,"campaign map and three roaming fleets");
            Check(MapLimit==1620&&terrain.Count==40,"nine times the map area and 36 unnamed islands");
            Check(islandGuards.Count==12&&islandGuards.TrueForAll(g=>g.unit.Alive),"four defenders at each objective island");
            var home=islands[0];var ship=units[0];
            campaign.supplies=10000;campaign.alloy=10000;
            Check(CanService(home),"initial fleet can use home services");
            float enemyHull=patrols[0].ships[0].stats.health;
            float originalHealth=ship.stats.health;
            ship.health=originalHealth*.5f;
            Check(BuyUpgrade(true,home)&&Mathf.Approximately(ship.stats.health,originalHealth*1.2f),"hull upgrade adds twenty percent");
            Check(Mathf.Approximately(ship.health/ship.stats.health,.5f),"upgrade preserves damage ratio");
            Check(patrols[0].ships[0].stats.health==enemyHull,"upgrades do not mutate enemy profiles");
            int before=campaign.supplies,cost=RepairCost(home);
            Check(Resupply(home)&&campaign.supplies==before-cost&&ship.health==ship.stats.health,"port repair charges exact price and restores hull");
            Check(!BuyUpgrade(true,islands[1]),"unsecured island rejects purchases");
            var enemy=patrols[0].ships[0];var enemyPosition=enemy.transform.position;
            enemy.transform.position=home.position+Vector3.right*100;
            Check(!CanService(home)&&!BuyUpgrade(false,home),"nearby enemy blocks port services");enemy.transform.position=enemyPosition;
            var clear=ClearLand(home.position,10);
            Check(CombatUnit.FlatDistance(clear,home.position)>=home.radius+28-.01f,"island collision clears ship radius");
            var position=ship.transform.position;ship.transform.position=home.position+Vector3.left*160;
            var goal=home.position+Vector3.right*160;
            Check(SteerAroundLand(ship,goal)!=goal,"navigation diverts around island");
            ship.Command(UnitOrder.Moving,goal);
            for(int i=0;i<1800;i++)ship.Tick(.1f);
            Check(CombatUnit.FlatDistance(ship.transform.position,goal)<8,"ship reaches destination across an obstructing island");
            ship.transform.position=position;ship.Command(UnitOrder.Idle,position);
            Select(ship);Issue(UnitOrder.Moving,home.position);
            Check(moveMarkers.Count==1&&moveMarkers[0].ring.enabled&&moveMarkers[0].destination==ship.destination,"RTS marker matches land-adjusted destination");
            EnterDirect();UpdateMoveMarkers();Check(!moveMarkers[0].ring.enabled,"move marker hidden in direct mode");EnterRTS();
            Issue(UnitOrder.Attacking,patrols[0].a,patrols[0].ships[0]);
            Check(!moveMarkers[0].ring.enabled,"attack order clears move marker");
            Check(attackMarkerRing.enabled&&attackMarkerTarget==patrols[0].ships[0],"attack order marks enemy target");
            var victim=attackMarkerTarget;var victimPosition=victim.transform.position;
            victim.transform.position+=Vector3.right*20;UpdateAttackMarker();
            var markerCenter=(attackMarkerRing.GetPosition(0)+attackMarkerRing.GetPosition(24))*.5f;
            Check(CombatUnit.FlatDistance(markerCenter,victim.transform.position)<.01f,"attack marker follows moving target");
            victim.transform.position=victimPosition;float victimHealth=victim.health;victim.health=0;UpdateAttackMarker();
            Check(!attackMarkerRing.enabled,"attack marker clears when target dies");victim.health=victimHealth;
            ship.Command(UnitOrder.Idle,position);UpdateAttackMarker();Check(!attackMarkerRing.enabled,"attack marker clears after stop");
            Check(ship.DisplayName=="Battleship"&&patrols[0].ships[1].DisplayName=="Destroyer","class names replace individual display names");
            var screen=new Vector2(1600,900);
            Check(CombatCameraManager.EdgePan(new Vector2(1,450),screen).x==-1&&CombatCameraManager.EdgePan(new Vector2(1599,450),screen).x==1,"mouse edge pans left and right");
            Check(CombatCameraManager.EdgePan(new Vector2(800,899),screen).y==1&&CombatCameraManager.EdgePan(new Vector2(800,1),screen).y==-1,"mouse edge pans up and down");
            Check(CombatCameraManager.EdgePan(new Vector2(1400,450),screen)==Vector2.zero&&CombatCameraManager.EdgePan(new Vector2(-1,450),screen)==Vector2.zero,"UI interior and outside-window pointer do not pan");
            var guard=islandGuards[0];var station=guard.unit.transform.position;
            ship.transform.position=guard.station+Vector3.right*45;TickIslandGuards();
            Check(guard.unit.order==UnitOrder.Attacking&&guard.unit.target==ship,"island defenders engage approaching ships");
            ship.transform.position=position;guard.unit.transform.position=guard.island.position+Vector3.right*310;TickIslandGuards();
            Check(guard.unit.order==UnitOrder.Defending&&guard.unit.destination==guard.station,"defenders return to island instead of roaming away");guard.unit.transform.position=station;
            campaign.restored[0]=true;campaign.storedSupplies=campaign.storedAlloy=0;
            int incomeSupplies=campaign.supplies,incomeAlloy=campaign.alloy;
            campaign.tick=DateTime.UtcNow.AddHours(-12).Ticks;AccrueCampaign();
            Check(campaign.supplies==incomeSupplies+5760&&campaign.alloy==incomeAlloy+2400,"offline income is automatically credited up to eight hours");
            AccrueCampaign();Check(campaign.supplies==incomeSupplies+5760&&campaign.alloy==incomeAlloy+2400,"repeated income collection does not duplicate payouts");
            Check(AvailablePorts().Contains(home)&&!AvailablePorts().Contains(islands[2]),"port menus only list occupied friendly ports");
            TickCampaign();Check(patrols.TrueForAll(f=>f.ships.TrueForAll(u=>u.order==UnitOrder.Patrol)),"enemy fleets patrol when outside detection range");
            int oldCount=FleetCount,oldSupplies=campaign.supplies,oldAlloy=campaign.alloy;
            Check(BuyShip(0,home)&&FleetCount==oldCount&&campaign.production.Exists(j=>j.ship),"shipyard queues production instead of instant spawning");
            TickProduction(100);
            Check(FleetCount==oldCount+1,"completed production deploys a ship");
            var purchased=units.FindLast(u=>u.purchased);
            Check(purchased.order==UnitOrder.Moving&&purchased.destination==ClearLand(campaign.rallyPoints[0],purchased.stats.radius),"new ship moves to rally point");
            Check(purchased.purchased&&purchased.stats.type==ShipClass.Corvette&&Mathf.Approximately(purchased.stats.health,corvette.health*1.2f),"purchased ship receives hull upgrades");
            Check(campaign.supplies==oldSupplies-140&&campaign.alloy==oldAlloy-60,"shipyard deducts exact costs");
            Check(!BuyShip(1,islands[2]),"shipyard rejects purchases at unsecured ports");
            Check(!BuyShip(4,home),"capital ship production requires a tech center");
            int beforeBuild=campaign.supplies;
            Check(QueueProduction(0,false,1),"refinery construction can be queued");
            var cancelled=campaign.production.Find(j=>!j.ship);
            CancelProduction(cancelled);Check(campaign.supplies==beforeBuild,"cancelled construction refunds payment");
            Check(QueueProduction(0,false,1),"refinery can be requeued");TickProduction(100);
            Check(StructureCount(0,1)==1,"completed refinery updates base state");
            Check(QueueProduction(0,false,3),"radar construction can be queued");
            var radarJob=campaign.production.Find(j=>!j.ship);
            int oldPower=campaign.structures[0];campaign.structures[0]=0;
            float remaining=radarJob.remaining;TickProduction(2);
            Check(Mathf.Approximately(radarJob.remaining,remaining-1),"low power halves production speed");
            campaign.structures[0]=oldPower;
            enemyPosition=enemy.transform.position;enemy.transform.position=home.position+Vector3.right*100;
            remaining=radarJob.remaining;TickProduction(2);
            Check(radarJob.remaining==remaining,"contested port pauses production");enemy.transform.position=enemyPosition;
            TickProduction(100);Check(StructureCount(0,3)==1,"radar completes after port is clear");
            Check(QueueProduction(0,false,4),"radar unlocks tech center construction");
            campaign.supplies=0;Check(!BuyShip(1,home),"shipyard rejects unaffordable purchases");
            Check(patrols.TrueForAll(f=>f.ships.Count==3)&&patrols[0].ships[2].stats.type==ShipClass.Corvette&&patrols[1].ships[2].stats.type==ShipClass.Frigate&&patrols[2].ships[2].stats.range>cruiser.range,"patrols have distinct combat roles");
            SelectFleet();SailToPort(home);
            Check(selection.TrueForAll(u=>CombatUnit.FlatDistance(u.destination,home.position)<155),"port command fits the fleet inside the service ring");
            purchased.health*=.5f;
            SaveCampaign();
            string purchasedName=purchased.name;float savedHull=purchased.health;
            units.Remove(purchased);selection.Remove(purchased);purchased.gameObject.SetActive(false);
            RestorePurchasedShips();ApplyUpgrades();RestoreCampaignFleet();
            var restored=units.Find(u=>u.name==purchasedName);
            Check(restored&&restored.purchased&&Mathf.Approximately(restored.health,savedHull),"save reload reconstructs purchased ships and their damage");
            var saved=JsonUtility.FromJson<CampaignState>(System.IO.File.ReadAllText(CampaignPath));
            Check(saved.ships.Count==units.Count&&saved.hq==campaign.hq&&saved.restored[0],"campaign save contains fleet condition and progression");
            Check(saved.structures[1]==1&&saved.production.Exists(j=>!j.ship&&j.index==4)&&saved.rallyPoints.Length==4,"save contains structures, paid production queue and rally points");
            Debug.Log("BREAKWATER CAMPAIGN ALL TESTS PASSED");
        }
    }
}
#endif
