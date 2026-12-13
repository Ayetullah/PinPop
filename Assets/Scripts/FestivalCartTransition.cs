using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace PinPop
{
    // A render-only copy of the HTML transition. The playable board loads behind it.
    internal sealed class FestivalCartTransition : MonoBehaviour
    {
        public const float Duration = 2.4f;
        const int SceneryLayer = 28, SubjectLayer = 26;
        public const int LayerMask = (1 << SceneryLayer) | (1 << SubjectLayer);
        const int MaxRenderHeight = 2560;

        const float CartZ = 3.65f, ParkedX = -.15f, CartStop = .23f;
        const float BallRadius = .34f * .57f, CargoHeight = .855f, BallX = .86f;
        const float DeliveredPinScale = .495f, CargoPinScale = .47f * DeliveredPinScale;
        const float BallStart = .27f, BallDrop = .302f, BallLand = .38f, BallStop = .55f;
        const float TrayZ = CartZ - .34f, EdgeZ = CartZ - .46f, BallLandZ = CartZ - 1.16f, ReadyZ = -3.04f;
        const float DeliveryTime = .21f;
        static readonly Vector2[] PinPositions =
        {
            new(-1.91f,1.78f), new(-1.35f,1.80f), new(-1.63f,2.47f),
            new(-.30f,1.38f), new(.31f,1.38f), new(0,2.03f),
            new(1.35f,2.06f), new(1.91f,2.06f), new(1.62f,2.73f)
        };
        static readonly float[] Departures = { .60f, .66f, .72f };

        readonly Transform[] wheels = new Transform[4], cargo = new Transform[3], pins = new Transform[9];
        readonly List<Puff> puffs = new();
        Transform stage, cart, chassis, canopy, ball;
        Camera shot;
        RawImage image;
        RenderTexture target;
        Mesh dust;
        Material dustMaterial;
        Texture2D dustTexture;
        Vector3[] dustVertices;
        Color32[] dustColors;

        internal static FestivalCartTransition Create(Transform parent)
        {
            var root = new GameObject("Festival cart transition", typeof(RectTransform));
            root.SetActive(false);
            root.layer = parent.gameObject.layer;
            var rect = root.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMax = Vector2.one;
            rect.anchorMin = rect.offsetMin = rect.offsetMax = Vector2.zero;
            var view = root.AddComponent<FestivalCartTransition>();
            view.image = root.AddComponent<RawImage>();
            view.image.raycastTarget = false;
            return view;
        }

        void Build()
        {
            // Keep this set apart from gameplay and render it only through its own camera.
            stage = Group("Festival cart set", null, Vector3.right * 80);
            var world = Resources.Load<GameObject>("Prepared/World").GetComponent<PreparedWorld>();
            var table = Instantiate(world.Table, stage, false);
            table.localPosition += Vector3.down * 1.25f;
            table.gameObject.SetActive(true);
            Box(stage, "Meadow", new Vector3(0,-1.4f,0), new Vector3(60,.3f,60), Art.Mat(Art.Hex("A2BB78"),0));
            for (int i = 0; i < 7; i++)
            {
                var mat = Art.Mat(Art.Hex(i % 2 == 0 ? "96B473" : "AAC67F"), 0);
                Art.Shape("Carnival hillside", PrimitiveType.Sphere,
                    new Vector3((i-3)*3.8f,-1.3f,11+i%2*2),
                    new Vector3(7,3.2f+i%3*.5f,4.4f), mat, stage);
            }
            BuildCart();
            for (int i = 0; i < pins.Length; i++) pins[i] = Pin("Delivered pin",stage,i/3);
            ball = Group("Delivery ball",stage,Vector3.zero);
            Art.BallVisual(ball,0,BallRadius);
            BuildDust();

            shot = Group("Festival cart camera",stage,new Vector3(0,8.55f,-11.65f)).gameObject.AddComponent<Camera>();
            shot.transform.localRotation = Quaternion.LookRotation(new Vector3(0,0,.36f)-shot.transform.localPosition);
            shot.fieldOfView = 43;
            shot.nearClipPlane = .08f;
            shot.farClipPlane = 45;
            shot.clearFlags = CameraClearFlags.SolidColor;
            shot.backgroundColor = Art.Hex("C5D3B9");
            shot.cullingMask = LayerMask;
            shot.allowHDR = false;
            shot.allowMSAA = true;
            shot.useOcclusionCulling = false;
            shot.depth = -20;
            foreach (var item in stage.GetComponentsInChildren<Transform>(true))
                item.gameObject.layer = SceneryLayer;
            foreach (var pin in cargo) pin.gameObject.layer = SubjectLayer;
            foreach (var pin in pins) pin.gameObject.layer = SubjectLayer;
            foreach (var item in ball.GetComponentsInChildren<Transform>(true))
                item.gameObject.layer = SubjectLayer;

            var fill = Group("Cart subject fill",stage,Vector3.zero).gameObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.transform.localRotation = Quaternion.LookRotation(new Vector3(-.30f,-.45f,1));
            fill.cullingMask = 1 << SubjectLayer;
            fill.shadows = LightShadows.None;
            fill.intensity = .32f;
        }

        void BuildCart()
        {
            cart = Group("Festival cart",stage,Vector3.zero);
            chassis = Group("Suspended cart body",cart,Vector3.zero);
            canopy = Group("Cart canopy",chassis,Vector3.up*1.68f);
            var rose = Art.Mat(Art.Hex("A64B5D"));
            var gold = Art.Mat(Art.Hex("FFD38C"));
            var cream = Art.Mat(Art.Hex("F4E5BD"));
            var tire = Art.Mat(Art.Hex("794658"));
            var coral = Art.Mat(Art.Hex("E98681"));
            Box(chassis,"Chassis",new Vector3(0,.36f,0),new Vector3(2.37f,.14f,.93f),gold);
            Box(chassis,"Cart body",new Vector3(0,.59f,0),new Vector3(2.13f,.43f,.80f),rose);
            Box(chassis,"Cargo tray",new Vector3(0,.82f,0),new Vector3(2.14f,.07f,.86f),cream);
            for (int i = 0; i < wheels.Length; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                float face = i < 2 ? -1 : 1;
                Box(chassis,"Canopy post",new Vector3(side*.99f,1.28f,face*.29f),new Vector3(.085f,.99f,.085f),gold);
                var wheel = wheels[i] = Group("Cart wheel",cart,new Vector3(side*.78f,.24f,face*.43f));
                var tread = Art.Shape("Wheel tire",PrimitiveType.Cylinder,Vector3.zero,new Vector3(.47f,.06f,.47f),tire,wheel);
                tread.transform.localRotation = Quaternion.Euler(90,0,0);
                var hub = Art.Shape("Wheel hub",PrimitiveType.Cylinder,Vector3.forward*face*.064f,new Vector3(.31f,.018f,.31f),gold,wheel);
                hub.transform.localRotation = tread.transform.localRotation;
                Box(wheel,"Horizontal spoke",new Vector3(0,0,face*.082f),new Vector3(.27f,.03f,.015f),rose);
                Box(wheel,"Vertical spoke",new Vector3(0,0,face*.082f),new Vector3(.03f,.27f,.015f),rose);
            }
            for (int i = 0; i < 7; i++)
            {
                float x = (i-3)*.344f;
                var stripe = i % 2 == 0 ? coral : cream;
                Box(canopy,"Canopy stripe",new Vector3(x,.09f,0),new Vector3(.344f,.055f,1.08f),stripe)
                    .localRotation = Quaternion.Euler(9,0,0);
                Box(canopy,"Canopy valance",new Vector3(x,0,-.51f),new Vector3(.344f,.18f,.075f),stripe);
            }
            for (int i = 0; i < cargo.Length; i++)
            {
                cargo[i] = Pin("Cargo pin",chassis,i);
                cargo[i].localPosition = CargoPoint(i);
                cargo[i].localScale = Vector3.one * CargoPinScale;
            }
        }

        internal void Sample(float t, Rect bounds)
        {
            if (stage == null) Build();
            stage.gameObject.SetActive(true);
            Fit(bounds);
            float x = CartX(t);
            cart.localPosition = new Vector3(x,0,CartZ);
            foreach (var wheel in wheels) wheel.localRotation = Quaternion.Euler(0,0,-x/.235f*Mathf.Rad2Deg);

            float bodyRock = BrakeRock(t,CartStop,.135f);
            chassis.localPosition = Vector3.down*(.055f*Mathf.Max(0,bodyRock));
            chassis.localRotation = Quaternion.Euler(0,0,-11*bodyRock);
            canopy.localRotation = Quaternion.Euler(0,0,-8*BrakeRock(t,CartStop+.025f,.16f));

            float z = BallZ(t);
            float drop = Mathf.InverseLerp(BallDrop,BallLand,t);
            var lanePoint = new Vector3(BallLaneX(z,x),BallRadius+CargoHeight*(1-drop*drop),z);
            Vector3 trayPoint = new Vector3(BallX,BallRadius+CargoHeight,z-CartZ);
            Vector3 trayShift = chassis.localPosition+chassis.localRotation*trayPoint-trayPoint;
            ball.localPosition = lanePoint+trayShift*(1-Smooth(Mathf.InverseLerp(BallStart,BallDrop,t)));
            ball.localRotation = Quaternion.Euler(-28+(z-ReadyZ)/BallRadius*Mathf.Rad2Deg,14,7);

            for (int i = 0; i < cargo.Length; i++) cargo[i].gameObject.SetActive(t <= Departures[i]);
            for (int i = 0; i < pins.Length; i++)
            {
                float delivery = Mathf.InverseLerp(Departure(i),Departure(i)+DeliveryTime,t);
                pins[i].gameObject.SetActive(delivery > 0);
                float travel = Smooth(delivery);
                float arc = Mathf.Sin(travel*Mathf.PI);
                var destination = new Vector3(PinPositions[i].x,0,PinPositions[i].y);
                pins[i].localPosition = Vector3.Lerp(CargoPoint(i/3)+Vector3.forward*CartZ+Vector3.right*ParkedX,destination,travel)
                    + Vector3.up*(arc*.75f);
                pins[i].localScale = Vector3.one*Mathf.Lerp(CargoPinScale,DeliveredPinScale,travel);
                pins[i].localRotation = Quaternion.Euler(0,0,arc*10);
            }
            SampleDust(t);
        }

        void Fit(Rect bounds)
        {
            float displayWidth = Mathf.Min(bounds.width,bounds.height*.60f);
            if (displayWidth < 1 || bounds.height < 1) return;
            var rect = image.rectTransform;
            float side = (bounds.width-displayWidth)*.5f;
            rect.offsetMin = new Vector2(side,0);
            rect.offsetMax = new Vector2(-side,0);
            int height = Mathf.Min(MaxRenderHeight,Mathf.CeilToInt(bounds.height));
            int width = Mathf.Max(1,Mathf.RoundToInt(height*displayWidth/bounds.height));
            if (target != null && target.width == width && target.height == height) return;
            ReleaseTarget();
            var descriptor = new RenderTextureDescriptor(width,height,RenderTextureFormat.ARGB32,24)
            {
                msaaSamples = 2
            };
            descriptor.msaaSamples = Mathf.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
            target = new RenderTexture(descriptor) { name = "Festival cart portrait" };
            image.texture = target;
            shot.targetTexture = target;
            shot.aspect = displayWidth/bounds.height;
        }

        void OnDisable()
        {
            if (stage != null) stage.gameObject.SetActive(false);
            ReleaseTarget();
        }

        void ReleaseTarget()
        {
            if (target == null) return;
            shot.targetTexture = null;
            image.texture = null;
            target.Release();
            Destroy(target);
            target = null;
        }

        void OnDestroy()
        {
            if (stage != null) Destroy(stage.gameObject);
            if (dust != null) Destroy(dust);
            if (dustMaterial != null) Destroy(dustMaterial);
            if (dustTexture != null) Destroy(dustTexture);
        }

        static float BrakeRock(float t,float start,float duration)
        {
            float phase = Mathf.InverseLerp(start,start+duration,t);
            float rest = 1-phase;
            return Mathf.Sin(phase*Mathf.PI*2)*rest*rest;
        }

        static float Smooth(float t) => Mathf.SmoothStep(0,1,t);
        static float Departure(int pin) => Departures[pin/3]+pin%3*.011f;
        static float CartX(float t) => Mathf.Lerp(-6.8f,ParkedX,Smooth(Mathf.InverseLerp(.02f,CartStop,t)));
        static float BallLaneX(float z,float x) => Mathf.Lerp(x+BallX,0,Smooth(Mathf.InverseLerp(BallLandZ,ReadyZ,z)));
        static float BallZ(float t)
        {
            if (t < BallDrop) return Mathf.Lerp(TrayZ,EdgeZ,Mathf.InverseLerp(BallStart,BallDrop,t));
            if (t < BallLand) return Mathf.Lerp(EdgeZ,BallLandZ,Mathf.InverseLerp(BallDrop,BallLand,t));
            float roll = Mathf.InverseLerp(BallLand,BallStop,t);
            return Mathf.Lerp(BallLandZ,ReadyZ,Mathf.Lerp(Smooth(roll),roll*(2-roll),.13f));
        }

        static Vector3 CargoPoint(int i) => new((i-1)*.57f,CargoHeight,-.16f);

        static Transform Group(string name,Transform parent,Vector3 position)
        {
            var item = new GameObject(name).transform;
            item.SetParent(parent,false);
            item.localPosition = position;
            return item;
        }

        static Transform Pin(string name,Transform parent,int color)
        {
            var item = Group(name,parent,Vector3.zero);
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = Art.PinMesh();
            item.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Art.PinCoat(color);
            return item;
        }

        static Transform Box(Transform parent,string name,Vector3 position,Vector3 scale,Material mat)
            => Art.Shape(name,PrimitiveType.Cube,position,scale,mat,parent).transform;

        readonly struct Puff
        {
            public readonly float At, Life, Width, Lift;
            public readonly Vector2 Origin, Drift;
            public readonly bool Grain;
            public Puff(float at,Vector2 origin,Vector2 drift,float width,float life,float lift,bool grain=false)
            {
                At = at;
                Life = life;
                Width = width;
                Lift = lift;
                Grain = grain;
                Origin = origin;
                Drift = drift;
            }
        }

        void BuildDust()
        {
            for (int i = 0; i < 15; i++)
            {
                float at = Mathf.Lerp(.075f,.216f,i/14f);
                float x = CartX(at)+(i%2==0 ? -.78f : .78f)-.13f;
                if (Mathf.Abs(x) <= 4.10f) puffs.Add(new Puff(at,new Vector2(x,CartZ-.43f),new Vector2(-.53f,-.26f),.88f,.16f,.22f));
            }
            for (int i = 0; i < 16; i++)
            {
                float side = i%2==0 ? -1 : 1;
                float depth = (i/2)%2==0 ? -.43f : .43f;
                var contact = new Vector2(ParkedX+side*.78f,CartZ+depth);
                var drift = new Vector2(side*(.62f+i%3*.16f),depth*(.6f+i%5*.30f));
                puffs.Add(new Puff(CartStop+i%4*.004f,contact,drift,1.02f+i%3*.12f,.163f+i%4*.012f,.26f));
                if (i < 8)
                    puffs.Add(new Puff(CartStop+.014f+i*.004f,contact,drift*1.48f,.17f+i%3*.025f,.27f+i%3*.024f,.44f+i%4*.09f,true));
            }
            for (int i = 0; i < 20; i++)
            {
                float at = Mathf.Lerp(BallLand,.543f,i/19f);
                float z = BallZ(at);
                float side = i%2==0 ? 1 : -1;
                puffs.Add(new Puff(at,new Vector2(BallLaneX(z,ParkedX)+side*.12f,z+.22f),new Vector2(side*.24f,.28f),.76f,.14f,.18f));
            }
            for (int i = 0; i < pins.Length; i++)
                AddDustBurst(PinPositions[i],Departure(i)+DeliveryTime,8,.11f,.38f,.66f,.13f,.12f);

            var root = Group("Festival cart dust",stage,Vector3.zero);
            dust = new Mesh { name = "Festival cart dust billboards" };
            dust.MarkDynamic();
            dustVertices = new Vector3[puffs.Count*4];
            dustColors = new Color32[dustVertices.Length];
            var uv = new Vector2[dustVertices.Length];
            var indices = new int[puffs.Count*6];
            for (int i = 0; i < puffs.Count; i++)
            {
                int v = i*4, k = i*6;
                uv[v] = Vector2.zero; uv[v+1] = Vector2.right; uv[v+2] = Vector2.one; uv[v+3] = Vector2.up;
                indices[k] = v; indices[k+1] = v+1; indices[k+2] = v+2;
                indices[k+3] = v; indices[k+4] = v+2; indices[k+5] = v+3;
            }
            dust.vertices = dustVertices;
            dust.uv = uv;
            dust.triangles = indices;
            dust.bounds = new Bounds(Vector3.zero,new Vector3(14,5,12));
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = dust;
            dustTexture = CreateDustTexture();
            dustMaterial = new Material(Art.SpriteMaterial) { mainTexture = dustTexture };
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = dustMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        void AddDustBurst(Vector2 point,float at,int count,float start,float drift,float width,float life,float lift)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = Mathf.PI*2*i/count;
                var direction = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)*.62f);
                puffs.Add(new Puff(at+i%4*.004f,point+direction*start,direction*drift,width*(.86f+i%3*.09f),life,lift));
            }
        }

        void SampleDust(float t)
        {
            Vector3 right = shot.transform.right, up = shot.transform.up;
            for (int i = 0; i < puffs.Count; i++)
            {
                var puff = puffs[i];
                float age = Mathf.Clamp01((t-puff.At)/puff.Life);
                float spread = 1-Mathf.Pow(1-age,3);
                float opacity = Mathf.Clamp01(age*10)*Mathf.Pow(1-age,1.35f)*(1-Mathf.InverseLerp(.973f,1,t));
                Vector2 point = puff.Origin+puff.Drift*spread;
                float rise = puff.Grain ? Mathf.Sin(age*Mathf.PI)*Mathf.Sqrt(age) : spread;
                var center = new Vector3(point.x,.09f+puff.Lift*rise,point.y);
                float halfWidth = .5f*puff.Width*Mathf.Lerp(.49f,1.32f,spread);
                Vector3 h = right*halfWidth, v = up*(halfWidth*.63f);
                int vertex = i*4;
                dustVertices[vertex] = center-h-v;
                dustVertices[vertex+1] = center+h-v;
                dustVertices[vertex+2] = center+h+v;
                dustVertices[vertex+3] = center-h+v;
                var tint = puff.Grain
                    ? new Color32(170,112,60,(byte)(opacity*255))
                    : new Color32(255,229,182,(byte)(opacity*212));
                for (int j = 0; j < 4; j++) dustColors[vertex+j] = tint;
            }
            dust.SetVertices(dustVertices,0,dustVertices.Length,MeshUpdateFlags.DontRecalculateBounds);
            dust.SetColors(dustColors);
        }

        static Texture2D CreateDustTexture()
        {
            const int size = 32;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size*size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2((x+.5f)/size,(y+.5f)/size);
                float body = 1-Mathf.Clamp01(Vector2.Distance(p,new Vector2(.47f,.5f))/.47f);
                float billow = 1-Mathf.Clamp01(Vector2.Distance(p,new Vector2(.64f,.59f))/.32f);
                pixels[y*size+x] = new Color32(255,255,255,(byte)(Mathf.Clamp01(body*body+billow*billow*.50f)*245));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            return texture;
        }
    }
}
