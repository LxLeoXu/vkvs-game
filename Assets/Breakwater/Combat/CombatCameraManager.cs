using UnityEngine;
namespace Breakwater.Combat
{
    public sealed class CombatCameraManager : MonoBehaviour
    {
        public CombatGameManager game;
        public Camera view;
        public Vector3 focus=new Vector3(0,0,0);
        public float size=175, directSize=65;
        bool dragging;
        Vector2 previousPointer;
        public float MinZoom => game.controlled?30:45;
        public float MaxZoom => game.controlled?125:game.campaignMode?1500:230;
        public float ZoomSize => game.controlled?directSize:size;
        public void Zoom(float steps)
        {
            float value=Mathf.Clamp(ZoomSize*Mathf.Exp(-steps*.16f),MinZoom,MaxZoom);
            if(game.controlled)directSize=value;else size=value;
        }
        public void ResetZoom()
        {
            if(game.controlled)directSize=65;else size=game.campaignMode?260:175;
        }
        void LateUpdate()
        {
            float dt=Time.unscaledDeltaTime;
            var pointer=CombatInput.Pointer;
            bool insideWindow=pointer.x>=0&&pointer.y>=0&&pointer.x<Screen.width&&pointer.y<Screen.height;
            if(!Application.isFocused||game.controlled||!CombatInput.MiddleHeld||!insideWindow)dragging=false;
            else if(CombatInput.MiddleDown&&view.pixelRect.Contains(pointer)&&!game.PointerOnUI)
            {dragging=true;previousPointer=pointer;}
            if(game.controlled && game.controlled.Alive)focus=game.controlled.transform.position;
            else if(dragging)
            {
                // Compare both pointer positions with the same camera pose so smoothing cannot feed back into the drag.
                focus+=Ground(previousPointer)-Ground(pointer);
                previousPointer=pointer;
            }
            else
            {
                var right=Quaternion.Euler(0,20,0)*Vector3.right;
                var forward=Quaternion.Euler(0,20,0)*Vector3.forward;
                Vector2 pan=CombatInput.Axis;
                if(Application.isFocused&&UnityEngine.InputSystem.Mouse.current!=null&&!CombatInput.Fire&&!CombatInput.MiddleHeld)
                    pan+=EdgePan(CombatInput.Pointer,new Vector2(Screen.width,Screen.height));
                pan=Vector2.ClampMagnitude(pan,1);
                focus+=(right*pan.x+forward*pan.y)*size*dt;
            }
            if(!game.PointerOnUI)
            {
                Zoom(CombatInput.Scroll*25f);
            }
            if(Application.isFocused)
            {
                if(CombatInput.Down(UnityEngine.InputSystem.Key.Equals)||CombatInput.Down(UnityEngine.InputSystem.Key.NumpadPlus))Zoom(1);
                if(CombatInput.Down(UnityEngine.InputSystem.Key.Minus)||CombatInput.Down(UnityEngine.InputSystem.Key.NumpadMinus))Zoom(-1);
            }
            focus.x=Mathf.Clamp(focus.x,-game.MapLimit,game.MapLimit);focus.z=Mathf.Clamp(focus.z,-game.MapLimit,game.MapLimit);
            var rotation=Quaternion.Euler(53,20,0);
            float t=1-Mathf.Exp(-7*dt);
            transform.position=Vector3.Lerp(transform.position,focus-rotation*Vector3.forward*(game.campaignMode?3000:400),t);
            transform.rotation=rotation;
            view.orthographicSize=Mathf.Lerp(view.orthographicSize,game.controlled?directSize:size,t);
        }
        public Vector3 Ground(Vector2 pointer)
        {var ray=view.ScreenPointToRay(pointer);return new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float d)?ray.GetPoint(d):Vector3.zero;}
        public static Vector2 EdgePan(Vector2 pointer,Vector2 screen)
        {
            if(pointer.x<0||pointer.y<0||pointer.x>screen.x||pointer.y>screen.y)return Vector2.zero;
            float band=Mathf.Clamp(Mathf.Min(screen.x,screen.y)*.06f,24,64);
            return new Vector2(pointer.x<band?-1:pointer.x>screen.x-band?1:0,
                pointer.y<band?-1:pointer.y>screen.y-band?1:0);
        }
    }
}
