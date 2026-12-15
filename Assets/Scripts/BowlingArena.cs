using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace PinPop
{
    internal sealed class BowlingArena
    {
        readonly HtmlReferenceWorld world;
        public Camera Camera { get; }
        public BowlingCamera Framing { get; }

        public BowlingArena(Transform owner, Func<bool> reducedMotion, bool cameraEnabled)
        {
            owner.gameObject.AddComponent<HtmlPhysicsContacts>();
            ConfigureLighting();

            Camera = new GameObject("Game camera").AddComponent<Camera>();
            Camera.enabled = cameraEnabled;
            Camera.cullingMask &= ~(FestivalCartTransition.LayerMask | FestivalHomeBooth.LayerMask | LessonDemo.LayerMask);
            Camera.tag = "MainCamera";
            Camera.nearClipPlane = .1f;
            Camera.farClipPlane = 150;
            Camera.backgroundColor = Art.Hex("5A4864");
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.gameObject.AddComponent<AudioListener>();
            Framing = new BowlingCamera(Camera, Camera.gameObject.AddComponent<HtmlLook>());

            world = new GameObject("HTML reference world").AddComponent<HtmlReferenceWorld>();
            world.ReducedMotion = reducedMotion;
            world.Build();
            BuildColliders(owner, world.Table);
        }

        public void SetHome(bool home) => world.SetHome(home);
        public void SetLevel(int level) => world.SetLevel(level);

        internal static void FitTable(Transform table)
        {
            table.localScale = new Vector3(1,1,(BowlingLane.Back-BowlingLane.Front)/9.6f);
            table.localPosition += Vector3.forward*((BowlingLane.Back+BowlingLane.Front)*.5f);
        }

        static void BuildColliders(Transform owner, Transform table)
        {
            float length = BowlingLane.Back-BowlingLane.Front;
            float center = (BowlingLane.Back+BowlingLane.Front)*.5f;
            // The visual table and the contact plane share the same deck length.
            FitTable(table);

            var contact = new GameObject("Table physics");
            contact.transform.SetParent(table,true);
            contact.transform.position = new Vector3(0,-.05f,center);
            var floor = contact.AddComponent<BoxCollider>();
            floor.size = new Vector3(BowlingLane.HalfWidth*2,.1f,length);
            HtmlPhysicsContacts.Register(floor,HtmlPhysicsContacts.Kind.Floor);

            // Pins fall into the tray, while bowling balls can land on the meadow.
            for (int layer=0;layer<32;layer++)
                Physics.IgnoreLayerCollision(BowlingLane.GrassLayer,layer,layer!=BowlingLane.BallLayer);
            var grass = new GameObject("Grass ball physics");
            grass.layer=BowlingLane.GrassLayer;
            grass.transform.SetParent(owner,false);
            grass.transform.position=new Vector3(0,BowlingLane.GrassHeight-.1f,0);
            var ground=grass.AddComponent<BoxCollider>();
            ground.size=new Vector3(400,.2f,400);
            HtmlPhysicsContacts.Register(ground,HtmlPhysicsContacts.Kind.Grass);
        }

        static void ConfigureLighting()
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=Art.Hex("E5CBD5")*.9f;
            RenderSettings.ambientEquatorColor=Color.Lerp(Art.Hex("E5CBD5"),Art.Hex("536352"),.5f)*.9f;
            RenderSettings.ambientGroundColor=Art.Hex("536352")*.9f;
            RenderSettings.fog=true;
            RenderSettings.fogColor=Art.Hex("918499");
            RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogStartDistance=38;
            RenderSettings.fogEndDistance=100;

            var light=new GameObject("HTML sun").AddComponent<Light>();
            light.type=LightType.Directional;
            light.cullingMask &= ~FestivalHomeBooth.LayerMask;
            light.intensity=1f;
            light.color=Art.Hex("FFDDB6");
            light.transform.rotation=Quaternion.LookRotation(new Vector3(9,-19,12));
            light.shadows=LightShadows.Soft;
            light.shadowStrength=1;
            light.shadowBias=.025f;
            light.shadowNormalBias=.025f;
            light.shadowCustomResolution=4096;
            QualitySettings.pixelLightCount=2;
            QualitySettings.shadowResolution=ShadowResolution.VeryHigh;
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowDistance=45;
            QualitySettings.shadowCascades=4;
            QualitySettings.shadowCascade4Split=new Vector3(.20f,.45f,.70f);
            QualitySettings.antiAliasing=4;
        }
    }
}
