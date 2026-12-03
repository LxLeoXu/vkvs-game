using UnityEngine;
namespace Breakwater.Combat
{
    public sealed partial class CombatGameManager
    {
        [Header("Fleet roles")]
        public UnitStats corvette=new UnitStats(ShipClass.Corvette,210,21,85,44,.65f,10,5);
        public UnitStats frigate=new UnitStats(ShipClass.Frigate,280,17,70,78,.55f,8,6);
        public UnitStats siegeCruiser=new UnitStats(ShipClass.Cruiser,360,10,38,140,5.5f,85,8);
        readonly ShipClass[] shopTypes={ShipClass.Corvette,ShipClass.Frigate,ShipClass.Destroyer,ShipClass.Cruiser,ShipClass.Battleship};
        readonly int[] shipSupplyCosts={140,220,280,400,650},shipAlloyCosts={60,90,120,180,280};
        readonly string[] shipRoles={"Fast-firing close-range raider","Rapid-fire escort; prioritizes aircraft","Mobile rapid-fire escort","Long-range heavy escort","Long-range heavy hitter"};
        const int FleetCapacity=20;
        int FleetCount=>units.FindAll(u=>!u.enemy&&!u.Air).Count;
        UnitStats ShipProfile(ShipClass type)
        {
            switch(type)
            {
                case ShipClass.Corvette:return corvette;
                case ShipClass.Frigate:return frigate;
                case ShipClass.Cruiser:return cruiser;
                case ShipClass.Battleship:return battleship;
                case ShipClass.Carrier:return carrierStats;
                default:return destroyer;
            }
        }
        string ShipModel(ShipClass type)
        {
            switch(type)
            {
                case ShipClass.Corvette:return "BW_Ship_Tideglass_Corvette";
                case ShipClass.Frigate:return "BW_Ship_Seaglass_Patrol";
                case ShipClass.Cruiser:return "BW_Ship_Eclipse_Cruiser";
                case ShipClass.Battleship:return "BW_Ship_Obsidian_Battleship";
                default:return "BW_Ship_Deepcurrent_Destroyer";
            }
        }
        float ShipLength(ShipClass type)=>type==ShipClass.Corvette?17:type==ShipClass.Frigate?20:type==ShipClass.Battleship?29:type==ShipClass.Cruiser?26:23;
        bool BuyShip(int index,Island port)=>QueueProduction(islands.IndexOf(port),true,index);
        CombatUnit DeployShip(int index,Island port)
        {
            var type=shopTypes[index];var profile=ShipProfile(type);
            Vector3 spawn=Vector3.zero;bool available=false;
            for(int i=0;i<32;i++)
            {
                float angle=i*Mathf.PI*2/32;
                var candidate=port.position+new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle))*128;
                if(units.Exists(u=>u.Alive&&!u.Air&&CombatUnit.FlatDistance(u.transform.position,candidate)<u.stats.radius+profile.radius+5))continue;
                spawn=candidate;available=true;break;
            }
            if(!available)return null;
            string name;
            do{name=type+" "+campaign.nextShipId++;}while(units.Exists(u=>u.name==name));
            var ship=Spawn(name,ShipModel(type),profile,spawn,false,ShipLength(type));ship.purchased=true;
            ApplyUpgrades();
            ship.Command(UnitOrder.Moving,ClearLand(campaign.rallyPoints[islands.IndexOf(port)],profile.radius));
            notice=ship.DisplayName+" ready. Moving to rally point.";return ship;
        }
        void SailToPort(Island port)
        {
            var ships=selection.FindAll(u=>u.Alive&&!u.enemy&&!u.Air);
            for(int i=0;i<ships.Count;i++)
            {
                float angle=i*Mathf.PI*2/Mathf.Max(1,ships.Count);
                var destination=port.position+new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle))*128;
                ships[i].Command(UnitOrder.Moving,destination);
            }
            SetMoveMarkers(UnitOrder.Moving,ships);
            notice="Sailing "+ships.Count+" ships to "+port.name+".";
        }
        void RestorePurchasedShips()
        {
            foreach(var saved in campaign.ships)
            {
                if(!saved.purchased||string.IsNullOrEmpty(saved.id)||units.Exists(u=>u.name==saved.id))continue;
                if(System.Array.IndexOf(shopTypes,saved.shipClass)<0||FleetCount>=FleetCapacity)continue;
                var ship=Spawn(saved.id,ShipModel(saved.shipClass),ShipProfile(saved.shipClass),islands[0].position+Vector3.back*128,false,ShipLength(saved.shipClass));
                ship.purchased=true;
            }
        }
        void AddPatrolVariety()
        {
            // Append reinforcements after the original spawn sequence so old saves still map correctly.
            for(int i=0;i<patrols.Count;i++)
            {
                var fleet=patrols[i];var profile=i==0?corvette:i==1?frigate:siegeCruiser;
                var unit=Spawn("Patrol "+(i+1)+" / "+(i==0?"Torpedo raider":i==1?"Air-defense escort":"Artillery cruiser"),ShipModel(profile.type),profile,ClearLand(fleet.a+Vector3.right*70,profile.radius),true,ShipLength(profile.type));
                fleet.ships.Add(unit);
            }
        }
    }
}
