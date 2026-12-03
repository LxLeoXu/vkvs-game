using UnityEngine;
using UnityEngine.InputSystem;
namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        float nextAttack=65;
        int enemyMix;
        void EnemyCommander()
        {
            var enemy=teams[1];var home=enemy.home;
            BuyEnemyAirfieldPatrol();
            var threats=actors.FindAll(a=>a.Alive&&a.team==0&&CanSee(1,a)&&actors.Exists(b=>b.Alive&&b.team==1&&b.Building&&b.kind!=RTSKind.Airfield&&Flat(a.transform.position,b.transform.position)<300));
            var combat=actors.FindAll(a=>a.Alive&&a.team==1&&!a.Building&&a.Armed&&!a.airfieldGuard);
            foreach(var a in actors)if(a.Operational&&a.team==1&&a.Building)a.repair=a.hp<a.maxHp*.7f&&enemy.credits>120;
            foreach(var a in combat)
            {
                if(a.hp<a.maxHp*.25f&&Flat(a.transform.position,home)>160){a.order=RTSOrder.Return;var yard=actors.Find(y=>y.Operational&&y.team==1&&y.kind==RTSKind.Shipyard);a.goal=yard?yard.transform.position+Vector3.back*70:home;a.target=null;}
            }
            if(!actors.Exists(a=>a.Alive&&a.team==1&&a.Constructing)&&Has(1,RTSKind.Headquarters))
            {
                RTSKind? next=null;
                if(!Has(1,RTSKind.Refinery))next=RTSKind.Refinery;
                else if(Power(1)<Demand(1)+40)next=RTSKind.Power;
                else if(!Has(1,RTSKind.Shipyard))next=RTSKind.Shipyard;
                else if(Count(1,RTSKind.Turret)<(threats.Count>0?3:1))next=RTSKind.Turret;
                else if(Count(1,RTSKind.Refinery)<2&&elapsed>90)next=RTSKind.Refinery;
                else if(!Has(1,RTSKind.Radar)&&combat.Count>=3)next=RTSKind.Radar;
                else if(!Has(1,RTSKind.Tech))next=RTSKind.Tech;
                else if(Count(1,RTSKind.Refinery)<3&&enemy.credits>700)next=RTSKind.Refinery;
                else if(Count(1,RTSKind.Turret)<3&&enemy.credits>700)next=RTSKind.Turret;
                if(next.HasValue)Queue(1,next.Value);
            }
            if(enemy.ships.Count<2&&Has(1,RTSKind.Shipyard))
            {
                if(Count(1,RTSKind.Harvester)<Count(1,RTSKind.Refinery)&&!enemy.ships.Exists(j=>j.kind==RTSKind.Harvester))Queue(1,RTSKind.Harvester);
                else
                {
                    RTSKind[] mix=Has(1,RTSKind.Tech)?new[]{RTSKind.Destroyer,RTSKind.Cruiser,RTSKind.Corvette,RTSKind.Battleship,RTSKind.Carrier}:new[]{RTSKind.Corvette,RTSKind.Destroyer,RTSKind.Frigate};
                    if(Queue(1,mix[enemyMix%mix.Length]))enemyMix++;
                }
            }
            if(threats.Count>0)
            {
                enemy.status="Defending base";
                foreach(var a in combat)if(a.hp>a.maxHp*.25f&&Flat(a.transform.position,home)<550)
                {
                    var target=threats[0];float distance=float.MaxValue;
                    foreach(var t in threats){float d=Flat(a.transform.position,t.transform.position);if(d<distance){distance=d;target=t;}}
                    a.target=target;a.order=RTSOrder.Attack;
                }
                return;
            }
            var available=combat.FindAll(a=>a.hp>a.maxHp*.5f&&(a.order==RTSOrder.Hold||Flat(a.transform.position,home)<200));
            if(elapsed>=nextAttack&&available.Count>=(difficulty==0?4:3))
            {
                enemy.status="Launching attack group";nextAttack=elapsed+(difficulty==0?65:difficulty==2?30:45);
                // The commander sends scouts toward the opposing base; targets are acquired locally in combat.
                bool captureAirfield=airfield&&airfield.team!=1;
                Vector3 objective=captureAirfield?AirfieldPosition+Vector3.right*105:teams[0].home;
                if(!captureAirfield&&enemyMix%2==0)objective+=new Vector3(130,0,-80);
                for(int i=0;i<available.Count;i++){available[i].order=RTSOrder.Assault;available[i].goal=objective+new Vector3(i%3*32,0,-i/3*32);available[i].target=null;}
            }
            else enemy.status="Harvesting and reinforcing";
            // Raid exposed, visible harvesters and prioritize production structures once the attack arrives.
            foreach(var a in combat)if(a.order==RTSOrder.Assault||a.order==RTSOrder.Hold)
            {
                RTSActor target=null;float score=float.MaxValue;
                foreach(var other in actors)if(other.Alive&&other.kind!=RTSKind.Airfield&&other.team==0&&CanSee(1,other)&&Flat(a.transform.position,other.transform.position)<280)
                {
                    float value=Flat(a.transform.position,other.transform.position)*(other.kind==RTSKind.Harvester?.5f:other.kind==RTSKind.Shipyard?.7f:1);
                    if(value<score){score=value;target=other;}
                }
                if(target){a.target=target;a.order=RTSOrder.Attack;}
            }
        }
        Vector3 Ground(Vector2 p)
        {
            var ray=view.ScreenPointToRay(p);return new Plane(Vector3.up,Vector3.zero).Raycast(ray,out var distance)?ray.GetPoint(distance):Vector3.zero;
        }
        void HandleCamera()
        {
            if(Mouse.current==null)return;var p=Pointer;float dt=Time.unscaledDeltaTime;
            bool inside=p.x>=0&&p.x<Screen.width&&p.y>=0&&p.y<Screen.height;
            if(!Application.isFocused||!Mouse.current.middleButton.isPressed||!inside)panDragging=false;
            else if(Mouse.current.middleButton.wasPressedThisFrame&&OnBattlefield(p)){panDragging=true;lastPointer=p;}
            if(panDragging){focus+=Ground(lastPointer)-Ground(p);lastPointer=p;}
            else if(Application.isFocused&&!Mouse.current.leftButton.isPressed)
            {
                float band=Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)*.06f,24,64);
                Vector2 pan=new Vector2((Held(Key.D)?1:0)-(Held(Key.A)?1:0),(Held(Key.W)?1:0)-(Held(Key.S)?1:0));
                if(inside&&edgeScrolling)pan+=new Vector2(p.x<band?-1:p.x>Screen.width-band?1:0,p.y<band?-1:p.y>Screen.height-band?1:0);
                pan=Vector2.ClampMagnitude(pan,1);var rotation=Quaternion.Euler(0,20,0);focus+=(rotation*new Vector3(pan.x,0,pan.y))*zoom*dt*panSpeed;
            }
            if(OnBattlefield(p))zoom=Mathf.Clamp(zoom*Mathf.Exp(-Mouse.current.scroll.ReadValue().y/120*wheelSensitivity),50,1000);
            focus.x=Mathf.Clamp(focus.x,-Limit,Limit);focus.z=Mathf.Clamp(focus.z,-Limit,Limit);
            float blend=1-Mathf.Exp(-10*dt);view.transform.position=Vector3.Lerp(view.transform.position,focus-view.transform.forward*2500,blend);view.orthographicSize=Mathf.Lerp(view.orthographicSize,zoom,blend);
        }
        RTSActor Pick()
        {
            var ray=view.ScreenPointToRay(Pointer);var actor=Physics.Raycast(ray,out var hit,6000)?hit.collider.GetComponentInParent<RTSActor>():null;return CanSee(0,actor)?actor:null;
        }
        void HandleCommands()
        {
            if(Mouse.current==null||ended)return;
            if(Down(Key.Escape)){placing=attackMove=rallyMode=dragging=false;}
            if(Down(Key.Tab))AllCombat();
            if(Down(Key.Q))attackMove=true;
            if(Down(Key.X))StopOrders();
            for(int i=1;i<=9;i++)if(Down((Key)((int)Key.Digit1+i-1)))
            {
                if(Shift)groups[i]=new System.Collections.Generic.List<RTSActor>(selected);
                else if(groups.TryGetValue(i,out var group)){selected.Clear();foreach(var a in group)Select(a,true);}
            }
            var mouse=Mouse.current;bool world=OnBattlefield(Pointer);
            if(mouse.rightButton.wasPressedThisFrame&&world)
            {
                if(placing||attackMove||rallyMode){placing=attackMove=rallyMode=false;return;}
                var hit=Pick();
                if(selected.Count==1&&selected[0].Operational&&selected[0].kind==RTSKind.Shipyard){selected[0].rally=ClearPoint(Ground(Pointer),16);notice="Rally point set.";return;}
                Order(Ground(Pointer),hit&&(hit.team==1||hit.kind==RTSKind.Airfield)?hit:null);
            }
            if(mouse.leftButton.wasPressedThisFrame&&world)
            {
                if(placing){if(PlaceBuilding(0,Ground(Pointer))){placing=false;notice="Construction started.";}else notice="Place on clear water near your base.";return;}
                if(rallyMode){foreach(var a in selected)if(a.kind==RTSKind.Shipyard)a.rally=ClearPoint(Ground(Pointer),16);rallyMode=false;return;}
                if(attackMove){Order(Ground(Pointer),null,true);attackMove=false;return;}
                dragging=true;dragStart=Pointer;
            }
            if(mouse.leftButton.wasReleasedThisFrame&&dragging)
            {
                dragging=false;if(!world)return;
                if(Vector2.Distance(Pointer,dragStart)<7)Select(Pick(),Shift);
                else
                {
                    if(!Shift)selected.Clear();var rect=Rect.MinMaxRect(Mathf.Min(Pointer.x,dragStart.x),Mathf.Min(Pointer.y,dragStart.y),Mathf.Max(Pointer.x,dragStart.x),Mathf.Max(Pointer.y,dragStart.y));
                    foreach(var a in actors)if(a.Alive&&a.team==0&&!a.Building){var p=view.WorldToScreenPoint(a.transform.position);if(p.z>0&&rect.Contains(p))Select(a,true);}
                }
            }
        }
        void StopOrders(){foreach(var a in selected){a.order=RTSOrder.Hold;a.target=null;}notice="Holding position.";}
        void UpdateIndicators()
        {
            foreach(var a in actors)
            {
                bool visible=a.Alive&&selected.Contains(a);a.selection.enabled=visible;a.rangeLine.enabled=visible&&a.Operational&&(a.Armed||a.kind==RTSKind.Radar);
                if(!visible)continue;
                for(int i=0;i<65;i++){float angle=i*Mathf.PI/32;var offset=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));a.selection.SetPosition(i,a.transform.position+offset*(a.radius+4)+Vector3.up);if(a.Armed||a.kind==RTSKind.Radar)a.rangeLine.SetPosition(i,a.transform.position+offset*(a.kind==RTSKind.Radar?VisionRange(a):a.range)+Vector3.up);}
            }
            placementGhost.SetActive(placing&&!ended&&OnBattlefield(Pointer));
            if(placementGhost.activeSelf){var p=Ground(Pointer);placementGhost.transform.position=p+Vector3.up;placementGhost.GetComponent<Renderer>().sharedMaterial=ValidPlacement(0,p)&&Locked(0,placementKind)==""?friendly:hostile;}
            bool marker=markedUnits.Exists(a=>a.Alive&&(a.order==RTSOrder.Attack||a.order==RTSOrder.Move||a.order==RTSOrder.Assault));
            if(markedTarget&&!CanSee(0,markedTarget))marker=false;
            orderMarker.enabled=marker&&!ended;
            if(marker)
            {
                var p=markedTarget?markedTarget.transform.position:markedPoint;float radius=markedTarget?markedTarget.radius+10:10;
                orderMarker.sharedMaterial=markedTarget?hostile:friendly;
                for(int i=0;i<65;i++){float angle=i*Mathf.PI/32;orderMarker.SetPosition(i,p+new Vector3(Mathf.Cos(angle)*radius,2,Mathf.Sin(angle)*radius));}
            }
        }
    }
}
