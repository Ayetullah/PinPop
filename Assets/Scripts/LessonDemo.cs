using UnityEngine;
using UnityEngine.UI;

namespace PinPop
{
    // Render-only rehearsal using gameplay art. No bodies or contacts enter the active board.
    [RequireComponent(typeof(RawImage))]
    internal sealed class LessonDemo : MonoBehaviour
    {
        public const float Width = 460, Height = 590;
        const int RenderLayer = 25;
        internal const int LayerMask = 1 << RenderLayer;
        const float Radius = BowlingBall.Radius;
        static readonly Vector3 Side = new(-1.7f, Radius, BowlingLane.LaunchZ);

        LessonBeat beat;
        Transform stage, actors, ball, gate, ice;
        Transform[] pins, bands;
        Vector3[] pinBases;
        Vector3 launch, contact;
        Camera shot;
        RenderTexture target;

        public float Duration => beat.Lessons.Count == 2 ? 3.5f
            : beat.HasIce || beat.HasBand ? 2.4f : 2f;

        public float CueTime(int index)
        {
            if(index==0)return 0;
            if(index>=beat.Lessons.Count)return float.PositiveInfinity;
            return .26f*Duration;
        }

        public float ActorsHeight { set => actors.localPosition = Vector3.up * value; }

        public void Build()
        {
            stage = new GameObject("Mechanic rehearsal set").transform;
            stage.position = Vector3.right * 140;
            stage.gameObject.SetActive(false);

            var world = Resources.Load<GameObject>("Prepared/World").GetComponent<PreparedWorld>();
            var table = Instantiate(world.Table,stage,false);
            table.name = "Lesson gameplay table";
            table.localPosition += Vector3.up*world.transform.localPosition.y;
            BowlingArena.FitTable(table);
            HtmlReferenceWorld.ApplyTableSurface(table);

            shot = Group("Mechanic rehearsal camera",stage,new Vector3(0,21.8f,-18.4f)).gameObject.AddComponent<Camera>();
            shot.transform.localRotation = Quaternion.LookRotation(new Vector3(0,.35f,-5.55f)-shot.transform.localPosition);
            shot.cullingMask = LayerMask;
            shot.clearFlags = CameraClearFlags.SolidColor;
            shot.backgroundColor = Color.clear;
            shot.allowHDR = false;
            shot.allowMSAA = true;
            shot.useOcclusionCulling = false;
            shot.fieldOfView = 34;
            shot.nearClipPlane = .1f;
            shot.farClipPlane = 45;
            shot.depth = -21;
            SetRenderLayer(stage);

            GetComponent<RawImage>().raycastTarget=false;
            stage.gameObject.SetActive(true);
            FitTarget();
        }

        public void Prepare(LessonBeat next,int ballStyle)
        {
            if(actors!=null){
                actors.gameObject.SetActive(false);
                Destroy(actors.gameObject);
            }
            beat=next;
            gate=ice=null;
            actors=Group("Lesson actors",stage,Vector3.zero);
            float pinX = beat.HasBumper ? 1.35f : 0;
            Vector3 front = new(pinX,0,-1.8f);
            launch = new Vector3(beat.HasBumper ? 1.75f : 0,Radius,BowlingLane.LaunchZ);
            contact = front+new Vector3(0,Radius,-.66f);

            int count = beat.HasBand ? 3 : 1;
            pins = new Transform[count];
            bands = new Transform[count];
            pinBases = new Vector3[count];
            for (int i=0;i<count;i++)
            {
                float side = i == 1 ? -1 : 1;
                pinBases[i] = i == 0 ? front : front+new Vector3(.58f*side,0,.57f);
                pins[i] = Group("Lesson target "+i,actors,pinBases[i]);
                var pin = Art.PrintedPin(pins[i],beat.Color).transform;
                if(beat.HasIce)ice=PinTarget.CreateIce(pin);
                if(beat.HasBand)bands[i]=PinTarget.CreateBand(pin);
            }
            if (beat.HasBumper)
            {
                foreach (int side in new[]{-1,1})
                    PinPopAdventure.BarrierVisual("Lesson bumper",new Vector3(1.75f*side,.38f,PinPopGame.FixedBarrierZ),
                        new Vector3(1.15f,.76f,.42f),actors,false);
            }
            if (beat.HasGate)
            {
                gate = PinPopAdventure.BarrierVisual("Lesson moving gate",new Vector3(0,.42f,PinPopGame.MovingBarrierZ),
                    new Vector3(1.1f,.84f,.35f),actors,true).transform;
            }

            ball = Group("Lesson ball",actors,launch);
            Art.BallVisual(ball,beat.Color,Radius,ballStyle).transform.localRotation=Quaternion.Euler(6,-9,0);
            SetRenderLayer(actors);
        }

        public void Sample(float elapsed,bool reducedMotion)
        {
            FitTarget();
            float t = Mathf.Clamp01(elapsed / Duration);
            if (reducedMotion) t = t < .32f ? 0 : t < .7f ? .58f : 1;
            const float release = .38f;
            float hit;
            if (beat.HasGate)
            {
                var barrier=gate.localPosition;
                float start=beat.HasBumper?.20f:.09f;
                barrier.x=-2.27f*Ease(start,.43f,t)+2.27f*Ease(.82f,1.15f,t);
                gate.localPosition=barrier;
            }

            if (beat.HasBumper)
            {
                float sideEnd=beat.HasGate?.21f:.26f;
                float shotStart=beat.HasGate?.47f:.29f;
                hit=beat.HasGate?.81f:.68f;
                Vector3 start=Vector3.Lerp(launch,Side,Ease(.02f,sideEnd,t));
                if(t<shotStart)Roll(start,launch,1,Quaternion.identity);
                else Roll(ShotPoint(Side,shotStart,hit,t),Side,1,RotationFor(Side-launch));
            }
            else if (beat.HasGate)
            {
                hit=.74f;
                Roll(ShotPoint(launch,.46f,hit,t),launch,1,Quaternion.identity);
            }
            else if (beat.HasIce || beat.HasBand)
            {
                hit=.77f;
                SetProtectionVisible(t<release);
                if(t<.51f)
                {
                    Vector3 ballAt=ShotPoint(launch,.05f,release,t,0)+Vector3.back*(.52f*Ease(release,.48f,t));
                    Roll(ballAt,launch,1-Ease(.44f,.51f,t),Quaternion.identity);
                }
                else Roll(ShotPoint(launch,.56f,hit,t),launch,Ease(.51f,.56f,t),Quaternion.identity);
            }
            else
            {
                hit=.63f;
                Roll(ShotPoint(launch,.11f,hit,t),launch,1,Quaternion.identity);
            }

            for(int i=0;i<pins.Length;i++)
            {
                float impact=hit+i*.035f;
                float age=Mathf.InverseLerp(impact,impact+.23f,t);
                float tumble=1-Mathf.Pow(1-age,2.45f);
                float spread=i==1?-1:i==2?1:.28f;
                float bounce=Mathf.Sin(Mathf.PI*age)*.18f;
                pins[i].localPosition=pinBases[i]+new Vector3(spread*.62f*tumble,.22f*tumble+bounce,.76f*tumble);
                pins[i].localRotation=Quaternion.Euler(88*tumble,spread*38*tumble,-spread*29*tumble);
            }
        }

        void SetProtectionVisible(bool visible)
        {
            if(ice != null)ice.gameObject.SetActive(visible);
            foreach(var band in bands)if(band != null)band.gameObject.SetActive(visible);
        }

        Vector3 ShotPoint(Vector3 origin,float start,float impact,float t,float runout=1.05f)
        {
            float travel=Mathf.InverseLerp(start,impact,t);
            travel=travel*travel*(2.4f-1.4f*travel);
            Vector3 path=(contact-origin).normalized;
            return Vector3.Lerp(origin,contact,travel)+path*(runout*Ease(impact,impact+.24f,t));
        }

        void Roll(Vector3 point,Vector3 origin,float scale,Quaternion startRotation)
        {
            ball.localPosition=point;
            ball.localRotation=RotationFor(point-origin)*startRotation;
            ball.localScale=Vector3.one*scale;
        }

        static Quaternion RotationFor(Vector3 travel) => travel.sqrMagnitude<.00001f ? Quaternion.identity :
            Quaternion.AngleAxis(travel.magnitude/Radius*Mathf.Rad2Deg,Vector3.Cross(Vector3.up,travel));

        static float Ease(float start,float end,float t) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,t));

        static void SetRenderLayer(Transform root)
        {
            foreach(var item in root.GetComponentsInChildren<Transform>(true))
                item.gameObject.layer=RenderLayer;
        }

        static Transform Group(string label,Transform parent,Vector3 at)
        {
            var item=new GameObject(label).transform;
            item.SetParent(parent,false);
            item.localPosition=at;
            return item;
        }

        void FitTarget()
        {
            var rect=(RectTransform)transform;
            float scale=rect.parent.localScale.x;
            int height=Mathf.Clamp(Mathf.CeilToInt(rect.rect.height*scale),1,1500);
            int width=Mathf.Max(1,Mathf.RoundToInt(height*Width/Height));
            if(target!=null&&target.width==width&&target.height==height)return;
            ReleaseTarget();
            var descriptor=new RenderTextureDescriptor(width,height,RenderTextureFormat.ARGB32,24){msaaSamples=2};
            descriptor.msaaSamples=Mathf.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
            target=new RenderTexture(descriptor){name="Mechanic rehearsal"};
            shot.aspect=Width/Height;
            shot.targetTexture=target;
            GetComponent<RawImage>().texture=target;
        }

        void ReleaseTarget()
        {
            if(target==null)return;
            if(shot!=null)shot.targetTexture=null;
            var image=GetComponent<RawImage>();
            if(image!=null)image.texture=null;
            target.Release();
            Destroy(target);
            target=null;
        }

        void OnDisable()
        {
            if(stage!=null)stage.gameObject.SetActive(false);
            ReleaseTarget();
        }

        void OnDestroy()
        {
            if(stage!=null)Destroy(stage.gameObject);
        }
    }
}
