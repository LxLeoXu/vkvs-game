using UnityEngine;
using UnityEngine.SceneManagement;
namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        Texture2D dark,card,hover,gold;
        GUIStyle title,label,small,button,number;
        void Styles()
        {
            if(dark)return;
            dark=Texture(new Color(.043f,.098f,.145f));card=ButtonTexture(new Color(.082f,.169f,.227f),new Color(.165f,.27f,.33f));hover=ButtonTexture(new Color(.12f,.255f,.306f),new Color(.39f,.79f,.76f));gold=Texture(new Color(.36f,.78f,.73f));
            title=new GUIStyle(GUI.skin.label){fontSize=20,fontStyle=FontStyle.Bold,clipping=TextClipping.Clip};title.normal.textColor=new Color(.39f,.81f,.76f);
            label=new GUIStyle(GUI.skin.label){fontSize=15,wordWrap=true,clipping=TextClipping.Clip};label.normal.textColor=new Color(.87f,.92f,.93f);
            small=new GUIStyle(label){fontSize=13};small.normal.textColor=new Color(.57f,.69f,.73f);
            number=new GUIStyle(label){fontSize=20,fontStyle=FontStyle.Bold};
            button=new GUIStyle(GUI.skin.button){fontSize=14,wordWrap=true,padding=new RectOffset(14,14,9,9),border=new RectOffset(3,3,3,3),margin=new RectOffset(2,2,2,2),clipping=TextClipping.Clip};
            button.normal.background=card;button.hover.background=hover;button.active.background=gold;button.onNormal.background=gold;button.onHover.background=hover;button.focused.background=hover;button.onActive.background=gold;
            button.normal.textColor=button.hover.textColor=button.active.textColor=button.onNormal.textColor=Color.white;
        }
        Texture2D Texture(Color c){var t=new Texture2D(1,1);t.SetPixel(0,0,c);t.Apply();return t;}
        Texture2D ButtonTexture(Color fill,Color edge)
        {
            var t=new Texture2D(8,8);t.filterMode=FilterMode.Bilinear;t.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<8;y++)for(int x=0;x<8;x++)t.SetPixel(x,y,x==0||x==7||y==0||y==7?edge:fill);
            t.Apply();return t;
        }
        void Panel(Rect r)
        {
            GUI.DrawTexture(r,dark);GUI.color=new Color(.16f,.27f,.33f);
            GUI.DrawTexture(new Rect(r.x,r.y,r.width,1),Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(r.x,r.y,1,r.height),Texture2D.whiteTexture);GUI.color=Color.white;
        }
        readonly System.Collections.Generic.Dictionary<GUIStyle,System.Collections.Generic.Dictionary<int,GUIStyle>> fittedStyles=new System.Collections.Generic.Dictionary<GUIStyle,System.Collections.Generic.Dictionary<int,GUIStyle>>();
        void FitLabel(Rect rect,string text,GUIStyle source,bool wrap=false)
        {
            if(!fittedStyles.TryGetValue(source,out var sizes)){sizes=new System.Collections.Generic.Dictionary<int,GUIStyle>();fittedStyles[source]=sizes;}
            var content=new GUIContent(text);GUIStyle fitted=source;
            for(int size=source.fontSize;size>=10;size--)
            {
                int key=size*2+(wrap?1:0);
                if(!sizes.TryGetValue(key,out fitted)){fitted=new GUIStyle(source){fontSize=size,wordWrap=wrap,clipping=TextClipping.Clip};sizes[key]=fitted;}
                if(fitted.CalcHeight(content,rect.width)<=rect.height&&(wrap||fitted.CalcSize(content).x<=rect.width))break;
            }
            GUI.Label(rect,content,fitted);
        }
        bool Button(string text,bool enabled=true)
        {
            GUI.enabled=enabled;
            float height=Mathf.Max(34,button.CalcHeight(new GUIContent(text),280));
            bool result=GUILayout.Button(text,button,GUILayout.Height(height),GUILayout.MinWidth(0));GUI.enabled=true;return result;
        }
        void OnGUI()
        {
            if(!view)return;Styles();
            if(menu!=MenuPage.None)return;
            foreach(var a in actors)if(CanSee(0,a))
            {
                var p=view.WorldToScreenPoint(a.transform.position+Vector3.up*(a.Building?34:16));
                if(p.z<=0||!view.pixelRect.Contains(p))continue;
                Rect r=new Rect(p.x-25,Screen.height-p.y,50,5);GUI.color=Color.black;GUI.DrawTexture(r,Texture2D.whiteTexture);
                r.width*=a.hp/a.maxHp;GUI.color=a.team==0?new Color(.25f,.8f,.67f):new Color(.85f,.36f,.3f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
                if(a.Constructing)
                {
                    var progress=new Rect(p.x-25,Screen.height-p.y+7,50,4);GUI.color=Color.black;GUI.DrawTexture(progress,Texture2D.whiteTexture);
                    progress.width*=1-a.constructionLeft/a.constructionTotal;GUI.color=new Color(1,.7f,.2f);GUI.DrawTexture(progress,Texture2D.whiteTexture);GUI.color=Color.white;
                }
                if(selected.Contains(a))FitLabel(new Rect(p.x-55,Screen.height-p.y-24,150,22),Names[(int)a.kind],small);
            }
            DrawPatrolHealth();
            if(dragging)
            {
                var r=Rect.MinMaxRect(Mathf.Min(Pointer.x,dragStart.x),Screen.height-Mathf.Max(Pointer.y,dragStart.y),Mathf.Max(Pointer.x,dragStart.x),Screen.height-Mathf.Min(Pointer.y,dragStart.y));
                GUI.color=new Color(.2f,.85f,.7f,.2f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
            }
            GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1600f,Screen.height/900f,1));
            Panel(new Rect(0,0,1600,54));Panel(new Rect(1248,54,352,846));Panel(new Rect(0,729,1248,171));
            FitLabel(new Rect(18,10,410,35),"BREAKWATER",title);
            FitLabel(new Rect(470,12,230,30),"CREDITS  "+teams[0].credits,number);
            FitLabel(new Rect(725,15,230,28),"POWER  "+Demand(0)+" / "+Power(0)+(Powered(0)?"":"  LOW"),label);
            FitLabel(new Rect(1010,15,220,28),"FLEET  "+ShipCount(0)+" / 40",label);
            FitLabel(new Rect(1258,15,180,28),"SKIRMISH  "+Mathf.FloorToInt(elapsed/60).ToString("00")+":"+Mathf.FloorToInt(elapsed%60).ToString("00"),label);
            if(GUI.Button(new Rect(1450,10,132,34),"Menu [Esc]",button)){OpenMenu(MenuPage.Pause);return;}
            DrawRadar(new Rect(1268,74,312,202));
            DrawAirfieldStatus();
            FitLabel(new Rect(1268,289,312,26),"PRODUCTION",title);
            buildTab=GUI.SelectionGrid(new Rect(1268,325,312,34),buildTab,new[]{"STRUCTURES","SHIPS"},2,button);
            GUILayout.BeginArea(new Rect(1268,373,312,470));sidebarScroll=GUILayout.BeginScrollView(sidebarScroll,false,true);
            GUILayout.BeginVertical(GUILayout.Width(286));
            if(buildTab==0)DrawConstructionSites();else {DrawAirfieldProduction();DrawQueue(teams[0].ships);}
            int start=buildTab==0?1:7,end=buildTab==0?7:(int)RTSKind.Airfield;
            for(int i=start;i<end;i++)
            {
                var kind=(RTSKind)i;string reason=Locked(0,kind);
                if(Button(Names[i]+"\n$"+Costs[i]+"  /  "+Times[i]+"s",reason==""))Queue(0,kind);
                if(reason!="")GUILayout.Label(reason,small);GUILayout.Space(10);
            }
            GUILayout.EndVertical();GUILayout.EndScrollView();GUILayout.EndArea();
            FitLabel(new Rect(1268,856,312,36),Powered(0)?"POWER: OK":"LOW POWER - production at 50%",small);
            DrawSelectionPanel();
            if(ended)DrawResult();
        }
        void DrawQueue(System.Collections.Generic.List<RTSQueueItem> queue)
        {
            if(queue.Count==0){GUILayout.Label("Queue empty",small);return;}
            var head=queue[0];GUILayout.Label(Names[(int)head.kind].ToUpperInvariant(),label);
            GUILayout.Label(head.left<=0?"READY - waiting for launch space":"Building: "+Mathf.CeilToInt(head.left)+"s",small);
            Rect progress=GUILayoutUtility.GetRect(100,7);GUI.DrawTexture(progress,card);progress.width*=1-head.left/head.total;GUI.DrawTexture(progress,gold);
            for(int i=0;i<queue.Count;i++)
                if(Button((i+1)+". "+Names[(int)queue[i].kind]+"  / Cancel",!ended)){Cancel(0,queue,i);break;}
            GUILayout.Space(10);
        }
        void DrawSelectionPanel()
        {
            FitLabel(new Rect(18,738,1210,24),placing?"PLACE "+Names[(int)placementKind].ToUpperInvariant()+" / $"+Costs[(int)placementKind]:attackMove?"ATTACK MOVE: left-click a destination.":rallyMode?"RALLY POINT: left-click water.":notice,label);
            if(selected.Count==1)
            {
                var a=selected[0];FitLabel(new Rect(18,770,365,27),Names[(int)a.kind].ToUpperInvariant(),title);
                FitLabel(new Rect(18,800,365,24),a.kind==RTSKind.Airfield?"PATROL RANGE "+AirfieldRange+" / PLANES "+airfieldPatrols.Count+" / "+AirfieldPlaneLimit:"HULL "+Mathf.CeilToInt(a.hp)+" / "+a.maxHp+(a.kind==RTSKind.Harvester?"   CARGO "+a.cargo+" / 120":""),label);
                FitLabel(new Rect(18,828,365,28),a.Constructing?"CONSTRUCTION "+Mathf.RoundToInt((1-a.constructionLeft/a.constructionTotal)*100)+"%":a.Building?(a.kind==RTSKind.Radar?"VISION "+VisionRange(a)+(Powered(a.team)?"":" / LOW POWER"):a.repair?"Repairing":""):"Order: "+a.order+(a.Armed?"   RANGE "+a.range:""),small);
            }
            else
            {
                FitLabel(new Rect(18,770,365,27),selected.Count+" UNITS SELECTED",title);
                FitLabel(new Rect(18,803,365,48),"Click or drag to select. Shift adds units.",small,true);
            }
            GUILayout.BeginArea(new Rect(410,770,820,92));GUILayout.BeginHorizontal();
            if(Button("Select fleet [Tab]")){AllCombat();}
            if(Button("Attack move [Q]",selected.Exists(a=>!a.Building&&a.Armed)&&!ended))attackMove=true;
            if(Button("Stop [X]",selected.Count>0&&!ended))StopOrders();
            if(Button("Base view")){focus=teams[0].home;zoom=240;}
            GUILayout.EndHorizontal();GUILayout.BeginHorizontal();
            if(selected.Count==1&&selected[0].Constructing)
            {
                var site=selected[0];
                int refund=Mathf.FloorToInt(Costs[(int)site.kind]*site.constructionLeft/site.constructionTotal);
                if(Button("Cancel construction / $"+refund,!ended))CancelConstruction(site);
            }
            else if(selected.Count==1&&selected[0].kind==RTSKind.Airfield)
            {
                if(Button("Buy patrol plane / $"+AirfieldPlaneCost,AirfieldPlaneLocked(0)==""))BuyAirfieldPlane(0);
            }
            else if(selected.Count==1&&selected[0].Building&&selected[0].kind!=RTSKind.Airfield)
            {
                var a=selected[0];if(Button(a.repair?"Stop repairs":"Repair ($1 / 10 HP)",!ended))a.repair=!a.repair;
                if(a.kind==RTSKind.Shipyard&&Button("Set rally point",!ended))rallyMode=true;
                if(Button("Sell for 50%",a.kind!=RTSKind.Headquarters&&!ended)){teams[0].credits+=Costs[(int)a.kind]/2;a.hp=0;a.gameObject.SetActive(false);selected.Clear();}
            }
            else if(selected.Exists(a=>a.kind==RTSKind.Harvester)&&Button("Resume harvesting",!ended))foreach(var a in selected)if(a.kind==RTSKind.Harvester)a.order=RTSOrder.Harvest;
            GUILayout.EndHorizontal();GUILayout.EndArea();
            FitLabel(new Rect(18,875,1210,21),"RIGHT CLICK: move / attack   |   MIDDLE DRAG / SCREEN EDGES: pan   |   WHEEL: zoom   |   SHIFT+1-9: save group   |   1-9: recall",small);
        }
        Vector2 RadarPoint(Vector3 p,Rect r)=>new Vector2(r.x+(p.x+Limit)/(Limit*2)*r.width,r.y+(Limit-p.z)/(Limit*2)*r.height);
        void DrawRadar(Rect r)
        {
            GUI.color=new Color(.035f,.12f,.14f);GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.color=new Color(.09f,.21f,.25f);
            for(int grid=1;grid<6;grid++)
            {
                GUI.DrawTexture(new Rect(r.x+r.width*grid/6,r.y,1,r.height),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(r.x,r.y+r.height*grid/6,r.width,1),Texture2D.whiteTexture);
            }
            foreach(var rock in rocks){var p=RadarPoint(rock.center,r);float width=rock.radius/Limit*r.width,height=rock.radius/Limit*r.height;GUI.color=new Color(.28f,.38f,.28f);GUI.DrawTexture(new Rect(p.x-width/2,p.y-height/2,width,height),Texture2D.whiteTexture);}
            foreach(var f in ore)if(f.remaining>0){var p=RadarPoint(f.position,r);GUI.color=new Color(.9f,.72f,.28f);GUI.DrawTexture(new Rect(p.x-3,p.y-3,6,6),Texture2D.whiteTexture);}
            GUI.color=Color.white;if(fogTexture)GUI.DrawTexture(r,fogTexture);
            foreach(var a in actors)if(CanSee(0,a))
            {
                var p=RadarPoint(a.transform.position,r);GUI.color=a.team<0?new Color(.65f,.68f,.7f):a.team==0?new Color(.25f,.8f,.73f):new Color(.85f,.35f,.3f);float size=a.Building?6:3;GUI.DrawTexture(new Rect(p.x-size/2,p.y-size/2,size,size),Texture2D.whiteTexture);
            }
            GUI.color=Color.white;var center=RadarPoint(focus,r);GUI.DrawTexture(new Rect(center.x-4,center.y-1,8,2),Texture2D.whiteTexture);GUI.DrawTexture(new Rect(center.x-1,center.y-4,2,8),Texture2D.whiteTexture);
            var ev=Event.current;
            if(ev.type==EventType.MouseDown&&r.Contains(ev.mousePosition))
            {
                var p=ev.mousePosition;var world=new Vector3((p.x-r.x)/r.width*Limit*2-Limit,0,Limit-(p.y-r.y)/r.height*Limit*2);
                if(ev.button==0)focus=world;else if(ev.button==1&&!ended)Order(world);ev.Use();
            }
        }
        void DrawResult()
        {
            var rect=new Rect(365,270,500,230);Panel(rect);
            FitLabel(new Rect(395,299,440,40),won?"VICTORY":"DEFEAT",title);
            FitLabel(new Rect(395,350,440,60),won?"Enemy construction yard and shipyards eliminated.":"Your construction yard and shipyards have been destroyed.",label,true);
            if(GUI.Button(new Rect(395,425,440,44),"Main menu",button))OpenMenu(MenuPage.Main);
        }
    }
}
