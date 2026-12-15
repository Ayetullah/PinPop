using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace PinPop
{
    /// <summary>Renders the home booth separately from both the playable world and its screen-space controls.</summary>
    internal sealed class FestivalHomeBooth : MonoBehaviour
    {
        const int BoothLayer = 27;
        internal const int LayerMask = 1 << BoothLayer;
        const int MaxRenderEdge = 1080;
        const float CounterHeight = 1.27f, RoofEdge = 2.72f, RoofWidth = 2.03f, RoofDepth = 1.13f;
        static readonly string[] PinNames = { "Purple hero pin", "Cyan hero pin", "Pink hero pin" };
        static readonly Vector3 PlaqueCenter = new(0,.64f,-.955f);
        static readonly Vector2 PlaqueSize = new(1.36f,.43f);

        readonly List<Mesh> ownedMeshes = new();
        readonly Transform[] pins = new Transform[3];
        Transform stage;
        RawImage image;
        Camera shot;
        RenderTexture target;
        IMotionPreference motion;
        CrispShape plaqueRim, plaqueSurface;
        Text plaqueLabel;
        float nextFrame;
        bool rendered, lastReduced;

        internal Camera Shot => shot;
        internal IReadOnlyList<Transform> Pins => pins;

        internal void Configure(IMotionPreference preference,RawImage artwork,CrispShape rim,CrispShape surface,Text label)
        {
            motion = preference;
            image = artwork;
            plaqueRim = rim;
            plaqueSurface = surface;
            plaqueLabel = label;
        }

        void LateUpdate()
        {
            if (image == null || !Fit()) return;
            bool reduce = motion.ReducedMotion;
            float now = Time.unscaledTime;
            if (rendered && lastReduced == reduce && (reduce || now < nextFrame)) return;
            for (int i = 0; i < pins.Length; i++)
            {
                float tilt = reduce ? 0 : Mathf.Sin(now*1.8f+i*.76f)*1.8f;
                pins[i].localRotation = Quaternion.Euler(0,0,tilt);
            }
            shot.Render();
            rendered = true;
            lastReduced = reduce;
            nextFrame = now+1f/30;
        }

        bool Fit()
        {
            Vector2 size = image.rectTransform.rect.size;
            if (size.x < 1 || size.y < 1) return false;
            if (stage == null) Build();
            if (!stage.gameObject.activeSelf) stage.gameObject.SetActive(true);
            float density = Mathf.Min(1,MaxRenderEdge/Mathf.Max(size.x,size.y));
            int width = Mathf.Max(1,Mathf.RoundToInt(size.x*density));
            int height = Mathf.Max(1,Mathf.RoundToInt(size.y*density));
            if (target != null && target.width == width && target.height == height) return true;
            ReleaseTarget();
            var descriptor = new RenderTextureDescriptor(width,height,RenderTextureFormat.ARGB32,24) { msaaSamples = 2 };
            descriptor.msaaSamples = Mathf.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
            target = new RenderTexture(descriptor) { name = "Home booth portrait", filterMode = FilterMode.Bilinear };
            image.texture = target;
            shot.targetTexture = target;
            shot.aspect = size.x/size.y;
            float distance = Mathf.Max(7.55f,6.75f/shot.aspect);
            shot.transform.localPosition = new Vector3(0,4.05f,-distance);
            shot.transform.localRotation = Quaternion.LookRotation(new Vector3(0,1.87f,0)-shot.transform.localPosition);
            PlacePlaque(size);
            rendered = false;
            return true;
        }

        void PlacePlaque(Vector2 size)
        {
            var center = shot.WorldToViewportPoint(stage.TransformPoint(PlaqueCenter));
            var tangent = Vector3.right*(PlaqueSize.x*.5f);
            var up = Vector3.up*(PlaqueSize.y*.5f);
            float right = shot.WorldToViewportPoint(stage.TransformPoint(PlaqueCenter+tangent)).x;
            float top = shot.WorldToViewportPoint(stage.TransformPoint(PlaqueCenter+up)).y;
            var plaqueSize = new Vector2((right-center.x)*2*size.x,(top-center.y)*2*size.y);
            var position = new Vector2(center.x*size.x,(center.y-1)*size.y);
            Place(plaqueRim.rectTransform,position,plaqueSize);
            Place(plaqueSurface.rectTransform,position,plaqueSize*.92f);
            Place(plaqueLabel.rectTransform,position,plaqueSize*.90f);
            plaqueRim.Radius = plaqueSize.y*.17f;
            plaqueSurface.Radius = plaqueSize.y*.14f;
            var label = plaqueLabel;
            label.fontSize = Mathf.Max(1,Mathf.RoundToInt(plaqueSize.y*.52f));
            label.resizeTextForBestFit = true;
            label.resizeTextMaxSize = label.fontSize;
            label.resizeTextMinSize = Mathf.Max(1,label.fontSize/2);
        }

        static void Place(RectTransform rect,Vector2 center,Vector2 size)
        {
            rect.pivot = Vector2.one*.5f;
            rect.sizeDelta = size;
            rect.anchoredPosition = center;
        }

        void Build()
        {
            stage = Group("Home booth set",null,Vector3.right*160);
            var booth = Group("Bowling booth",stage,Vector3.zero);
            var darkWood = Art.Mat(Art.Hex("743652"));
            var timber = Art.Mat(Art.Hex("AD6549"));
            var trim = Art.Mat(Art.Hex("C58B59"));
            var counter = Art.Mat(Art.Hex("EABE87"));
            var brass = Art.Mat(Art.Hex("E6A751"),.6f);
            Box(booth,"Booth foot",new(0,.12f,0),new(3.59f,.24f,1.81f),darkWood);
            Box(booth,"Booth cabinet",new(0,.64f,0),new(3.46f,.92f,1.69f),timber);
            for (int i = 0; i < 10; i++)
                Box(booth,"Front panel",new(-1.55f+i*.345f,.66f,-.853f),new(.331f,.74f,.041f),i%2==0?timber:trim);
            var backWine = Art.Mat(Art.Hex("8D4861"));
            var backRose = Art.Mat(Art.Hex("A25366"));
            for (int i = 0; i < 12; i++)
                Box(booth,"Back panel",new(-1.57f+i*.285f,1.89f,.82f),new(.287f,1.73f,.1f),i%2==0?backWine:backRose);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 5; i++)
                    Box(booth,"Side panel",new(side*1.734f,.66f,-.66f+i*.33f),new(.043f,.74f,.316f),i%2==0?timber:trim);
                Box(booth,"Front canopy post",new(side*1.66f,1.94f,-.77f),new(.105f,1.35f,.105f),trim);
                Box(booth,"Rear canopy post",new(side*1.66f,1.94f,.77f),new(.105f,1.35f,.105f),trim);
            }
            Box(booth,"Counter apron",new(0,1.09f,0),new(3.68f,.15f,1.93f),darkWood);
            Box(booth,"Wood counter",new(0,1.20f,0),new(3.78f,.14f,1.99f),counter);
            Box(booth,"Counter gold lip",new(0,1.15f,-1),new(3.74f,.042f,.025f),brass);
            Box(booth,"Level sign mount",PlaqueCenter+Vector3.forward*.04f,new(1.39f,.45f,.07f),darkWood);
            BuildRoof(booth,brass);

            for (int i = 0; i < pins.Length; i++)
            {
                float x = (i-1)*.94f;
                float z = i==1 ? -.32f : -.18f;
                var contact = Art.Blob(booth,.35f);
                contact.localPosition = new Vector3(x+.035f,CounterHeight+.002f,z+.03f);
                contact.localScale = new Vector3(1,1,.72f);
                var pin = pins[i] = Model(booth,PinNames[i],Art.PinMesh(),Art.PinCoat(2-i));
                pin.localPosition = new Vector3(x,CounterHeight,z);
                pin.localScale = Vector3.one*(i==1 ? .70f : .72f);
            }
            var groundShadow = Art.Blob(stage,2.6f);
            groundShadow.localPosition = new Vector3(.12f,.01f,.18f);
            groundShadow.localScale = new Vector3(1,1,.56f);
            BuildFarStall(-3.75f,4.3f,"9D5574");
            BuildFarStall(3.55f,4.65f,"585780");

            shot = Group("Home booth camera",stage,Vector3.zero).gameObject.AddComponent<Camera>();
            shot.enabled = false;
            shot.clearFlags = CameraClearFlags.SolidColor;
            shot.backgroundColor = Color.clear;
            shot.cullingMask = LayerMask;
            shot.fieldOfView = 37;
            shot.nearClipPlane = .1f;
            shot.farClipPlane = 25;
            shot.allowHDR = false;
            shot.allowMSAA = true;
            shot.useOcclusionCulling = false;
            AddLight("Warm booth light",new Vector3(.9f,-1.7f,1),Art.Hex("FFDABA"),1.2f);
            AddLight("Cool canopy rim",new Vector3(-.9f,-.7f,-1),Art.Hex("C8C4FF"),.52f);
            foreach (var item in stage.GetComponentsInChildren<Transform>(true)) item.gameObject.layer = BoothLayer;
        }

        void AddLight(string name,Vector3 direction,Color color,float intensity)
        {
            var light = Group(name,stage,Vector3.zero).gameObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.cullingMask = LayerMask;
            light.transform.localRotation = Quaternion.LookRotation(direction);
            light.color = color;
            light.intensity = intensity;
        }

        // The three dimensional awning keeps its curved fabric profile in a straight-on view.
        void BuildRoof(Transform booth,Material brass)
        {
            const int strips = 16, steps = 4, rings = 7;
            var colors = new[] { Art.Mat(Art.Hex("BA3C62")),Art.Mat(Art.Hex("EBD3A5")),Art.Mat(Art.Hex("BA3C62")),Art.Mat(Art.Hex("4B819A")) };
            var coords = new List<Vector3>(strips*(steps+1)*(rings+1));
            var panels = new List<int>[colors.Length];
            for (int i = 0; i < panels.Length; i++) panels[i] = new List<int>();
            for (int strip = 0; strip < strips; strip++)
            {
                var panel = panels[strip%colors.Length];
                for (int row = 0; row <= rings; row++)
                for (int col = 0; col <= steps; col++)
                {
                    float angle = (strip+col/(float)steps)/strips*2*Mathf.PI;
                    coords.Add(RoofPoint(Mathf.Max(.004f,row/(float)rings),angle));
                    if (row==0 || col==0) continue;
                    int n = coords.Count-1;
                    panel.Add(n-steps-2); panel.Add(n-steps-1); panel.Add(n);
                    panel.Add(n-steps-2); panel.Add(n); panel.Add(n-1);
                }
            }
            var cloth = new Mesh { name = "Curved striped home awning" };
            cloth.SetVertices(coords);
            cloth.subMeshCount = panels.Length;
            for (int i = 0; i < panels.Length; i++) cloth.SetTriangles(panels[i],i);
            cloth.RecalculateNormals();
            ownedMeshes.Add(cloth);
            var roof = Model(booth,"Lighted booth roof",cloth,colors[0]).GetComponent<MeshRenderer>();
            roof.sharedMaterials = colors;

            const int hemSteps = 64;
            var hemCoords = new Vector3[(hemSteps+1)*2];
            var hemTriangles = new int[hemSteps*6];
            for (int i = 0; i <= hemSteps; i++)
            {
                Vector3 edge = RoofPoint(1,i/(float)hemSteps*2*Mathf.PI);
                hemCoords[i*2] = edge+Vector3.up*.014f;
                hemCoords[i*2+1] = edge-Vector3.up*.065f;
                if (i == hemSteps) break;
                int v = i*2, t = i*6;
                hemTriangles[t] = v; hemTriangles[t+1] = v+2; hemTriangles[t+2] = v+1;
                hemTriangles[t+3] = v+2; hemTriangles[t+4] = v+3; hemTriangles[t+5] = v+1;
            }
            var hem = new Mesh { name = "Gold canopy hem",vertices = hemCoords,triangles = hemTriangles };
            hem.RecalculateNormals();
            ownedMeshes.Add(hem);
            Model(booth,"Awning gold edge",hem,brass);
            Art.Shape("Golden canopy finial",PrimitiveType.Sphere,new Vector3(0,3.77f,0),Vector3.one*.15f,brass,booth);
            var lamp = Art.Mat(Art.Hex("FFE6A5"),.25f);
            for (int i = 0; i <= 20; i++)
            {
                float angle = Mathf.Lerp(-Mathf.PI-.08f,.08f,i/20f);
                Art.Shape("Warm marquee bulb",PrimitiveType.Sphere,RoofPoint(1,angle)-Vector3.up*.08f,
                    Vector3.one*.070f,lamp,booth);
            }
        }

        static Vector3 RoofPoint(float radius,float angle)
            => new(RoofWidth*radius*Mathf.Cos(angle),RoofEdge+1.02f*Mathf.Pow(1-radius,1.24f),RoofDepth*radius*Mathf.Sin(angle));

        void BuildFarStall(float x,float z,string tone)
        {
            var stall = Group("Distant festival stand",stage,new Vector3(x,0,z));
            Box(stall,"Distant counter",new(0,.65f,0),new(1.62f,1.30f,1.40f),Art.Mat(Art.Hex("57354F")));
            var roof = new Mesh
            {
                name = "Distant stall canopy",
                vertices = new[] { new Vector3(0,2.08f,0),new Vector3(-1.17f,1.28f,-1),new Vector3(1.17f,1.28f,-1),
                    new Vector3(1.17f,1.28f,1),new Vector3(-1.17f,1.28f,1) },
                triangles = new[] { 0,2,1,0,3,2,0,4,3,0,1,4 }
            };
            roof.RecalculateNormals();
            ownedMeshes.Add(roof);
            Model(stall,"Distant canopy",roof,Art.Mat(Art.Hex(tone)));
            var light = Art.Mat(Art.Hex("E9AC7E"));
            for (int i = 0; i < 5; i++)
                Art.Shape("Distant bulb",PrimitiveType.Sphere,new Vector3(-.66f+i*.33f,1.24f,-.72f),Vector3.one*.10f,light,stall);
        }

        static Transform Group(string name,Transform parent,Vector3 position)
        {
            var item = new GameObject(name).transform;
            item.SetParent(parent,false);
            item.localPosition = position;
            return item;
        }

        static Transform Model(Transform parent,string name,Mesh mesh,Material material)
        {
            var item = Group(name,parent,Vector3.zero);
            item.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            item.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
            return item;
        }

        static void Box(Transform parent,string name,Vector3 position,Vector3 size,Material material)
            => Art.Shape(name,PrimitiveType.Cube,position,size,material,parent);

        void OnDisable()
        {
            if (stage != null) stage.gameObject.SetActive(false);
            rendered = false;
        }

        void ReleaseTarget()
        {
            if (target == null) return;
            if (shot != null) shot.targetTexture = null;
            target.Release();
            Destroy(target);
            target = null;
        }

        void OnDestroy()
        {
            ReleaseTarget();
            if (stage != null) Destroy(stage.gameObject);
            foreach (var mesh in ownedMeshes) Destroy(mesh);
        }
    }
}
