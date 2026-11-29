using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class NavalGame : MonoBehaviour {
 public Shader oceanShader, terrainShader;
 [Header("BreakwaterKit fleet visuals")]
 public GameObject patrolPrefab, frigatePrefab, carrierPrefab, rivalPrefab;
 GameObject KitShip(int kind,bool enemy,Vector3 position){
  var prefab=enemy?rivalPrefab:kind==2?carrierPrefab:kind==1?frigatePrefab:patrolPrefab;
  if(!prefab)return null;
  var root=new GameObject(enemy?"Rival ship":"Fleet ship");
  root.transform.SetParent(scene,false);
  var visual=Instantiate(prefab,root.transform,false);
  visual.transform.localPosition=Vector3.zero;visual.transform.localRotation=Quaternion.identity;visual.transform.localScale=Vector3.one;
  var renderers=visual.GetComponentsInChildren<Renderer>();
  if(renderers.Length==0){Destroy(root);return null;}
  Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
  float scale=(kind==2?8f:kind==1?6f:4f)/Mathf.Max(.01f,bounds.size.z);
  visual.transform.localScale=Vector3.one*scale;
  visual.transform.localPosition=new Vector3(-bounds.center.x,-bounds.min.y-.12f,-bounds.center.z)*scale;
  foreach(var c in visual.GetComponentsInChildren<Collider>())c.enabled=false;
  if(enemy){var tint=new MaterialPropertyBlock();tint.SetColor("_BaseColor",new Color(.65f,.23f,.19f));foreach(var r in renderers)r.SetPropertyBlock(tint);}
  root.transform.position=position;return root;
 }


 [Serializable] public class SaveData {public int version=2,supplies=160,alloy=80,hq=1,shipyard=1;public bool carrier;public int[] cleared=new int[3];public double storedS,storedA;public long tick;public int cargoMask;}
 class Unit {public GameObject model;public Vector3 pos,target;public float hp,maxHp,speed,damage,cooldown,wake;public bool enemy;public int kind;public string name;}
 class Effect {public GameObject obj;public float life;public Vector3 vel;public bool expand;}
 class Site {public Vector3 pos;public float radius;public GameObject root;}
 SaveData data;Camera cam;Transform scene;Material sea,foam,sand,grass,cliff,concrete,metal,deck,dark,orange,red,green,glass,white;
 GUIStyle title,h2,body,small,label,button,primary,stat;Texture2D bgTexture,panelTexture,lineTexture;bool stylesReady;
 readonly string[] names={"Maják Sever","Železný záliv","Tichý prístav"};readonly string[] facilities={"Zásobovacia stanica","Pobrežná zlievareň","Obchodný prístav"};
 readonly string[] descriptions={"Obsaď maják a obnov bezpečnú plavbu. Drž loď pri vysielači 12 sekúnd, bez nepriateľov v okolí.","Vyčisti záliv od nepriateľskej flotily. Zlievareň znovu začne dodávať materiál do prístavu.","Obnov posledný rádiový maják. Spoj celé súostrovie a odomkni vlastné súboje."};
 readonly int[] supplyRate={6,2,8},alloyRate={2,6,4};readonly Vector3[] mapPos={new Vector3(-12,0,13),new Vector3(25,0,12),new Vector3(22,0,-18)};
 readonly Vector3[] cargoPos={new Vector3(-35,0,12),new Vector3(3,0,-11),new Vector3(37,0,-5)};
 List<Unit> friends=new List<Unit>(),enemies=new List<Unit>();List<Effect> effects=new List<Effect>();List<Site> land=new List<Site>();List<GameObject> rings=new List<GameObject>();
 GameObject selectionRing,objectiveRing;int selected,level=1,selectedUnit,mode,enemyCount=3;bool customFog,customCapture,customBattle,paused,finished,won,confirmReset;float elapsed,capture,supports,repairs,saveClock,messageUntil;string message="",resultText="",savePath;Vector3 objective=new Vector3(25,0,0);bool captureMission,fog;
 Color ink=new Color(.05f,.12f,.16f,1f),panel=new Color(.075f,.17f,.21f,.97f),muted=new Color(.58f,.70f,.72f),gold=new Color(.94f,.72f,.43f);AudioSource audioSource;AudioClip shotSound;bool audioOn=true;float audioCooldown;int lastMode;

 static Vector3 PointerPosition(){
 #if ENABLE_INPUT_SYSTEM
 return Mouse.current!=null?(Vector3)Mouse.current.position.ReadValue():Vector3.zero;
 #else
 return Input.mousePosition;
 #endif
 }
 static bool PointerPressed(){
 #if ENABLE_INPUT_SYSTEM
 return Mouse.current!=null&&Mouse.current.leftButton.wasPressedThisFrame;
 #else
 return Input.GetMouseButtonDown(0);
 #endif
 }
 static bool SpacePressed(){
 #if ENABLE_INPUT_SYSTEM
 return Keyboard.current!=null&&Keyboard.current.spaceKey.wasPressedThisFrame;
 #else
 return Input.GetKeyDown(KeyCode.Space);
 #endif
 }
 static bool EscapePressed(){
 #if ENABLE_INPUT_SYSTEM
 return Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame;
 #else
 return Input.GetKeyDown(KeyCode.Escape);
 #endif
 }

 int cameraMode=-1;Vector3 cameraHome;float cameraHomeSize;
 static float WheelDelta(){
 #if ENABLE_INPUT_SYSTEM
 return Mouse.current==null?0:Mouse.current.scroll.ReadValue().y/120f;
 #else
 return Input.mouseScrollDelta.y;
 #endif
 }
 static bool ResetCameraPressed(){
 #if ENABLE_INPUT_SYSTEM
 return Keyboard.current!=null&&Keyboard.current.rKey.wasPressedThisFrame;
 #else
 return Input.GetKeyDown(KeyCode.R);
 #endif
 }
 void CameraInput(){
  if(cameraMode!=mode){cameraMode=mode;cameraHome=cam.transform.position;cameraHomeSize=cam.orthographicSize;}
  if(confirmReset||finished)return;
  if(ResetCameraPressed()){cam.transform.position=cameraHome;cam.orthographicSize=cameraHomeSize;}
  var pointer=PointerPosition();if(!cam.pixelRect.Contains(pointer))return;
  float wheel=WheelDelta();if(Mathf.Abs(wheel)<.001f)return;
  var plane=new Plane(Vector3.up,Vector3.zero);var beforeRay=cam.ScreenPointToRay(pointer);
  if(!plane.Raycast(beforeRay,out float beforeDistance))return;
  var anchor=beforeRay.GetPoint(beforeDistance);
  cam.orthographicSize=Mathf.Clamp(cam.orthographicSize*Mathf.Exp(-wheel*.12f),12f,cameraHomeSize);
  var afterRay=cam.ScreenPointToRay(pointer);
  if(plane.Raycast(afterRay,out float afterDistance)){
   var offset=anchor-afterRay.GetPoint(afterDistance);offset.y=0;cam.transform.position+=offset;
   var delta=cam.transform.position-cameraHome;delta.x=Mathf.Clamp(delta.x,-40,40);delta.z=Mathf.Clamp(delta.z,-30,30);cam.transform.position=cameraHome+delta;
  }
  if(Mathf.Approximately(cam.orthographicSize,cameraHomeSize))cam.transform.position=cameraHome;
 }

 void Start(){
  Application.runInBackground=Application.isEditor;Application.targetFrameRate=60;QualitySettings.vSyncCount=1;QualitySettings.antiAliasing=4;
  savePath=Path.Combine(Application.persistentDataPath,"breakwater-v2.json");Load();Materials();
  cam=new GameObject("Orthographic tactical camera").AddComponent<Camera>();cam.orthographic=true;cam.orthographicSize=38;cam.nearClipPlane=.3f;cam.farClipPlane=350;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.06f,.24f,.29f);cam.allowHDR=true;cam.gameObject.AddComponent<AudioListener>();
  var sun=new GameObject("Warm afternoon sun").AddComponent<Light>();sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(48,-35,0);sun.color=new Color(1,.91f,.77f);sun.intensity=1.25f;sun.shadows=LightShadows.Soft;sun.shadowStrength=.65f;
  RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(.66f,.79f,.82f);RenderSettings.ambientEquatorColor=new Color(.28f,.4f,.43f);RenderSettings.ambientGroundColor=new Color(.15f,.23f,.24f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.16f,.36f,.4f);RenderSettings.fogStartDistance=120;RenderSettings.fogEndDistance=260;
  audioSource=gameObject.AddComponent<AudioSource>();audioSource.volume=.18f;shotSound=AudioClip.Create("Soft cannon",4000,1,22050,false);float[] sound=new float[4000];var rng=new System.Random(9);for(int i=0;i<sound.Length;i++)sound[i]=(float)(rng.NextDouble()*2-1)*Mathf.Exp(-i/500f)*.4f;shotSound.SetData(sound,0);
  ShowMap();Notify("Vitaj, veliteľ. Vyber ostrov a vyplávaj na prvú misiu.");
 }
 Material Mat(string name,Color c,float smooth=.1f){var m=new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;m.color=c;m.SetFloat("_Smoothness",smooth);return m;}
 void Materials(){sea=new Material(oceanShader?oceanShader:Shader.Find("Breakwater/OceanURP"));foam=Mat("Coastal foam",new Color(.49f,.82f,.78f));sand=Mat("Warm sand",new Color(.75f,.69f,.47f));grass=Mat("Island grass",new Color(.29f,.47f,.31f));cliff=Mat("Rock walls",new Color(.38f,.44f,.39f));concrete=Mat("Harbor concrete",new Color(.56f,.60f,.55f));metal=Mat("Fleet hull",new Color(.49f,.61f,.63f),.45f);deck=Mat("Deck plating",new Color(.33f,.43f,.45f));dark=Mat("Graphite",new Color(.12f,.21f,.25f));orange=Mat("Safety gold",new Color(.95f,.61f,.22f));red=Mat("Rival fleet",new Color(.59f,.25f,.2f));green=Mat("Supply green",new Color(.35f,.6f,.43f));glass=Mat("Blue windows",new Color(.11f,.34f,.43f),.7f);white=Mat("Ivory",new Color(.85f,.86f,.72f));}
 GameObject Primitive(PrimitiveType type,string name,Vector3 pos,Vector3 scale,Material mat,Transform parent=null){var g=GameObject.CreatePrimitive(type);g.name=name;g.transform.SetParent(parent?parent:scene,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<Renderer>().sharedMaterial=mat;Destroy(g.GetComponent<Collider>());return g;}
 GameObject Box(string n,Vector3 p,Vector3 s,Material m,Transform par=null)=>Primitive(PrimitiveType.Cube,n,p,s,m,par);
 GameObject Cylinder(string n,Vector3 p,float radius,float height,Material m,Transform par=null)=>Primitive(PrimitiveType.Cylinder,n,p,new Vector3(radius*2,height*.5f,radius*2),m,par);
 void ClearWorld(){if(scene)Destroy(scene.gameObject);scene=new GameObject("World").transform;friends.Clear();enemies.Clear();effects.Clear();land.Clear();rings.Clear();selectionRing=null;objectiveRing=null;CreateWater();}
 void CreateWater(){int n=80;var verts=new Vector3[(n+1)*(n+1)];var tris=new int[n*n*6];for(int z=0;z<=n;z++)for(int x=0;x<=n;x++)verts[z*(n+1)+x]=new Vector3((x-n/2)*3,0,(z-n/2)*3);int k=0;for(int z=0;z<n;z++)for(int x=0;x<n;x++){int a=z*(n+1)+x;tris[k++]=a;tris[k++]=a+n+1;tris[k++]=a+1;tris[k++]=a+1;tris[k++]=a+n+1;tris[k++]=a+n+2;}var mesh=new Mesh{name="Animated ocean grid",vertices=verts,triangles=tris};mesh.RecalculateNormals();var g=new GameObject("Ocean");g.transform.SetParent(scene);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=sea;}
 GameObject Ring(Vector3 pos,float radius,Color color,float width=.12f){var go=new GameObject("Navigation ring");go.transform.SetParent(scene);var lr=go.AddComponent<LineRenderer>();lr.material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));lr.startColor=lr.endColor=color;lr.startWidth=lr.endWidth=width;lr.loop=true;lr.positionCount=80;for(int i=0;i<80;i++){float a=i*Mathf.PI*2/80;lr.SetPosition(i,pos+new Vector3(Mathf.Cos(a)*radius,.28f,Mathf.Sin(a)*radius));}return go;}
 Site Island(Vector3 pos,float radius,int seed,bool harbor=false){
  var root=new GameObject("Sculpted island");root.transform.SetParent(scene);root.transform.position=pos;var rng=new System.Random(seed);int n=22;float[] radii=new float[n];for(int i=0;i<n;i++)radii[i]=radius*(.86f+(float)rng.NextDouble()*.23f);
  var v=new List<Vector3>();var t=new List<int>();var colors=new List<Color>();Color[] cols={new Color(.18f,.48f,.48f),new Color(.67f,.68f,.47f),new Color(.48f,.52f,.38f),new Color(.32f,.49f,.31f),new Color(.39f,.55f,.33f)};float[] factors={1.2f,1.05f,.95f,.83f,.48f};float[] ys={-.28f,.12f,.8f,1.5f,2.0f};
  for(int r=0;r<5;r++)for(int i=0;i<n;i++){float a=i*Mathf.PI*2/n;v.Add(new Vector3(Mathf.Cos(a)*radii[i]*factors[r],ys[r]+(r>1?(float)rng.NextDouble()*.3f:0),Mathf.Sin(a)*radii[i]*factors[r]));colors.Add(cols[r]);}
  v.Add(new Vector3(0,2.1f,0));colors.Add(cols[4]);for(int r=0;r<4;r++)for(int i=0;i<n;i++){int a=r*n+i,b=r*n+(i+1)%n,c=(r+1)*n+i,d=(r+1)*n+(i+1)%n;t.AddRange(new[]{a,c,b,b,c,d});}for(int i=0;i<n;i++)t.AddRange(new[]{4*n+i,5*n,4*n+(i+1)%n});
  // Each coastal band is shaded independently for crisp low-poly cliffs.
  var vv=new Vector3[t.Count];var cc=new Color[t.Count];var tt=new int[t.Count];for(int i=0;i<t.Count;i++){vv[i]=v[t[i]];cc[i]=colors[t[i]];tt[i]=i;}var mesh=new Mesh{name="Island coast mesh",vertices=vv,triangles=tt,colors=cc};mesh.RecalculateNormals();var mf=root.AddComponent<MeshFilter>();mf.sharedMesh=mesh;var renderer=root.AddComponent<MeshRenderer>();renderer.sharedMaterial=new Material(terrainShader?terrainShader:Shader.Find("Breakwater/TerrainURP"));
  for(int j=0;j<9;j++){float a=(float)rng.NextDouble()*Mathf.PI*2,rr=radius*(.38f+(float)rng.NextDouble()*.38f);var p=new Vector3(Mathf.Cos(a)*rr,1.9f,Mathf.Sin(a)*rr);if(j<5)Palm(p,root.transform,seed+j);else Primitive(PrimitiveType.Sphere,"Coastal rock",p,new Vector3(1.6f,.9f,1.3f),cliff,root.transform);}
  var s=new Site{pos=pos,radius=radius,root=root};land.Add(s);return s;
 }
 void Palm(Vector3 p,Transform parent,int seed){var trunk=Cylinder("Palm trunk",p+Vector3.up*1.25f,.15f,2.8f,cliff,parent);trunk.transform.localRotation=Quaternion.Euler(7,seed*31,5);for(int i=0;i<5;i++){var leaf=Box("Palm leaf",p+Vector3.up*2.8f,new Vector3(.55f,.12f,2.2f),grass,parent);leaf.transform.localRotation=Quaternion.Euler(12,i*72+seed,0);leaf.transform.localPosition+=leaf.transform.forward*.7f;}}
 void Building(Transform par,Vector3 p,Vector3 size,int kind=0){Box("Building",p+Vector3.up*size.y/2,size,concrete,par);Box("Roof",p+Vector3.up*(size.y+.1f),new Vector3(size.x+.25f,.25f,size.z+.25f),kind==1?orange:deck,par);for(int i=-1;i<=1;i++)Box("Window",p+new Vector3(i*size.x*.26f,size.y*.6f,-size.z/2-.02f),new Vector3(size.x*.17f,.55f,.06f),glass,par);}
 void Lighthouse(Site s,bool restored){var p=s.root.transform;Cylinder("Tower base",new Vector3(0,2.3f,0),1.5f,.7f,concrete,p);Cylinder("Lighthouse",new Vector3(0,4.3f,0),.8f,4,white,p);Cylinder("Stripe",new Vector3(0,4.7f,0),.82f,.65f,red,p);Cylinder("Lantern",new Vector3(0,6.6f,0),1.1f,.6f,restored?green:orange,p);Cylinder("Roof",new Vector3(0,7.1f,0),1.3f,.25f,deck,p);Building(p,new Vector3(-2.8f,2,-.7f),new Vector3(2.8f,1.6f,2.5f));Pier(p,new Vector3(0,.7f,-s.radius),6);}
 void Pier(Transform p,Vector3 at,float length){Box("Pier",at+new Vector3(0,0,-length*.3f),new Vector3(2.2f,.5f,length),concrete,p);for(int k=0;k<4;k++)for(int side=-1;side<=1;side+=2)Cylinder("Piling",at+new Vector3(side*.85f,-.4f,-length*.3f+(k-1.5f)*length*.23f),.13f,2,deck,p);}
 void Harbor(Site s){var p=s.root.transform;Building(p,new Vector3(-3,2,0),new Vector3(5,3,4));Building(p,new Vector3(-3,5,0),new Vector3(2,1.5f,2));Building(p,new Vector3(3.8f,2,1),new Vector3(5,2.5f,4),1);Cylinder("Radio antenna",new Vector3(-3,8,0),.07f,3,white,p);for(int i=0;i<3;i++)Pier(p,new Vector3(-5+i*5,.65f,-s.radius),9);Crane(p,new Vector3(5,2,-5));for(int i=0;i<4;i++)Box("Cargo container",new Vector3(-6+i*2,2.6f,4),new Vector3(1.5f,1.3f,3),i%2==0?orange:green,p);}
 void Crane(Transform p,Vector3 at){Box("Crane tower",at+Vector3.up*3,new Vector3(.5f,6,.5f),orange,p);Box("Crane arm",at+new Vector3(0,6,-2),new Vector3(.5f,.5f,5),orange,p);Box("Cable",at+new Vector3(0,4,-4),new Vector3(.06f,4,.06f),dark,p);Box("Hook",at+new Vector3(0,2,-4),Vector3.one*.3f,metal,p);}
 GameObject ShipModel(int kind,bool enemy,Vector3 position){
  var kitModel=KitShip(kind,enemy,position);if(kitModel)return kitModel;
  var root=new GameObject(enemy?"Rival ship":"Fleet ship");root.transform.SetParent(scene);root.transform.position=position;float len=kind==2?8:kind==1?6:4,width=kind==2?2.8f:kind==1?1.8f:1.25f;var hullMat=enemy?red:metal;
  Vector3[] shape={new Vector3(0,0,len*.5f),new Vector3(width*.5f,0,len*.24f),new Vector3(width*.5f,0,-len*.4f),new Vector3(width*.32f,0,-len*.5f),new Vector3(-width*.32f,0,-len*.5f),new Vector3(-width*.5f,0,-len*.4f),new Vector3(-width*.5f,0,len*.24f)};
  var vertices=new List<Vector3>();for(int ring=0;ring<2;ring++)foreach(var v in shape)vertices.Add(new Vector3(v.x*(ring==0?.72f:1),ring==0?-.1f:.75f,v.z));vertices.Add(new Vector3(0,.75f,0));var tris=new List<int>();for(int i=0;i<7;i++){int next=(i+1)%7;tris.AddRange(new[]{i,next,i+7,next,next+7,i+7,i+7,next+7,14});}var mesh=new Mesh{vertices=vertices.ToArray(),triangles=tris.ToArray()};mesh.RecalculateNormals();var hull=new GameObject("Sculpted hull");hull.transform.SetParent(root.transform,false);hull.AddComponent<MeshFilter>().sharedMesh=mesh;hull.AddComponent<MeshRenderer>().sharedMaterial=hullMat;
  Box("Deck",new Vector3(0,.82f,-.2f),new Vector3(width*.8f,.15f,len*.67f),deck,root.transform);
  if(kind==2){Box("Flight deck",new Vector3(0,1,-.1f),new Vector3(width, .2f,len*.9f),dark,root.transform);for(int i=0;i<7;i++)Box("Runway marks",new Vector3(-.3f,1.12f,-2.7f+i*.8f),new Vector3(.08f,.015f,.35f),white,root.transform);Box("Carrier island",new Vector3(1,1.75f,-.2f),new Vector3(.65f,1.3f,2),metal,root.transform);for(int i=0;i<3;i++)PlaneModel(root.transform,new Vector3(.45f,1.22f,-2+i*1.3f));}
  else{Box("Bridge",new Vector3(0,1.3f,-.6f),new Vector3(width*.65f,1,len*.24f),hullMat,root.transform);Box("Bridge glass",new Vector3(0,1.6f,-.6f+len*.125f),new Vector3(width*.55f,.28f,.04f),glass,root.transform);Cylinder("Forward turret",new Vector3(0,1.07f,len*.24f),width*.23f,.35f,hullMat,root.transform);Box("Cannon barrel",new Vector3(0,1.23f,len*.31f),new Vector3(.12f,.12f,len*.2f),dark,root.transform);if(kind==1){Cylinder("Rear turret",new Vector3(0,1.08f,-len*.31f),.4f,.35f,hullMat,root.transform);for(int i=-1;i<=1;i+=2)Box("Missile housing",new Vector3(i*.53f,1,-1),new Vector3(.28f,.4f,1),dark,root.transform);}}
  Cylinder("Mast",new Vector3(kind==2?1:0,2.3f,-.5f),.045f,2,metal,root.transform);Box("Radar",new Vector3(kind==2?1:0,3.25f,-.5f),new Vector3(.9f,.1f,.15f),white,root.transform);for(int side=-1;side<=1;side+=2)Box("Navigation lamp",new Vector3(side*width*.4f,1.1f,-1),Vector3.one*.12f,side<0?red:green,root.transform);return root;
 }
 void PlaneModel(Transform par,Vector3 p){Box("Aircraft fuselage",p,new Vector3(.13f,.12f,.8f),white,par);Box("Aircraft wings",p,new Vector3(.8f,.055f,.2f),metal,par);Box("Tail",p+new Vector3(0,.12f,-.25f),new Vector3(.07f,.25f,.2f),metal,par);}
 void ShowMap(){RenderSettings.fogStartDistance=120;RenderSettings.fogEndDistance=260;mode=0;finished=false;paused=false;ClearWorld();cam.orthographicSize=36;cam.transform.position=new Vector3(0,70,-65);cam.transform.LookAt(Vector3.zero);var home=Island(new Vector3(-31,0,-19),9,11,true);Harbor(home);ShipModel(1,false,new Vector3(-29,.15f,-32));for(int i=0;i<3;i++){var s=Island(mapPos[i],i==1?7.5f:6.5f,41+i);if(i==1){Building(s.root.transform,new Vector3(0,2,0),new Vector3(5,3,4),1);Cylinder("Chimney",new Vector3(2,5,1),.45f,4,cliff,s.root.transform);Crane(s.root.transform,new Vector3(-3,2,-3));Pier(s.root.transform,new Vector3(0,.6f,-7),6);}else Lighthouse(s,data.cleared[i]>0);rings.Add(Ring(mapPos[i],10,data.cleared[i]>0?new Color(.5f,.85f,.65f,.8f):new Color(.9f,.68f,.39f,.6f),.1f));}for(int i=0;i<3;i++)if((data.cargoMask&(1<<i))==0){Box("Drifting cargo",cargoPos[i]+Vector3.up*.5f,new Vector3(1.7f,1,1.1f),orange);Ring(cargoPos[i],2.4f,gold,.06f);}UpdateSelection();}
 void ShowHarbor(){RenderSettings.fogStartDistance=120;RenderSettings.fogEndDistance=260;mode=1;ClearWorld();cam.orthographicSize=24;cam.transform.position=new Vector3(28,48,-48);cam.transform.LookAt(new Vector3(0,0,-3));var h=Island(new Vector3(0,0,5),13,11,true);Harbor(h);ShipModel(0,false,new Vector3(-5,.15f,-11));ShipModel(1,false,new Vector3(0,.15f,-12));if(data.carrier)ShipModel(2,false,new Vector3(7,.15f,-14));for(int i=1;i<data.hq;i++)Building(h.root.transform,new Vector3(-7+i*3,2,7),new Vector3(2.2f,1.5f+i,2.8f));}
 void UpdateSelection(){if(selectionRing)Destroy(selectionRing);selectionRing=Ring(mapPos[selected],10.6f,gold,.25f);}
 void BeginBattle(bool custom=false){customBattle=custom;lastMode=mode;mode=3;ClearWorld();paused=false;finished=false;elapsed=0;capture=0;selectedUnit=0;supports=data.carrier?2:0;repairs=1;captureMission=custom?customCapture:selected!=1;fog=custom?customFog:selected==0&&level>1;cam.orthographicSize=35;cam.transform.position=new Vector3(0,67,-62);cam.transform.LookAt(Vector3.zero);RenderSettings.fogStartDistance=fog?62:120;RenderSettings.fogEndDistance=fog?155:260;Island(new Vector3(-6,0,13),5.5f,102);Island(new Vector3(-4,0,-18),6.3f,103);Island(new Vector3(37,0,-18),4.8f,104);
  if(captureMission){objectiveRing=Ring(objective,8,new Color(.85f,.8f,.45f,.8f),.18f);Cylinder("Radio buoy",objective+Vector3.up*.5f,.65f,1,orange);Cylinder("Buoy antenna",objective+Vector3.up*1.7f,.06f,2,white);}
  AddUnit(false,0,new Vector3(-35,.1f,-17));AddUnit(false,1,new Vector3(-29,.1f,-22));if(data.carrier)AddUnit(false,2,new Vector3(-40,.1f,-25));int count=custom?enemyCount:2+selected+Mathf.Min(5,level-1);for(int i=0;i<count;i++)AddUnit(true,i%3==2?1:0,new Vector3(16+i%3*9,.1f,18-i/3*9));Notify("Vyber loď a klikni na more. Medzerník pozastaví boj aj počas vydávania rozkazov.");}
 void AddUnit(bool enemy,int kind,Vector3 p){float hp=enemy?65+(customBattle?2:level)*13:(kind==0?130:kind==1?230:280)*(1+(data.hq-1)*.2f);var u=new Unit{model=ShipModel(kind,enemy,p),pos=p,target=p,hp=hp,maxHp=hp,speed=enemy?3:kind==0?10.5f:kind==1?7:4.8f,damage=enemy?8+(customBattle?2:level)*1.5f:(kind==0?17:kind==1?27:9)*(1+(data.shipyard-1)*.2f),enemy=enemy,kind=kind,name=kind==0?"Hliadkový čln":kind==1?"Fregata":"Lietadlová loď"};if(enemy)enemies.Add(u);else friends.Add(u);}
 void Update(){if(data==null)return;float dt=Mathf.Min(Time.deltaTime,.05f);saveClock+=dt;audioCooldown-=dt;if(saveClock>5){Accrue();Save();saveClock=0;}cam.rect=new Rect(0,.06f,.74f,.79f);CameraInput();if(EscapePressed()){if(mode==3&&!finished)paused=!paused;else confirmReset=false;}if(mode==3&&SpacePressed()&&!finished)paused=!paused;
  if(PointerPressed()&&!finished&&!confirmReset&&cam.pixelRect.Contains(PointerPosition())){var ray=cam.ScreenPointToRay(PointerPosition());var plane=new Plane(Vector3.up,Vector3.zero);if(plane.Raycast(ray,out float distance)){var p=ray.GetPoint(distance);if(mode==0)MapClick(p);if(mode==3)BattleClick(p);}}
  if(mode==3&&!paused&&!finished){elapsed+=dt;TickUnits(friends,enemies,dt);TickUnits(enemies,friends,dt);int alive=0;foreach(var u in friends)if(u.hp>0)alive++;if(alive==0)Finish(false);else if(captureMission){bool inside=false,contested=false;foreach(var u in friends)if(u.hp>0&&Vector3.Distance(u.pos,objective)<8)inside=true;foreach(var u in enemies)if(u.hp>0&&Vector3.Distance(u.pos,objective)<13)contested=true;if(inside&&!contested)capture+=dt;if(capture>=12)Finish(true);}else{bool any=false;foreach(var u in enemies)if(u.hp>0)any=true;if(!any)Finish(true);}}
  for(int i=effects.Count-1;i>=0;i--){var e=effects[i];if(mode==3&&paused)continue;e.life-=dt;if(!e.obj||e.life<=0){if(e.obj)Destroy(e.obj);effects.RemoveAt(i);continue;}e.obj.transform.position+=e.vel*dt;if(e.expand)e.obj.transform.localScale+=(e.obj.name=="Wake"?new Vector3(.22f,0,.35f):Vector3.one)*dt*2;}
  if(mode==3){for(int i=0;i<friends.Count;i++)if(friends[i].hp>0)friends[i].model.transform.position=friends[i].pos+Vector3.up*(Mathf.Sin(Time.time*1.6f+i)*.06f);foreach(var u in enemies)if(u.hp>0)u.model.transform.position=u.pos+Vector3.up*Mathf.Sin(Time.time*1.8f)*.05f;}
 }
 void MapClick(Vector3 p){for(int i=0;i<3;i++)if(Vector3.Distance(p,mapPos[i])<10){selected=i;level=1;UpdateSelection();return;}if(Vector3.Distance(p,new Vector3(-31,0,-19))<11){ShowHarbor();return;}for(int i=0;i<3;i++)if((data.cargoMask&(1<<i))==0&&Vector3.Distance(p,cargoPos[i])<3){data.cargoMask|=1<<i;data.supplies+=25;data.alloy+=10;Save();ShowMap();Notify("Nájdený náklad: +25 zásob a +10 zliatiny.");return;}}
 void BattleClick(Vector3 p){for(int i=0;i<friends.Count;i++)if(friends[i].hp>0&&Vector3.Distance(friends[i].pos,p)<3){selectedUnit=i;return;}if(selectedUnit>=friends.Count||friends[selectedUnit].hp<=0)return;foreach(var s in land)if(Vector3.Distance(p,s.pos)<s.radius+1){Notify("Toto je pevnina. Zvoľ miesto na vode.");return;}p.x=Mathf.Clamp(p.x,-48,48);p.z=Mathf.Clamp(p.z,-28,28);p.y=.1f;friends[selectedUnit].target=p;var ring=Ring(p,1.2f,gold,.15f);effects.Add(new Effect{obj=ring,life=1.2f});}
 void TickUnits(List<Unit> units,List<Unit> opponents,float dt){foreach(var u in units){if(u.hp<=0)continue;Unit near=null;float dist=float.MaxValue;foreach(var target in opponents){if(target.hp<=0)continue;float d=Vector3.Distance(u.pos,target.pos);if(d<dist){dist=d;near=target;}}float range=(u.enemy?16.5f:19.5f)*(fog?.78f:1);if(u.enemy&&near!=null)u.target=dist>range*.8f?near.pos:u.pos;Vector3 delta=u.target-u.pos;delta.y=0;if(delta.magnitude>.3f){Vector3 direction=delta.normalized;foreach(var island in land){Vector3 off=u.pos-island.pos;off.y=0;if(off.magnitude<island.radius+4.5f&&Vector3.Dot(direction,off)<1.2f){Vector3 tangent=Vector3.Cross(Vector3.up,off.normalized);if(Vector3.Dot(tangent,direction)<0)tangent=-tangent;direction=(tangent+off.normalized*.5f).normalized;break;}}u.pos+=direction*Mathf.Min(u.speed*dt,delta.magnitude);foreach(var island in land){Vector3 off=u.pos-island.pos;off.y=0;if(off.magnitude<island.radius+1.5f)u.pos=island.pos+off.normalized*(island.radius+1.5f)+Vector3.up*.1f;}u.model.transform.rotation=Quaternion.Slerp(u.model.transform.rotation,Quaternion.LookRotation(direction),dt*4);u.wake-=dt;if(u.wake<=0){u.wake=.22f;var w=Primitive(PrimitiveType.Sphere,"Wake",u.pos-u.model.transform.forward*(u.kind==2?4:2),new Vector3(.45f,.03f,.9f),foam);effects.Add(new Effect{obj=w,life=.9f,expand=true});}}u.model.transform.position=u.pos;u.cooldown-=dt;if(near!=null&&dist<range&&u.cooldown<=0){u.cooldown=u.enemy?1.35f:1;near.hp-=u.damage;Shot(u.pos+Vector3.up,near.pos+Vector3.up,u.enemy);if(near.hp<=0){Explode(near.pos);near.model.SetActive(false);if(!near.enemy&&friends[selectedUnit]==near){for(int i=0;i<friends.Count;i++)if(friends[i].hp>0){selectedUnit=i;break;}}}}}}
 void Shot(Vector3 from,Vector3 to,bool enemy){var g=new GameObject("Tracer");g.transform.SetParent(scene);var l=g.AddComponent<LineRenderer>();l.material=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));l.positionCount=2;l.SetPosition(0,from);l.SetPosition(1,to);l.startWidth=.07f;l.endWidth=.025f;l.startColor=l.endColor=enemy?new Color(1,.4f,.2f):new Color(1,.85f,.4f);effects.Add(new Effect{obj=g,life=.1f});if(audioOn&&audioCooldown<=0){audioSource.PlayOneShot(shotSound);audioCooldown=.12f;}var splash=Primitive(PrimitiveType.Sphere,"Impact",to,Vector3.one*.4f,orange);effects.Add(new Effect{obj=splash,life=.25f,expand=true});}
 void Explode(Vector3 p){for(int i=0;i<8;i++){var g=Primitive(PrimitiveType.Sphere,"Debris and smoke",p+Vector3.up*.5f,Vector3.one*(i%2==0?.5f:.8f),i<3?orange:dark);effects.Add(new Effect{obj=g,life=1.2f+i*.1f,vel=new Vector3(UnityEngine.Random.Range(-2f,2f),UnityEngine.Random.Range(1f,3f),UnityEngine.Random.Range(-2f,2f)),expand=true});}}
 void AirSupport(){if(supports<=0||paused||finished)return;supports--;foreach(var u in enemies)if(u.hp>0){u.hp-=48;Explode(u.pos);if(u.hp<=0)u.model.SetActive(false);}for(int i=0;i<3;i++){var g=new GameObject("Air support flyover");g.transform.SetParent(scene);g.transform.position=new Vector3(-40+i*4,9,8+i*3);g.transform.rotation=Quaternion.Euler(0,90,0);g.transform.localScale=Vector3.one*3;PlaneModel(g.transform,Vector3.zero);effects.Add(new Effect{obj=g,life=3.5f,vel=Vector3.right*27});}Notify("Letecká podpora zasiahla nepriateľskú flotilu.");}
 void Repair(){if(repairs<=0||paused||finished)return;repairs--;foreach(var u in friends)if(u.hp>0)u.hp=Mathf.Min(u.maxHp,u.hp+u.maxHp*.4f);Notify("Aktívne lode opravené o 40 %.");}
 void Finish(bool victory){if(finished)return;finished=true;won=victory;if(victory&&!customBattle){Accrue();bool first=data.cleared[selected]==0;data.cleared[selected]=Mathf.Max(data.cleared[selected],level);data.supplies+=100+level*30;data.alloy+=45+level*15;data.cargoMask=0;Save();resultText=first?(Restored()==3?"Celé súostrovie je obnovené. Vlastné súboje sú odomknuté!":facilities[selected]+" začína vyrábať materiály."):"Misia dokončená. Staršie úrovne zostávajú dostupné.";}else resultText=victory?"Vlastný súboj dokončený. Nastav si ďalšiu výzvu.":"Materiály ani lode si nestratil. Skús držať flotilu spolu a použi opravu.";}
 void Load(){data=new SaveData();try{if(File.Exists(savePath)){var read=JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));if(read!=null&&read.version==2&&read.cleared!=null&&read.cleared.Length==3)data=read;}}catch(Exception e){Debug.LogWarning("Save read: "+e.Message);}if(data.tick==0)data.tick=DateTime.UtcNow.Ticks;Accrue();}
 void Accrue(){long now=DateTime.UtcNow.Ticks;double mins=Math.Max(0,Math.Min(480,(now-data.tick)/(double)TimeSpan.TicksPerMinute));int s=0,a=0;for(int i=0;i<3;i++)if(data.cleared[i]>0){s+=supplyRate[i];a+=alloyRate[i];}data.storedS=Math.Min(s*480,data.storedS+mins*s);data.storedA=Math.Min(a*480,data.storedA+mins*a);data.tick=now;}
 void Save(){try{string temp=savePath+".tmp";File.WriteAllText(temp,JsonUtility.ToJson(data,true));File.Copy(temp,savePath,true);File.Delete(temp);}catch(Exception e){Notify("Postup sa nepodarilo uložiť: "+e.Message);}}
 void OnApplicationQuit(){if(data!=null){Accrue();Save();}}void OnApplicationFocus(bool focus){if(!focus&&!Application.isEditor&&mode==3&&!finished)paused=true;if(data!=null){Accrue();Save();}}
 int Restored(){int n=0;foreach(int l in data.cleared)if(l>0)n++;return n;}
 void Notify(string text){message=text;messageUntil=Time.unscaledTime+5;}
 Texture2D Tex(Color c){var t=new Texture2D(1,1);t.SetPixel(0,0,c);t.Apply();return t;}
 GUIStyle Text(int size,Color c,FontStyle style=FontStyle.Normal){return new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=style,normal={textColor=c},wordWrap=true};}
 void Styles(){if(stylesReady)return;stylesReady=true;GUI.skin.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");bgTexture=Tex(ink);panelTexture=Tex(panel);lineTexture=Tex(new Color(.17f,.29f,.33f));title=Text(32,Color.white,FontStyle.Bold);h2=Text(23,Color.white,FontStyle.Bold);body=Text(16,new Color(.75f,.82f,.82f));small=Text(12,muted);label=Text(11,gold,FontStyle.Bold);stat=Text(26,Color.white);button=new GUIStyle(GUI.skin.button){fontSize=14,padding=new RectOffset(12,12,8,8),normal={background=Tex(new Color(.13f,.25f,.29f)),textColor=Color.white},hover={background=Tex(new Color(.2f,.36f,.4f)),textColor=Color.white},active={background=Tex(new Color(.25f,.4f,.42f)),textColor=Color.white}};primary=new GUIStyle(button){fontStyle=FontStyle.Bold,normal={background=Tex(gold),textColor=ink},hover={background=Tex(new Color(1,.81f,.56f)),textColor=ink}};}
 bool Btn(float x,float y,float w,float h,string text,bool main=false,bool enabled=true){bool old=GUI.enabled;GUI.enabled=old&&enabled;bool clicked=GUI.Button(new Rect(x,y,w,h),text,main?primary:button);GUI.enabled=old;return clicked;}
 void Txt(float x,float y,float w,float h,string text,GUIStyle style){GUI.Label(new Rect(x,y,w,h),text,style);}
 void Panel(float x,float y,float w,float h){GUI.DrawTexture(new Rect(x,y,w,h),panelTexture);}
 void OnGUI(){if(data==null||cam==null)return;Styles();GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1440f,Screen.height/900f,1));GUI.DrawTexture(new Rect(0,0,1440,82),bgTexture);Txt(28,22,390,42,"B/  BREAKWATER",title);Txt(500,19,180,36,data.supplies.ToString(),stat);Txt(500,54,180,18,"ZÁSOBY",label);Txt(670,19,180,36,data.alloy.ToString(),stat);Txt(670,54,180,18,"ZLIATINA",label);Txt(1045,25,350,25,"UNITY  /  2,5D PROTOTYP",label);
  GUI.DrawTexture(new Rect(0,82,1440,53),bgTexture);if(mode!=3){if(Btn(28,88,170,34,"01  Súostrovie"))ShowMap();if(Btn(208,88,200,34,"02  Prístav a flotila"))ShowHarbor();if(Btn(418,88,210,34,"03  Vlastné súboje")){ShowMap();mode=2;}Txt(780,98,250,25,Restored()+" / 3 OSTROVY OBNOVENÉ",label);}
  GUI.DrawTexture(new Rect(1060,82,380,764),bgTexture);GUI.DrawTexture(new Rect(0,846,1440,54),bgTexture);Txt(28,864,570,24,mode==3?"Klik: loď / pohyb · Medzerník: pauza · Koliesko: zoom · R: kamera":"Klik: ostrov / náklad · Koliesko: zoom · R: kamera.",small);if(Btn(1110,856,120,32,audioOn?"Zvuk: zapnutý":"Zvuk: vypnutý"))audioOn=!audioOn;if(Btn(1240,856,170,32,"Nová kampaň"))confirmReset=true;
  if(mode==0)MapUI();else if(mode==1)HarborUI();else if(mode==2)CustomUI();else BattleUI();
  if(Time.unscaledTime<messageUntil&&!finished){Panel(100,788,860,42);Txt(118,797,825,32,message,small);}
  if(confirmReset){GUI.DrawTexture(new Rect(0,0,1440,900),TexOnceOverlay());Panel(450,290,540,300);Txt(480,320,480,44,"Začať novú kampaň?",h2);Txt(480,380,480,70,"Vymaže sa uložený postup tejto Unity verzie. Webový prototyp zostane nezmenený.",body);if(Btn(480,500,220,48,"Zrušiť"))confirmReset=false;if(Btn(720,500,240,48,"Nová kampaň",true)){data=new SaveData{tick=DateTime.UtcNow.Ticks};selected=0;level=1;Save();confirmReset=false;ShowMap();}}
 }
 Texture2D overlay;Texture2D TexOnceOverlay(){if(!overlay)overlay=Tex(new Color(0,.03f,.05f,.78f));return overlay;}
 void MapUI(){Txt(1090,112,310,22,"OPERÁCIA 01 / DOMOVSKÉ VODY",label);Txt(1090,150,310,50,names[selected],title);Txt(1090,213,310,105,descriptions[selected],body);Txt(1090,326,310,48,data.cleared[selected]>0?"OBNOVENÉ  /  "+facilities[selected]:"PO VÝHRE  /  "+facilities[selected],label);Txt(1090,390,310,24,"NÁROČNOSŤ MISIE",small);if(Btn(1090,421,48,42,"−",false,level>1))level--;Txt(1150,428,160,32,"Úroveň "+level,h2);if(Btn(1352,421,48,42,"+",false,level<data.cleared[selected]+1))level++;Txt(1090,480,310,40,"Odmena: "+(100+level*30)+" zásob / "+(45+level*15)+" zliatiny",body);if(Btn(1090,536,310,54,"VYPLÁVAŤ  →",true))BeginBattle();Panel(1080,622,330,200);Txt(1100,643,290,24,"ZÁSOBOVACIA SIEŤ",label);int s=0,a=0;for(int i=0;i<3;i++)if(data.cleared[i]>0){s+=supplyRate[i];a+=alloyRate[i];}Txt(1100,675,290,32,"+"+s+" zásob / +"+a+" zliatiny za minútu",small);if(Btn(1100,714,290,44,"Vyzdvihnúť  "+(int)data.storedS+" / "+(int)data.storedA,false,data.storedS>=1||data.storedA>=1)){Accrue();int ss=(int)data.storedS,aa=(int)data.storedA;data.supplies+=ss;data.alloy+=aa;data.storedS-=ss;data.storedA-=aa;Save();Notify("Zásoby zo súostrovia vyzdvihnuté.");}Txt(1100,775,290,34,"Výroba aj mimo hry. Sklad: 8 hodín.",small);
  for(int i=0;i<3;i++){var p=ScreenLabel(mapPos[i]+new Vector3(0,1,-8));Panel(p.x-105,p.y,210,30);Txt(p.x-100,p.y+4,200,25,names[i]+(data.cleared[i]>0?"  ✓":""),small);}var hp=ScreenLabel(new Vector3(-31,0,-27));Panel(hp.x-100,hp.y,200,30);Txt(hp.x-90,hp.y+4,180,24,"DOMOVSKÝ PRÍSTAV",label);for(int i=0;i<3;i++)if((data.cargoMask&(1<<i))==0){var p=ScreenLabel(cargoPos[i]);Txt(p.x-30,p.y+22,80,20,"NÁKLAD",label);}}
 Vector2 ScreenLabel(Vector3 world){var p=cam.WorldToScreenPoint(world);return new Vector2(p.x/Screen.width*1440,(1-p.y/Screen.height)*900);}
 void HarborUI(){Txt(1090,112,310,24,"TVOJ DOMOVSKÝ PRÍSTAV",label);Txt(1090,150,320,55,"Od móla k flotile.",title);Txt(1090,222,310,35,"Veliteľstvo  /  Úroveň "+data.hq,h2);Txt(1090,265,310,45,"Každá úroveň pridá 20 % odolnosti lodí.",body);if(Btn(1090,320,310,46,data.hq>=3?"Dokončené":"Vylepšiť · "+160*data.hq+" / "+70*data.hq,false,data.hq<3&&data.supplies>=160*data.hq&&data.alloy>=70*data.hq)){data.supplies-=160*data.hq;data.alloy-=70*data.hq;data.hq++;Save();ShowHarbor();}Txt(1090,403,310,35,"Lodenica  /  Úroveň "+data.shipyard,h2);Txt(1090,446,310,45,"Každá úroveň pridá 20 % poškodenia.",body);if(Btn(1090,500,310,46,data.shipyard>=3?"Dokončené":"Vylepšiť · "+140*data.shipyard+" / "+85*data.shipyard,false,data.shipyard<3&&data.supplies>=140*data.shipyard&&data.alloy>=85*data.shipyard)){data.supplies-=140*data.shipyard;data.alloy-=85*data.shipyard;data.shipyard++;Save();ShowHarbor();}Txt(1090,588,310,35,"Lietadlová loď",h2);Txt(1090,632,310,70,"Dva letecké údery v každej misii. Stavba po obnove prvého ostrova.",body);if(Btn(1090,724,310,50,data.carrier?"Pripravená na nasadenie":"Postaviť · 240 / 120",true,!data.carrier&&Restored()>0&&data.supplies>=240&&data.alloy>=120)){data.supplies-=240;data.alloy-=120;data.carrier=true;Save();ShowHarbor();Notify("Lietadlová loď sa pridala k tvojej flotile.");}}
 void CustomUI(){Txt(1090,112,310,24,"PO OBNOVE SVETA",label);Txt(1090,150,310,90,"Tvoje more.\nTvoje pravidlá.",title);Txt(1090,266,310,80,Restored()==3?"Voľné súboje sú odomknuté. Vyber si podmienky a otestuj svoju flotilu.":"Najprv obnov všetky 3 ostrovy. Potom sa tu otvoria vlastné súboje.",body);GUI.enabled=Restored()==3;if(Btn(1090,390,310,48,customFog?"Počasie: hmla":"Počasie: pokojné more"))customFog=!customFog;if(Btn(1090,458,310,48,"Nepriatelia: "+enemyCount))enemyCount=enemyCount==3?5:enemyCount==5?8:3;if(Btn(1090,526,310,48,customCapture?"Cieľ: obsadiť maják":"Cieľ: zničiť flotilu"))customCapture=!customCapture;if(Btn(1090,630,310,55,"SPUSTIŤ SÚBOJ  →",true))BeginBattle(true);GUI.enabled=true;}
 void BattleUI(){Txt(28,95,520,35,customBattle?"VLASTNÝ SÚBOJ":names[selected]+"  /  Úroveň "+level,h2);Txt(1090,113,310,22,"VELITEĽSKÝ PANEL",label);Txt(1090,151,310,60,captureMission?"Obsaď maják.":"Vyčisti záliv.",title);Txt(1090,223,310,56,captureMission?"Drž loď v kruhu 12 sekúnd. Nepriateľ v okolí obsadenie zastaví.":"Znič všetky nepriateľské lode. Udrž vlastnú flotilu na hladine.",body);int alive=0;foreach(var u in enemies)if(u.hp>0)alive++;Txt(1090,300,310,35,"Čas "+Mathf.FloorToInt(elapsed/60)+":"+Mathf.FloorToInt(elapsed%60).ToString("00")+"   •   Nepriatelia "+alive,body);if(captureMission)Txt(1090,340,310,28,"Maják: "+Mathf.Min(100,Mathf.FloorToInt(capture/12*100))+" %",label);
  for(int i=0;i<friends.Count;i++){var u=friends[i];if(Btn(1090,396+i*62,310,48,(i==selectedUnit?"›  ":"")+u.name+"   "+Mathf.Max(0,Mathf.CeilToInt(u.hp/u.maxHp*100))+" %",i==selectedUnit,u.hp>0&&!finished))selectedUnit=i;}
  if(Btn(1090,601,310,44,"Letecká podpora  /  "+supports,false,supports>0&&!paused&&!finished))AirSupport();if(Btn(1090,655,310,44,"Oprava flotily  /  "+repairs,false,repairs>0&&!paused&&!finished))Repair();if(Btn(1090,722,148,44,paused?"Pokračovať":"Pauza",false,!finished))paused=!paused;if(Btn(1250,722,150,44,"Prístav")){if(paused){RenderSettings.fogStartDistance=120;RenderSettings.fogEndDistance=260;ShowMap();}else{paused=true;Notify("Misia pozastavená. Znova klikni na Prístav pre odchod bez odmeny.");}}
  foreach(var u in friends)HealthBar(u);foreach(var u in enemies)HealthBar(u);if(selectedUnit<friends.Count&&friends[selectedUnit].hp>0){var u=friends[selectedUnit];var p=ScreenLabel(u.pos);GUI.color=gold;GUI.DrawTexture(new Rect(p.x-20,p.y+32,40,3),Texture2D.whiteTexture);GUI.color=Color.white;}
  if(paused&&!finished){Panel(340,360,370,110);Txt(365,379,320,45,"PAUZA",title);Txt(365,429,320,30,"Môžeš ďalej zadávať rozkazy lodiam.",small);}
  if(finished){GUI.DrawTexture(new Rect(0,0,1440,900),TexOnceOverlay());Panel(425,235,590,430);Txt(465,268,510,26,won?"MISIA SPLNENÁ":"FLOTILA VYRADENÁ",label);Txt(465,315,510,60,won?"Dobrá práca, veliteľ.":"Skús inú taktiku.",title);Txt(465,389,510,85,resultText,body);if(won&&!customBattle)Txt(465,485,510,35,"+"+(100+level*30)+" zásob  /  +"+(45+level*15)+" zliatiny",h2);if(Btn(465,557,300,54,"SPÄŤ DO PRÍSTAVU",true)){RenderSettings.fogStartDistance=120;RenderSettings.fogEndDistance=260;ShowMap();}if(!won&&Btn(785,557,190,54,"Skúsiť znova"))BeginBattle(customBattle);}
 }
 void HealthBar(Unit u){if(u.hp<=0)return;var p=ScreenLabel(u.pos);GUI.color=new Color(.03f,.1f,.13f,.9f);GUI.DrawTexture(new Rect(p.x-24,p.y+22,48,5),Texture2D.whiteTexture);GUI.color=u.enemy?new Color(.9f,.4f,.26f):new Color(.52f,.82f,.65f);GUI.DrawTexture(new Rect(p.x-24,p.y+22,48*u.hp/u.maxHp,5),Texture2D.whiteTexture);GUI.color=Color.white;}
}

