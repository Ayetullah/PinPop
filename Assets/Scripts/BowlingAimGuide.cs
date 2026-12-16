using UnityEngine;

namespace PinPop
{
    internal sealed class BowlingAimGuide
    {
        readonly Camera Camera;
        readonly Transform[] aimDots = new Transform[27];
        readonly Material aimDotMaterial;
        readonly GameObject reticle, aimContact;
        readonly MeshRenderer markerFill;
        readonly Material neutralMarker;
        PinTarget highlightedPin;
        public bool Visible => reticle.activeInHierarchy;
        public AimPowerRing PowerRing { get; }

        public BowlingAimGuide(Transform parent, Camera camera)
        {
            Camera=camera;
            aimDotMaterial=new Material(Resources.Load<Shader>("AimPowerOverlay")){renderQueue=3998};var outline=new Material(Resources.Load<Shader>("AimPowerOverlay")){color=Art.Hex("294B61"),renderQueue=3997};for(int i=0;i<aimDots.Length;i++){var dot=Art.Shape("Table aim dot "+i,PrimitiveType.Sphere,Vector3.zero,Vector3.one*.081f,outline,parent);dot.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;Art.Shape("Dot color",PrimitiveType.Sphere,Vector3.zero,Vector3.one*.62f,aimDotMaterial,dot.transform).GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;aimDots[i]=dot.transform;dot.SetActive(false);}
            reticle = new GameObject("Aim target"); reticle.transform.SetParent(parent);
            var ring=new GameObject("Aim power ring");ring.transform.SetParent(reticle.transform,false);ring.transform.localPosition=Vector3.up*.010f;PowerRing=ring.AddComponent<AimPowerRing>();
            aimContact=new GameObject("First contact marker");aimContact.transform.SetParent(reticle.transform,false);
            Art.LandingRing(aimContact.transform,"Contact rim",.42f,1,outline,0);
            markerFill=Art.LandingRing(aimContact.transform,"Contact mark",.55f,.83f,aimDotMaterial,.001f);
            neutralMarker=new Material(aimDotMaterial){color=Art.Hex("FFF0D0")};
            reticle.SetActive(false);
        }

        public void Hide(bool reducedMotion)
        {
            foreach (var dot in aimDots) dot.gameObject.SetActive(false);
            reticle.SetActive(false);
            SetHighlight(null);
            PowerRing.SetProgress(0,reducedMotion);
        }

        public void ClearHighlight(PinTarget pin)
        {
            if (highlightedPin == pin) SetHighlight(null);
        }

        public void Show(Vector3 origin,float power,int colorId,Vector3 contactPoint,PinTarget firstPin,bool canMoveFirstPin,bool hitObstacle,bool reducedMotion)
        {
            reticle.SetActive(true);
            SetHighlight(firstPin, canMoveFirstPin);
            Color color=Art.Colors[colorId];
            PowerRing.SetProgress(power,reducedMotion);
            reticle.transform.position=origin;reticle.transform.localScale=Vector3.one;
            PowerRing.transform.rotation=Camera.transform.rotation*Quaternion.Euler(-90,0,0);
            float ringRadius=BowlingBall.Radius*1.25f;
            PowerRing.transform.localScale=Vector3.one*(ringRadius/AimPowerRing.OuterRadius);
            Vector2 ringCenter=Camera.WorldToScreenPoint(PowerRing.transform.position);
            float ringScreenRadius=Vector2.Distance(ringCenter,Camera.WorldToScreenPoint(PowerRing.transform.position+Camera.transform.right*ringRadius));
            float dotDiameter=4*Camera.pixelWidth/390f,clearance=ringScreenRadius+dotDiameter*.5f+2*Camera.pixelWidth/390f;
            aimDotMaterial.SetVector("_Color",new Vector4(color.linear.r,color.linear.g,color.linear.b,1));
            Vector3 start=origin;start.y=.035f;start=Vector3.MoveTowards(start,contactPoint,.46f);
            bool hasContact=firstPin!=null||hitObstacle;
            aimContact.SetActive(hasContact);
            if(hasContact){
                markerFill.sharedMaterial=hitObstacle||!canMoveFirstPin?neutralMarker:aimDotMaterial;
                var marker=aimContact.transform;
                marker.position=contactPoint;
                marker.rotation=Camera.transform.rotation*Quaternion.Euler(-90,0,0);
                float pixelsPerUnit=Vector2.Distance(Camera.WorldToScreenPoint(marker.position),Camera.WorldToScreenPoint(marker.position+Camera.transform.right));
                marker.localScale=Vector3.one*(6*Camera.pixelWidth/390f/Mathf.Max(.01f,pixelsPerUnit));
            }
            Vector3 guideEnd=hasContact?Vector3.MoveTowards(contactPoint,start,.23f):contactPoint;
            float screenLength=Vector2.Distance(Camera.WorldToScreenPoint(start),Camera.WorldToScreenPoint(guideEnd));int count=Mathf.Clamp(Mathf.FloorToInt(screenLength/(9*Camera.pixelWidth/390f)),3,aimDots.Length);
            for(int i=0;i<aimDots.Length;i++){
                var dot=aimDots[i];if(i>=count){dot.gameObject.SetActive(false);continue;}
                dot.position=Vector3.Lerp(start,guideEnd,(float)i/(count-1));
                bool outside=Vector2.Distance(Camera.WorldToScreenPoint(dot.position),ringCenter)>clearance;dot.gameObject.SetActive(outside);if(!outside)continue;
                float ppu=Mathf.Abs(Camera.WorldToScreenPoint(dot.position+Camera.transform.right).x-Camera.WorldToScreenPoint(dot.position).x);dot.localScale=Vector3.one*(dotDiameter/Mathf.Max(.01f,ppu));
            }
        }

        void SetHighlight(PinTarget pin, bool canMove = false)
        {
            if (highlightedPin != null && highlightedPin != pin)
                highlightedPin.SetAimHighlighted(false, false);
            highlightedPin=pin;
            if (highlightedPin != null) highlightedPin.SetAimHighlighted(true, canMove);
        }
    }
}
