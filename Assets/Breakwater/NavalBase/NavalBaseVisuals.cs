using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
namespace Breakwater.Base {
 public sealed partial class NavalBaseGame {
  // Deterministic, reusable surface textures; no imported art dependency.
  void Surface(Material m,Color a,Color b,float tiles,int seed){
   var t=new Texture2D(128,128,TextureFormat.RGB24,true);t.name=m.name+" surface";t.wrapMode=TextureWrapMode.Repeat;
   for(int y=0;y<128;y++)for(int x=0;x<128;x++){
    float n=Mathf.PerlinNoise(x*.09f+seed,y*.09f+seed)*.65f+Mathf.PerlinNoise(x*.6f,y*.6f)*.35f;
    t.SetPixel(x,y,Color.Lerp(a,b,n));
   }t.Apply();m.color=Color.white;m.SetTexture("_BaseMap",t);m.SetTextureScale("_BaseMap",Vector2.one*tiles);
  }
  RenderPipelineAsset previousPipeline;
  UniversalRenderPipelineAsset harborPipeline;
  void OnDestroy(){if(harborPipeline){QualitySettings.renderPipeline=previousPipeline;Destroy(harborPipeline);}}
  void PrepareSurfaces(){
   previousPipeline=QualitySettings.renderPipeline;
   var active=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
   if(active){harborPipeline=Instantiate(active);harborPipeline.name="Harbor runtime lighting";harborPipeline.shadowDistance=650;harborPipeline.shadowCascadeCount=4;harborPipeline.mainLightShadowmapResolution=2048;QualitySettings.renderPipeline=harborPipeline;}
   Surface(concrete,new Color(.23f,.27f,.28f),new Color(.49f,.49f,.43f),12,12);
   Surface(rock,new Color(.16f,.20f,.17f),new Color(.46f,.42f,.29f),5,4);
   Surface(road,new Color(.055f,.07f,.075f),new Color(.16f,.17f,.16f),16,8);
   Surface(grass,new Color(.13f,.19f,.11f),new Color(.34f,.36f,.18f),2,19);
  }
  void HarborDetails(){
   var p=groups["Decorations"];
   // Segmented seawall, coping and rubber fenders provide readable scale.
   for(int i=0;i<49;i++){
    float x=-192+i*8;
    Box("Seawall coping",new Vector3(x,3.7f,-35),new Vector3(7.8f,.6f,7.8f),white,p);
    Box("Quay fender",new Vector3(x,.2f,-39.2f),new Vector3(1.6f,3.5f,.8f),dark,p);
   }
   for(int i=0;i<8;i++){
    float x=-187+i*47;
    foreach(int side in new[]{-1,1}){
     Box("Pier curb",new Vector3(x+side*4.2f,2.8f,-88),new Vector3(.45f,.45f,99),white,p);
     for(int j=0;j<9;j++)Box("Pier fender",new Vector3(x+side*4.7f,.6f,-45-j*10),new Vector3(.7f,2.4f,1.8f),dark,p);
    }
    for(int j=0;j<12;j++)Box("Pier slab joint",new Vector3(x,2.63f,-43-j*8),new Vector3(8,.025f,.12f),dark,p);
    for(int j=0;j<5;j++)Box("Hazard paint",new Vector3(x-2+j,2.91f,-136),new Vector3(.5f,.03f,2),gold,p);
    Box("Crane counterweight",new Vector3(x-5,24,-48),new Vector3(5,3,4),dark,p);
    Box("Crane operator cabin",new Vector3(x+2,20,-48),new Vector3(4,3,3),glass,p);
    for(int j=0;j<5;j++){
     var brace=Box("Crane lattice",new Vector3(x,6+j*4,-48),new Vector3(.3f,5, .3f),white,p);
     brace.transform.localRotation=Quaternion.Euler(0,0,j%2==0?18:-18);
    }
   }
   // Shore rocks and vegetation soften the military platform boundary.
   var rng=new System.Random(143);
   for(int i=0;i<65;i++){
    float a=(float)rng.NextDouble()*Mathf.PI;
    var b=GameObject.CreatePrimitive(PrimitiveType.Sphere);b.name="Shore boulder";b.transform.SetParent(groups["Terrain"]);
    b.transform.position=new Vector3(Mathf.Cos(a)*231,0,65+Mathf.Sin(a)*151);
    float size=3+(float)rng.NextDouble()*7;b.transform.localScale=new Vector3(size,size*.65f,size*.8f);b.GetComponent<Renderer>().sharedMaterial=rock;Destroy(b.GetComponent<Collider>());
   }
   for(int i=0;i<36;i++){
    float x=-192+i*10.7f,z=190+Mathf.Sin(i*2.1f)*7;
    Cylinder("Tree trunk",new Vector3(x,5,z),.6f,6,dark,p);
    for(int j=0;j<3;j++){
     var crown=GameObject.CreatePrimitive(PrimitiveType.Sphere);crown.name="Coastal tree canopy";crown.transform.SetParent(p);crown.transform.position=new Vector3(x,8+j*2,z);crown.transform.localScale=new Vector3(7-j*1.6f,5,7-j*1.6f);crown.GetComponent<Renderer>().sharedMaterial=grass;Destroy(crown.GetComponent<Collider>());
    }
   }
   foreach(float x in new[]{-100f,17f,107f})foreach(float z in new[]{-5f,60f,140f}){
    Cylinder("Streetlight",new Vector3(x,7,z),.18f,10,dark,p);Box("Streetlight luminaire",new Vector3(x+1,12,z),new Vector3(2.4f,.3f,.8f),white,p);
   }
  }
 }
}
