using UnityEngine;
using UnityEngine.Rendering;

namespace PinPop
{
    public sealed class RainbowBallFX : MonoBehaviour
    {
        const int Segments = 72;
        static Mesh ringMesh;
        Renderer[] skins;
        MaterialPropertyBlock properties;
        GameObject ring;

        void Awake()
        {
            skins = GetComponentsInChildren<Renderer>();
            properties = new MaterialPropertyBlock();
            ring = new GameObject("Rainbow ball ring");
            ring.transform.SetParent(transform, false);
            ring.transform.localRotation = Quaternion.Euler(12, 0, -10);
            ring.AddComponent<MeshFilter>().sharedMesh = RingMesh;
            var renderer = ring.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Art.SpriteMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        void OnEnable(){if(ring!=null)ring.SetActive(true);}
        void OnDisable(){if(ring!=null)ring.SetActive(false);}

        void Update()
        {
            var color = Color.HSVToRGB(Mathf.Repeat(Time.unscaledTime*.28f,1),.65f,1);
            foreach(var skin in skins)
            {
                if(skin==null||skin is TrailRenderer)continue;
                skin.GetPropertyBlock(properties);
                properties.SetColor("_Color",color);
                properties.SetColor("_EmissionColor",color*.15f);
                skin.SetPropertyBlock(properties);
            }
        }

        static Mesh RingMesh
        {
            get
            {
                if(ringMesh!=null)return ringMesh;
                const int bands=4;
                float[] radii={1.036f,1.070f,1.198f,1.237f};
                var vertices=new Vector3[(Segments+1)*bands];
                var colors=new Color[vertices.Length];
                var uv=new Vector2[vertices.Length];
                var triangles=new int[Segments*(bands-1)*6];
                var edge=Art.Hex("241831");
                for(int i=0;i<=Segments;i++)
                {
                    float t=i/(float)Segments,angle=t*Mathf.PI*2;
                    var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    var rainbow=Color.HSVToRGB(Mathf.Repeat(t+.06f,1),.86f,1);
                    for(int j=0;j<bands;j++)
                    {
                        int v=i*bands+j;
                        vertices[v]=direction*(radii[j]*BowlingBall.Radius);
                        colors[v]=j==0||j==bands-1?edge:Color.Lerp(rainbow,Color.white,j==1?.18f:.04f);
                        uv[v]=new Vector2(.5f,.5f);
                        if(i==Segments||j==bands-1)continue;
                        int n=v+bands,k=(i*(bands-1)+j)*6;
                        triangles[k]=v;triangles[k+1]=n;triangles[k+2]=v+1;
                        triangles[k+3]=v+1;triangles[k+4]=n;triangles[k+5]=n+1;
                    }
                }
                ringMesh=new Mesh{name="Shared rainbow ball ring",hideFlags=HideFlags.HideAndDontSave,
                    vertices=vertices,colors=colors,uv=uv,triangles=triangles};
                return ringMesh;
            }
        }
    }
}
