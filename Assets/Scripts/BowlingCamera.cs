using UnityEngine;

namespace PinPop
{
    internal sealed class BowlingCamera
    {
        readonly Camera camera;
        readonly HtmlLook look;
        float previousFov = -1;
        float previousAspect;
        float previousRequest;
        bool previousHome;
        Vector3 restPosition;
        float shake;

        public BowlingCamera(Camera camera, HtmlLook look)
        {
            this.camera = camera;
            this.look = look;
        }

        public void SetHome(bool home)
        {
            camera.orthographic = false;
            look.Home = home;
            restPosition = home ? new Vector3(0, 4.95f, -14) : new Vector3(0, 26, -23);
            camera.transform.position = restPosition;
            camera.transform.LookAt(home ? new Vector3(0, 1.25f, 0) : new Vector3(0, .2f, -4));
        }

        public float ModalBlur { set => look.ModalBlur=value; }

        public void Shake(float intensity) => shake = intensity;

        public void Update(bool home, bool suppressShake, float projectionOffset, ref float homeFov, ref float gameplayFov)
        {
            // Preserve runtime edits to the Camera inspector as well as Inspector edits to the requested FOV.
            float lastRequestedFov = previousHome ? homeFov : gameplayFov;
            if (previousFov > 0 && Mathf.Abs(camera.fieldOfView - previousFov) > .001f
                && Mathf.Approximately(lastRequestedFov, previousRequest))
            {
                if (previousHome)
                    homeFov = ConvertFov(camera.fieldOfView, 1 / AspectScale(previousAspect));
                else
                    gameplayFov = camera.fieldOfView;
            }

            float aspect = camera.aspect;
            float requested = home ? homeFov : gameplayFov;
            float fitted = home ? ConvertFov(Mathf.Clamp(requested, 1, 179), AspectScale(aspect)) : Mathf.Clamp(requested, 1, 179);
            if (Mathf.Abs(camera.fieldOfView - fitted) > .0001f) camera.fieldOfView = fitted;
            previousFov = camera.fieldOfView;
            previousAspect = aspect;
            previousHome = home;
            previousRequest = requested;

            camera.ResetProjectionMatrix();
            var projection = camera.projectionMatrix;
            projection.m12 = home ? .04f : -.065f;
            projection.m02 = home ? 0 : projectionOffset;
            camera.projectionMatrix = projection;
            shake = suppressShake || home ? 0 : Mathf.MoveTowards(shake, 0, Time.unscaledDeltaTime * .35f);
            camera.transform.position = restPosition + Random.insideUnitSphere * shake;
        }

        static float AspectScale(float aspect) => Mathf.Max(1, .6f / aspect);
        static float ConvertFov(float fov, float scale) =>
            2 * Mathf.Atan(Mathf.Tan(fov * .5f * Mathf.Deg2Rad) * scale) * Mathf.Rad2Deg;
    }
}
