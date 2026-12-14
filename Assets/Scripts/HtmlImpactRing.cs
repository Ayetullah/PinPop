using UnityEngine;

namespace PinPop
{
    public sealed class HtmlImpactRing : MonoBehaviour
    {
        MeshRenderer rim, glint;
        MaterialPropertyBlock properties;
        Color tint;
        float age;
        bool matching;

        public void Build(Color color, bool isMatch)
        {
            tint = color;
            matching = isMatch;
            properties = new MaterialPropertyBlock();
            rim = Art.LandingRing(transform, "Impact rim", .253f, .32f, Art.SpriteMaterial, 0);
            if (matching)
                glint = Art.LandingRing(transform, "Impact glint", .15f, .185f, Art.SpriteMaterial, .002f);
            ShowFrame(0);
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            float progress = age / (matching ? .36f : .20f);
            if (progress >= 1)
            {
                Destroy(gameObject);
                return;
            }
            ShowFrame(progress);
        }

        void ShowFrame(float progress)
        {
            float remaining = 1 - progress;
            float spread = 1 - remaining * remaining;
            transform.localScale = Vector3.one * (matching ? .95f + spread * 2.25f : .63f + spread * 1.1f);
            SetTint(rim, Color.Lerp(tint, Color.white, .20f), remaining * (matching ? .88f : .58f));
            if (glint != null)
                SetTint(glint, Color.Lerp(tint, Color.white, .76f), remaining * remaining * .91f);
        }

        void SetTint(Renderer target, Color color, float opacity)
        {
            color.a = opacity;
            properties.SetColor("_Color", color);
            target.SetPropertyBlock(properties);
        }
    }
}
