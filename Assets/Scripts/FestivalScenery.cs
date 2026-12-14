using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PinPop
{
    internal sealed class FestivalScenery : IDisposable
    {
        const int FlagCount = 12;
        readonly List<UnityEngine.Object> resources = new();
        readonly Vector3[] flags = new Vector3[FlagCount * 3];
        readonly Vector3[] flagTips = new Vector3[FlagCount];
        readonly Mesh flagMesh;
        readonly Material cream = Art.Mat(Art.Hex("FFF1C9"));
        readonly Material timber = Art.Mat(Art.Hex("AB7755"));
        readonly Material back = Art.Mat(Art.Hex("624752"));
        readonly Material bulb;
        readonly Material glow;
        internal static FestivalScenery ForArrival(Transform stage) => new(stage);

        FestivalScenery(Transform parent)
        {
            var root = Group("Festival arrival scenery", parent, Vector3.zero);
            bulb = Own(new Material(Art.SpriteMaterial) { color = Art.Hex("FFE8A8") });
            glow = Own(new Material(Art.SpriteMaterial) { color = Art.Hex("FFCA774F"), mainTexture = Own(Art.CreateDustTexture()) });
            var roof = BuildCanopy();
            var rose = Art.Mat(Art.Hex("D66C79"));
            var teal = Art.Mat(Art.Hex("548F92"));
            Stand(root, roof, "Rose festival stand", new Vector3(-3.48f, 0, 6.58f), -8, rose);
            Stand(root, roof, "Teal festival stand", new Vector3(3.65f, 0, 7.45f), 11, teal);
            BuildPath(root);
            BuildGrass(root);
            flagMesh = BuildBunting(root,new Vector3(-4.12f,2.91f,6.51f),new Vector3(4.30f,2.91f,6.92f),.55f);
        }

        void Stand(Transform parent, Mesh roof, string name, Vector3 position, float angle, Material accent)
        {
            var booth = Group(name, parent, position);
            booth.localRotation = Quaternion.Euler(0, angle, 0);
            Box(booth, "Counter base", new Vector3(0,.33f,0), new Vector3(2.18f,.65f,1.64f), accent);
            Box(booth, "Counter top", new Vector3(0,.69f,-.05f), new Vector3(2.21f,.12f,1.70f), cream);
            Box(booth, "Stand back", new Vector3(0,1.11f,.69f), new Vector3(1.94f,.87f,.09f), back);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(booth, "Front post", new Vector3(side*.99f,.76f,-.71f), new Vector3(.13f,1.52f,.13f), timber);
                Box(booth, "Back post", new Vector3(side*.99f,.76f,.67f), new Vector3(.13f,1.52f,.13f), timber);
            }
            var canopy = Draw(booth, "Striped canopy", roof, accent);
            canopy.sharedMaterials = new[] { accent, cream };
            for (int i = 0; i < 7; i++)
            {
                float x = (i-3)*.32f;
                Box(booth, "Striped valance", new Vector3(x,1.505f,-.87f), new Vector3(.32f,.15f,.095f), i%2==0?accent:cream);
                AddBulb(booth, new Vector3(x,1.40f,-.95f));
            }
            Art.Shape("Canopy finial", PrimitiveType.Sphere, Vector3.up*2.41f, Vector3.one*.17f,
                Art.Mat(Art.Hex("EFB95F")), booth);
        }

        Mesh BuildCanopy()
        {
            var profile = new[] { new Vector2(1.45f,1.58f), new Vector2(1.31f,1.69f),
                new Vector2(.95f,1.84f), new Vector2(.48f,2.07f), new Vector2(.065f,2.39f) };
            const int sides = 48;
            var vertices = new Vector3[(sides+1)*profile.Length];
            var strips = new[] { new List<int>(), new List<int>() };
            for (int i = 0; i <= sides; i++)
            {
                float angle = i*Mathf.PI*2/sides;
                for (int j = 0; j < profile.Length; j++)
                {
                    int n = i*profile.Length+j;
                    vertices[n] = new Vector3(Mathf.Cos(angle)*profile[j].x,profile[j].y,Mathf.Sin(angle)*profile[j].x);
                    if (i == sides || j == profile.Length-1) continue;
                    int next = n+profile.Length;
                    var stripe = strips[i/4%2];
                    stripe.Add(n); stripe.Add(n+1); stripe.Add(next);
                    stripe.Add(next); stripe.Add(n+1); stripe.Add(next+1);
                }
            }
            var mesh = Own(new Mesh { name = "Festival canopy strips", vertices = vertices, subMeshCount = 2 });
            mesh.SetTriangles(strips[0],0);
            mesh.SetTriangles(strips[1],1);
            mesh.RecalculateNormals();
            return mesh;
        }

        void AddBulb(Transform parent, Vector3 point)
        {
            var lens = Art.Shape("Warm festival bulb", PrimitiveType.Sphere, point, Vector3.one*.11f, bulb, parent);
            lens.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var halo = Art.Shape("Festival bulb glow", PrimitiveType.Quad, point+Vector3.back*.065f, Vector3.one*.36f, glow, parent);
            halo.transform.localRotation = Quaternion.Euler(26,0,0);
            halo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        void BuildPath(Transform root)
        {
            const int width = 128, height = 32;
            var pixels = new Color32[width*height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float u=x/(float)(width-1), v=y/(float)(height-1);
                float center=.49f+Mathf.Sin(u*3.3f)*.09f;
                float edge=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.19f,.47f,Mathf.Abs(v-center)));
                float end=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.73f,.99f,u));
                int grain=Mathf.RoundToInt(Mathf.Sin(x*1.69f+y*7.51f)*4+Mathf.Sin(x*.17f-y*.41f)*4);
                pixels[y*width+x]=new Color32((byte)(218+grain),(byte)(181+grain),(byte)(127+grain),(byte)(edge*end*178));
            }
            var texture=Own(new Texture2D(width,height,TextureFormat.RGBA32,false) { name="Soft festival entry path", wrapMode=TextureWrapMode.Clamp });
            texture.SetPixels32(pixels);
            texture.Apply(false,true);
            var material=Own(new Material(Shader.Find("PinPop/HTML Unlit")) { mainTexture=texture });
            var path=Art.Shape("Festival entry path",PrimitiveType.Quad,new Vector3(-3.48f,.012f,3.65f),new Vector3(9.6f,1.96f,1),material,root);
            path.transform.localRotation=Quaternion.Euler(90,0,0);
            path.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }

        void BuildGrass(Transform root)
        {
            const int count = 56;
            var bladeVertices = new Vector3[count*3];
            var triangles = new int[count*3];
            for (int i=0; i<count; i++)
            {
                float side=i%2==0?-1:1;
                float depth=Mathf.Lerp(2.8f,-6.4f,(i*37%59)/58f);
                float x=side*(Mathf.Lerp(3.05f,2.17f,Mathf.InverseLerp(2.8f,-6.4f,depth))+(i*11%7)*.15f);
                int v=i*3;
                bladeVertices[v]=new Vector3(x-.029f,.006f,depth);
                bladeVertices[v+1]=new Vector3(x+.020f,.006f,depth);
                bladeVertices[v+2]=new Vector3(x+.037f*side,.045f+(i*9%13)*.008f,depth+.019f);
                triangles[v]=v; triangles[v+1]=v+2; triangles[v+2]=v+1;
            }
            var mesh=Own(new Mesh { name="Festival meadow edge grass", vertices=bladeVertices, triangles=triangles });
            mesh.RecalculateNormals();
            Draw(root,"Meadow edge grass",mesh,Art.Mat(Art.Hex("8AAB6E"),0)).shadowCastingMode=ShadowCastingMode.Off;
        }

        Mesh BuildBunting(Transform root, Vector3 left, Vector3 right, float sag)
        {
            Vector3 RopePoint(float u) => Vector3.Lerp(left,right,u)-Vector3.up*(sag*4*u*(1-u));
            const int segments=48;
            var rope=Group("Festival pennant rope",root,Vector3.zero).gameObject.AddComponent<LineRenderer>();
            rope.positionCount=segments+1;
            rope.widthMultiplier=.026f;
            rope.useWorldSpace=false;
            rope.sharedMaterial=Art.SpriteMaterial;
            rope.startColor=rope.endColor=Art.Hex("E7B87D");
            rope.shadowCastingMode=ShadowCastingMode.Off;
            for(int i=0;i<=segments;i++) rope.SetPosition(i,RopePoint(i/(float)segments));
            foreach(float end in new[]{0f,1f})
            {
                var point=RopePoint(end);
                Box(root,"Pennant post",new Vector3(point.x,point.y/2,point.z),new Vector3(.105f,point.y,.105f),timber);
                AddBulb(root,point+Vector3.up*.08f);
            }
            Color[] palette={Art.Hex("E97991"),Art.Hex("F7C664"),Art.Hex("79C6BD"),Art.Hex("AE91C8")};
            var colors=new Color[flags.Length];
            var indices=new int[flags.Length];
            for(int i=0;i<FlagCount;i++)
            {
                float center=(i+1)/(float)(FlagCount+1);
                int at=i*3;
                flags[at]=RopePoint(center-.027f);
                flags[at+1]=RopePoint(center+.027f);
                flags[at+2]=flagTips[i]=RopePoint(center)+Vector3.down*.35f;
                for(int j=0;j<3;j++){indices[at+j]=at+j;colors[at+j]=palette[i%palette.Length].linear;}
            }
            var mesh=Own(new Mesh { name="Festival pennant triangles", vertices=flags, colors=colors, triangles=indices });
            mesh.MarkDynamic();
            mesh.RecalculateNormals();
            var cloth=Own(new Material(Shader.Find("PinPop/HTML Surface")));
            cloth.SetFloat("_Cull",0);
            cloth.SetFloat("_VertexColors",1);
            Draw(root,"Festival pennants",mesh,cloth).shadowCastingMode=ShadowCastingMode.Off;
            return mesh;
        }

        internal void Sample(float progress)
        {
            for(int i=0;i<FlagCount;i++)
            {
                float phase=progress*12-i*.72f;
                flags[i*3+2]=flagTips[i]+new Vector3(.072f*Mathf.Sin(phase),.025f*Mathf.Cos(phase),-.10f*Mathf.Sin(phase+.65f));
            }
            flagMesh.SetVertices(flags);
            flagMesh.RecalculateNormals();
        }

        T Own<T>(T asset) where T:UnityEngine.Object { resources.Add(asset); return asset; }
        public void Dispose(){foreach(var asset in resources) UnityEngine.Object.Destroy(asset);}

        static Transform Group(string name,Transform parent,Vector3 position)
        {
            var item=new GameObject(name).transform;
            item.SetParent(parent,false);
            item.localPosition=position;
            return item;
        }
        static void Box(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
            => Art.Shape(name,PrimitiveType.Cube,position,scale,material,parent);
        static MeshRenderer Draw(Transform parent,string name,Mesh mesh,Material material)
        {
            var host=Group(name,parent,Vector3.zero).gameObject;
            host.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=host.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            return renderer;
        }
    }
}
