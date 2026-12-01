using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace PinPop
{
    // The queue icon breaks into the same twenty solid wedges as a retired world ball.
    public sealed class QueueBallShatterFX : MaskableGraphic
    {
        const float Duration = .36f;
        Sprite icon;
        float age;
        public override Texture mainTexture => icon != null ? icon.texture : base.mainTexture;

        public void Build(Sprite source)
        {
            icon = source;
            raycastTarget = false;
            age = 0;
            SetAllDirty();
        }

        void Update()
        {
            age += Time.unscaledDeltaTime * (BallDespawnFX.Duration / Duration);
            if (age >= BallDespawnFX.Duration) { Destroy(gameObject); return; }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (icon == null) return;
            Rect rect = rectTransform.rect;
            float radius = Mathf.Min(rect.width, rect.height) * .5f;
            Vector4 uv = DataUtility.GetOuterUV(icon);
            float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(BallDespawnFX.FadeStart, BallDespawnFX.Duration, age));
            float scale = 1 - .45f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(BallDespawnFX.FadeStart, BallDespawnFX.Duration, age));
            Color32 tint = new Color(1, 1, 1, fade);
            for (int i = 0; i < BallDespawnFX.FragmentCount; i++)
            {
                float a = 2 * Mathf.PI * i / BallDespawnFX.FragmentCount;
                float b = 2 * Mathf.PI * (i + 1) / BallDespawnFX.FragmentCount;
                Vector2 p0 = Vector2.zero;
                Vector2 p1 = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                Vector2 p2 = new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * radius;
                Vector2 center = (p0 + p1 + p2) / 3;
                Vector2 direction = center.normalized;
                float variation = Mathf.Repeat(i * .618034f, 1);
                Vector2 offset = direction * (radius * age * Mathf.Lerp(1.3f, 2f, variation)) + Vector2.down * (radius * age * age * .65f);
                float angle = (i % 2 == 0 ? 1 : -1) * age * Mathf.Lerp(75, 175, variation) * Mathf.Deg2Rad;
                float cosine = Mathf.Cos(angle), sine = Mathf.Sin(angle);
                int start = mesh.currentVertCount;
                AddPieceVertex(mesh, p0, center, offset, cosine, sine, scale, rect, uv, tint);
                AddPieceVertex(mesh, p1, center, offset, cosine, sine, scale, rect, uv, tint);
                AddPieceVertex(mesh, p2, center, offset, cosine, sine, scale, rect, uv, tint);
                mesh.AddTriangle(start, start + 1, start + 2);
            }
        }

        static void AddPieceVertex(VertexHelper mesh, Vector2 original, Vector2 center, Vector2 offset, float cosine, float sine, float scale, Rect rect, Vector4 uv, Color32 tint)
        {
            Vector2 relative = (original - center) * scale;
            Vector2 position = center + new Vector2(relative.x * cosine - relative.y * sine, relative.x * sine + relative.y * cosine) + offset;
            Vector2 texture = new Vector2(Mathf.Lerp(uv.x, uv.z, original.x / rect.width + .5f), Mathf.Lerp(uv.y, uv.w, original.y / rect.height + .5f));
            mesh.AddVert(position, tint, texture);
        }
    }
}
