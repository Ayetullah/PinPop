using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace PinPop
{
    internal interface IBowlingControls
    {
        bool CanPositionBall { get; }
        bool IsPulling { get; }
        int PointerId { get; }
        void Escape();
        void Restart();
        void Swap();
        void AdjustAim(int direction, bool rotate);
        void AdjustPower(int direction);
        void ShootWithKeyboard();
        void BeginPull(Vector2 point, int id);
        void MovePull(Vector2 point);
        void EndPull();
        void CancelPull();
    }

    internal static class BowlingInput
    {
        public static void Poll(IBowlingControls controls)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                controls.Escape();
                return;
            }

            var selected = EventSystem.current?.currentSelectedGameObject;
            bool uiFocus = selected != null && selected.activeInHierarchy && selected.GetComponent<Button>() != null;
            if (!uiFocus && Input.GetKeyDown(KeyCode.R))
            {
                controls.Restart();
                return;
            }
            if (!uiFocus && Input.GetKeyDown(KeyCode.Space)) controls.Swap();
            if (!controls.CanPositionBall) return;

            if (!uiFocus)
            {
                if (!controls.IsPulling && (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow)))
                    controls.AdjustAim(Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : 1,
                        Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift));
                if (Input.GetKeyDown(KeyCode.UpArrow)) controls.AdjustPower(1);
                if (Input.GetKeyDown(KeyCode.DownArrow)) controls.AdjustPower(-1);
                if (Input.GetKeyDown(KeyCode.Return))
                {
                    controls.ShootWithKeyboard();
                    return;
                }
            }

            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began) controls.BeginPull(touch.position,touch.fingerId);
                if (!controls.IsPulling || touch.fingerId != controls.PointerId) return;
                if (touch.phase == TouchPhase.Ended) controls.EndPull();
                else if (touch.phase == TouchPhase.Canceled) controls.CancelPull();
                else controls.MovePull(touch.position);
                return;
            }

            if (Input.GetMouseButtonDown(0)) controls.BeginPull(Input.mousePosition,-1);
            if (!controls.IsPulling) return;
            if (Input.GetMouseButtonUp(0)) controls.EndPull();
            else controls.MovePull(Input.mousePosition);
        }
    }
}
