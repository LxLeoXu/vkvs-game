using System.Collections.Generic;
using UnityEngine;

namespace Breakwater.Combat
{
    public sealed partial class CombatGameManager
    {
        sealed class MoveMarker
        {
            public CombatUnit unit;
            public Vector3 destination;
            public LineRenderer ring;
            public float issued;
        }
        readonly List<MoveMarker> moveMarkers=new List<MoveMarker>();
        CombatUnit attackMarkerTarget;
        readonly List<CombatUnit> attackMarkerUnits=new List<CombatUnit>();
        LineRenderer attackMarkerRing;
        readonly List<LineRenderer> attackBrackets=new List<LineRenderer>();
        void SetMoveMarkers(UnitOrder order,List<CombatUnit> commanded)
        {
            attackMarkerTarget=null;attackMarkerUnits.Clear();
            if(order==UnitOrder.Attacking&&commanded.Count>0)
            {
                attackMarkerTarget=commanded[0].target;attackMarkerUnits.AddRange(commanded);
                if(!attackMarkerRing)
                {
                    attackMarkerRing=Line("RTS attack target",enemyMat,1.5f,49);
                    for(int i=0;i<4;i++)attackBrackets.Add(Line("Attack target bracket",enemyMat,2,3));
                }
            }
            UpdateAttackMarker();
            foreach(var marker in moveMarkers){marker.unit=null;marker.ring.enabled=false;}
            if(order!=UnitOrder.Moving&&order!=UnitOrder.Assault)return;
            for(int i=0;i<commanded.Count;i++)
            {
                if(i==moveMarkers.Count)
                    moveMarkers.Add(new MoveMarker{ring=Line("RTS move destination",selectionMat,1,49)});
                var marker=moveMarkers[i];marker.unit=commanded[i];marker.destination=commanded[i].destination;
                marker.issued=Time.unscaledTime;marker.ring.enabled=true;
            }
            UpdateMoveMarkers();
        }
        void UpdateMoveMarkers()
        {
            UpdateAttackMarker();
            foreach(var marker in moveMarkers)
            {
                var unit=marker.unit;
                bool active=unit&&unit.Alive&&!unit.Docked&&(unit.order==UnitOrder.Moving||unit.order==UnitOrder.Assault)
                    &&CombatUnit.FlatDistance(unit.destination,marker.destination)<1
                    &&CombatUnit.FlatDistance(unit.transform.position,marker.destination)>4;
                marker.ring.enabled=active&&!controlled;
                if(!active||controlled)continue;
                float age=Time.unscaledTime-marker.issued;
                float scale=Mathf.Max(1,View.orthographicSize/200);
                float radius=(6+Mathf.Max(0,1-age)*8)*scale;
                marker.ring.startWidth=marker.ring.endWidth=scale*.8f;
                for(int i=0;i<49;i++)
                {
                    float angle=i*Mathf.PI*2/48;
                    marker.ring.SetPosition(i,new Vector3(marker.destination.x+Mathf.Cos(angle)*radius,1.5f,marker.destination.z+Mathf.Sin(angle)*radius));
                }
            }
        }
        void UpdateAttackMarker()
        {
            if(!attackMarkerRing)return;
            bool active=!controlled&&attackMarkerTarget&&attackMarkerTarget.Alive&&!attackMarkerTarget.Docked
                &&attackMarkerUnits.Exists(u=>u&&u.Alive&&!u.Docked&&u.order==UnitOrder.Attacking&&u.target==attackMarkerTarget);
            attackMarkerRing.enabled=active;foreach(var bracket in attackBrackets)bracket.enabled=active;
            if(!active)return;
            float scale=Mathf.Max(1,View.orthographicSize/200);
            float radius=attackMarkerTarget.stats.radius+8*scale+Mathf.Sin(Time.unscaledTime*5)*scale;
            var center=attackMarkerTarget.transform.position+Vector3.up*2;
            attackMarkerRing.startWidth=attackMarkerRing.endWidth=scale;
            for(int i=0;i<49;i++)
            {
                float angle=i*Mathf.PI*2/48;
                attackMarkerRing.SetPosition(i,center+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius);
            }
            for(int i=0;i<4;i++)
            {
                float x=i%2==0?-1:1,z=i<2?-1:1;
                var corner=center+new Vector3(x,0,z)*radius;
                var bracket=attackBrackets[i];bracket.startWidth=bracket.endWidth=scale*1.6f;
                bracket.SetPositions(new[]{corner-new Vector3(x,0,0)*radius*.4f,corner,corner-new Vector3(0,0,z)*radius*.4f});
            }
        }
        void DrawAttackLabel()
        {
            if(!attackMarkerRing||!attackMarkerRing.enabled||!attackMarkerTarget)return;
            var p=View.WorldToScreenPoint(attackMarkerTarget.transform.position+Vector3.up*24);
            if(p.z<=0||p.x<0||p.x>Screen.width*.77f||p.y<Screen.height*.07f||p.y>Screen.height)return;
            GUI.color=new Color(1,.4f,.3f);
            GUI.Label(new Rect(p.x-80,Screen.height-p.y-24,180,24),"ATTACK: "+attackMarkerTarget.DisplayName,small);
            GUI.color=Color.white;
        }
    }
}
