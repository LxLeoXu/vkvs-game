using UnityEngine;

namespace Breakwater.Skirmish
{
    public sealed partial class NavalRTS
    {
        const int FogSize=128;
        Texture2D fogTexture;
        Color32[] fogPixels;
        Material fogMaterial;
        float fogClock;

        public float VisionRange(RTSActor actor)
        {
            if(actor.Constructing)return 0;
            if(actor.kind==RTSKind.Airfield)return actor.team<0?0:AirfieldRange;
            if(actor.kind==RTSKind.Radar&&Powered(actor.team))return 900;
            return actor.Building?150:actor.kind==RTSKind.Harvester?110:180;
        }
        bool InVision(int team,Vector3 position)
        {
            foreach(var source in actors)if(source.Operational&&source.team==team)
            {
                var delta=source.transform.position-position;delta.y=0;
                float radius=VisionRange(source);
                if(delta.sqrMagnitude<=radius*radius)return true;
            }
            return false;
        }
        public bool CanSee(int team,RTSActor actor)
        {
            return actor&&actor.Alive&&(actor.team==team||actor.Building||InVision(team,actor.transform.position));
        }
        void CreateFog()
        {
            fogTexture=new Texture2D(FogSize,FogSize,TextureFormat.RGBA32,false);
            fogTexture.name="Live vision mask";fogTexture.wrapMode=TextureWrapMode.Clamp;fogTexture.filterMode=FilterMode.Bilinear;
            fogPixels=new Color32[FogSize*FogSize];
            fogMaterial=new Material(Resources.Load<Shader>("BreakwaterFog"));fogMaterial.mainTexture=fogTexture;
            fogMaterial.SetFloat("_MapRadius",Limit);
            // Cover the whole ocean, while the vision texture still maps only to playable space.
            Shape("Fog of war",PrimitiveType.Plane,new Vector3(0,.3f,0),new Vector3(650,1,650),fogMaterial);
            UpdateVision(1);
        }
        void UpdateVision(float dt)
        {
            foreach(var actor in actors)if(actor.Alive)
            {
                bool visible=CanSee(0,actor);
                actor.visual.gameObject.SetActive(visible);
                var hitbox=actor.GetComponent<BoxCollider>();if(hitbox)hitbox.enabled=visible;
            }
            fogClock-=dt;if(fogClock>0||!fogTexture)return;fogClock=.15f;
            for(int i=0;i<fogPixels.Length;i++)fogPixels[i]=new Color32(5,12,22,175);
            foreach(var source in actors)if(source.Operational&&source.team==0)
            {
                float radius=VisionRange(source),cell=Limit*2/FogSize;
                var p=source.transform.position;
                int minX=Mathf.Max(0,Mathf.FloorToInt((p.x-radius+Limit)/cell));
                int maxX=Mathf.Min(FogSize-1,Mathf.CeilToInt((p.x+radius+Limit)/cell));
                int minZ=Mathf.Max(0,Mathf.FloorToInt((p.z-radius+Limit)/cell));
                int maxZ=Mathf.Min(FogSize-1,Mathf.CeilToInt((p.z+radius+Limit)/cell));
                for(int z=minZ;z<=maxZ;z++)for(int x=minX;x<=maxX;x++)
                {
                    float dx=(x+.5f)*cell-Limit-p.x,dz=(z+.5f)*cell-Limit-p.z;
                    float distance=Mathf.Sqrt(dx*dx+dz*dz);
                    byte alpha=(byte)(175*Mathf.Clamp01((distance-radius+18)/18));
                    int index=z*FogSize+x;if(alpha<fogPixels[index].a)fogPixels[index].a=alpha;
                }
            }
            fogTexture.SetPixels32(fogPixels);fogTexture.Apply(false);
        }
        void DisposeFog()
        {
            if(fogTexture)Destroy(fogTexture);if(fogMaterial)Destroy(fogMaterial);
        }
    }
}
