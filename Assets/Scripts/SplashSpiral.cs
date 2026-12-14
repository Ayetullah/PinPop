using UnityEngine;
using UnityEngine.UI;

namespace PinPop
{
    /// <summary>The opening preview's single curved roll, sampled separately from level transitions.</summary>
    internal sealed class SplashSpiral
    {
        internal const float PreviewDuration = 1.55f;
        internal const float RollDuration = PreviewDuration*.66f;
        internal static readonly Vector2 WordmarkStart = new(0,-151);
        internal readonly CanvasGroup Title;
        internal readonly RectTransform FirstLetter;

        readonly CanvasGroup orbit;
        readonly RectTransform ball;
        readonly SplashSpiralTrail trail;
        readonly CrispIcon[] stars = new CrispIcon[3];

        internal SplashSpiral(RectTransform frame,Transform canvas)
        {
            var backdrop = CrispUI.Rect("Spiral dusk backdrop",canvas,0,0,1,1);
            backdrop.SetSiblingIndex(frame.GetSiblingIndex());
            backdrop.anchorMin = Vector2.zero;
            backdrop.anchorMax = Vector2.one;
            backdrop.offsetMin = backdrop.offsetMax = Vector2.zero;
            backdrop.gameObject.AddComponent<SplashSpiralBackdrop>().raycastTarget = false;

            var roll = CrispUI.Rect("Splash spiral",frame,0,0,SplashStrike.Width,SplashStrike.Height);
            orbit = roll.gameObject.AddComponent<CanvasGroup>();
            orbit.blocksRaycasts = false;
            trail = roll.gameObject.AddComponent<SplashSpiralTrail>();
            trail.raycastTarget = false;
            ball = SplashStrike.Picture(roll,"Splash bowling ball","transition-ball",0,0,1,1);

            var mark = CrispUI.Rect("Splash wordmark",frame,0,0,SplashStrike.Width,SplashStrike.Height);
            mark.anchoredPosition = WordmarkStart;
            Title = mark.gameObject.AddComponent<CanvasGroup>();
            Title.blocksRaycasts = false;
            RectTransform Letter(string name,string art,Vector2 center,Vector2 size)
                => SplashStrike.Picture(mark,name,art,center.x,center.y,size.x,size.y);
            FirstLetter = Letter("Splash first gold P","logo-p",SplashStrike.OpeningP,SplashStrike.OpeningPSize);
            Letter("Splash logo pin","menu-pin-pink",SplashStrike.OpeningI,SplashStrike.OpeningISize);
            Letter("Splash gold NPOP","logo-npop",SplashStrike.OpeningNpop,SplashStrike.OpeningNpopSize);
            CrispUI.Text("Splash subtitle",mark,55,239,280,23,"BOWLING FESTIVAL",16,Art.Hex("FFF2D7"));
            for (int i = 0; i < stars.Length; i++)
                stars[i] = CrispUI.Icon("Splash sparkle "+i,mark,155+i*32,263,15,15,CrispIcon.Kind.Sparkle,Art.Hex("FFD78B"));
        }

        internal void Sample(float seconds)
        {
            float time = seconds/PreviewDuration;
            float turn = Mathf.InverseLerp(.08f,.63f,time);
            float fade = Ease(.08f,.20f,time)*(1-Ease(.48f,.65f,time));
            orbit.alpha = fade;
            trail.Sample(turn);
            float width = SplashStrike.Width*.15f*Mathf.Lerp(.75f,1.05f,turn);
            ball.anchoredPosition = OrbitPoint(turn);
            ball.sizeDelta = Vector2.one*width;
            ball.localRotation = Quaternion.Euler(0,0,-turn*310);

            for (int i = 0; i < stars.Length; i++)
            {
                float accent = Ease(.10f+i*.035f,.25f+i*.035f,time);
                float pulse = Mathf.Sin(accent*Mathf.PI);
                var tint = Color.Lerp(Art.Hex("FFD78B"),Art.Hex("FFF5CA"),pulse);
                tint.a = Mathf.Lerp(.45f,1,accent);
                stars[i].color = tint;
                stars[i].rectTransform.localScale = Vector3.one*(1+.10f*pulse);
            }
        }

        internal static Vector2 OrbitPoint(float turn)
        {
            float angle = Mathf.PI*(1.02f-1.30f*turn);
            float radius = Mathf.Lerp(.35f,.26f,Ease(0,1,turn));
            float baseline = .54f+.050f*Ease(.70f,1,turn);
            return new Vector2(
                SplashStrike.Width*(.50f+Mathf.Cos(angle)*radius),
                -SplashStrike.Height*(baseline+Mathf.Sin(angle)*Mathf.Lerp(.095f,.06f,turn)));
        }

        static float Ease(float start,float end,float value) => Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,value));
    }

    internal sealed class SplashSpiralTrail : MaskableGraphic
    {
        float head;

        internal void Sample(float turn)
        {
            if (head == turn) return;
            head = turn;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (head <= 0) return;
            const int segments = 32;
            float start = Mathf.Max(0,head-.62f);
            var glow = Art.Hex("F6BAA8");
            for (int i = 0; i <= segments; i++)
            {
                float age = i/(float)segments;
                float time = Mathf.Lerp(start,head,age);
                var point = SplashSpiral.OrbitPoint(time);
                var travel = SplashSpiral.OrbitPoint(Mathf.Min(1,time+.005f))-
                    SplashSpiral.OrbitPoint(Mathf.Max(0,time-.005f));
                var edge = new Vector2(-travel.y,travel.x).normalized*Mathf.Lerp(.65f,2.0f,age);
                glow.a = Mathf.SmoothStep(0,.53f,age);
                mesh.AddVert(point-edge,glow,Vector2.zero);
                mesh.AddVert(point+edge,glow,Vector2.zero);
                if (i == segments) continue;
                int index = i*2;
                mesh.AddTriangle(index,index+2,index+1);
                mesh.AddTriangle(index+1,index+2,index+3);
            }
        }
    }

    internal sealed class SplashSpiralBackdrop : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            var dusk = Art.Hex(PinPopSplash.LaunchBackgroundHex);
            var plum = Art.Hex("352340");
            var navy = Art.Hex("1A2639");
            var halo = Art.Hex("78506A");
            const int columns = 18, rows = 32;
            for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
            {
                float u = x/(float)columns, v = y/(float)rows;
                Color gradient = v < .57f ? Color.Lerp(dusk,plum,v/.57f) : Color.Lerp(plum,navy,(v-.57f)/.43f);
                float radius = new Vector2((u-.5f)/.62f,(v-.45f)/.39f).magnitude;
                var tint = Color.Lerp(gradient,halo,.73f*Mathf.Pow(Mathf.Max(0,1-radius),1.5f));
                mesh.AddVert(new Vector2(Mathf.Lerp(rect.xMin,rect.xMax,u),Mathf.Lerp(rect.yMax,rect.yMin,v)),tint,Vector2.zero);
                if (x == columns || y == rows) continue;
                int index = y*(columns+1)+x;
                mesh.AddTriangle(index,index+columns+1,index+1);
                mesh.AddTriangle(index+1,index+columns+1,index+columns+2);
            }
        }
    }
}
