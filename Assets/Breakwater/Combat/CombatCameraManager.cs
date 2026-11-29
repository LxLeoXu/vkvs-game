using UnityEngine;
namespace Breakwater.Combat
{
    public sealed class CombatCameraManager : MonoBehaviour
    {
        public CombatGameManager game;
        public Camera view;
        public Vector3 focus=new Vector3(0,0,0);
        public float size=175, directSize=65;
        void LateUpdate()
        {
            float dt=Time.unscaledDeltaTime;
            if(game.controlled && game.controlled.Alive)focus=game.controlled.transform.position;
            else
            {
                var right=Quaternion.Euler(0,20,0)*Vector3.right;
                var forward=Quaternion.Euler(0,20,0)*Vector3.forward;
                focus+=(right*CombatInput.Axis.x+forward*CombatInput.Axis.y)*size*dt;
            }
            if(!game.PointerOnUI)
            {
                if(game.controlled)directSize=Mathf.Clamp(directSize*Mathf.Exp(-CombatInput.Scroll*.1f),30,125);
                else size=Mathf.Clamp(size*Mathf.Exp(-CombatInput.Scroll*.1f),45,230);
            }
            focus.x=Mathf.Clamp(focus.x,-210,210);focus.z=Mathf.Clamp(focus.z,-210,210);
            var rotation=Quaternion.Euler(53,20,0);
            float t=1-Mathf.Exp(-7*dt);
            transform.position=Vector3.Lerp(transform.position,focus-rotation*Vector3.forward*400,t);
            transform.rotation=rotation;
            view.orthographicSize=Mathf.Lerp(view.orthographicSize,game.controlled?directSize:size,t);
        }
        public Vector3 Ground(Vector2 pointer)
        {var ray=view.ScreenPointToRay(pointer);return new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float d)?ray.GetPoint(d):Vector3.zero;}
    }
}
