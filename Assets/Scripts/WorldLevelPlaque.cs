using System;
using System.Globalization;
using UnityEngine;

namespace PinPop
{
    internal sealed class WorldLevelPlaque : IDisposable
    {
        const int Width = 512, Height = 256, NumberHeight = 160;
        const int GlyphWidth = 110, GlyphHeight = 135;

        readonly Material material;
        readonly Texture2D original;
        readonly Color32[][] digits = new Color32[10][];
        readonly Color32[] numberPixels = new Color32[Width * NumberHeight];
        Color32[] englishHeading, originalHeading;
        Texture2D texture;
        int level = -1;
        bool turkish;

        public WorldLevelPlaque(Material material, Texture2D original)
        {
            this.material = material;
            this.original = original;
        }

        public void SetLevel(int value, bool useTurkish)
        {
            if (texture != null && level == value && turkish == useTurkish) return;

            if (texture == null || turkish != useTurkish)
            {
                var heading = useTurkish ? OriginalHeading() : englishHeading ??= Read("Localization/plaque-en");
                if (texture == null)
                {
                    texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                    material.mainTexture = texture;
                }
                texture.SetPixels32(0, NumberHeight, Width, Height - NumberHeight, heading);
            }

            Array.Clear(numberPixels, 0, numberPixels.Length);
            string text = (value + 1).ToString(CultureInfo.InvariantCulture);
            int left = Mathf.RoundToInt(256 - text.Length * 75.08f / 2);
            foreach (char c in text)
            {
                int digit = c - '0';
                var glyph = digits[digit] ??= Read("HtmlReference/plaque-digit-" + c);
                for (int y = 0; y < GlyphHeight; y++)
                for (int x = Mathf.Max(0, -left); x < Mathf.Min(GlyphWidth, Width - left); x++)
                {
                    var pixel = glyph[y * GlyphWidth + x];
                    if (pixel.a > 0) numberPixels[(y + 25) * Width + left + x] = pixel;
                }
                left += 75;
            }

            texture.SetPixels32(0, 0, Width, NumberHeight, numberPixels);
            texture.Apply(false);
            level = value;
            turkish = useTurkish;
        }

        Color32[] OriginalHeading()
        {
            if (originalHeading != null) return originalHeading;
            var pixels = original.GetPixels32();
            originalHeading = new Color32[Width * (Height - NumberHeight)];
            Array.Copy(pixels, Width * NumberHeight, originalHeading, 0, originalHeading.Length);
            return originalHeading;
        }

        static Color32[] Read(string path)
        {
            var source = Resources.Load<Texture2D>(path);
            if (source == null || !source.isReadable)
                throw new InvalidOperationException("Readable world plaque texture is missing: " + path);
            return source.GetPixels32();
        }

        public void Dispose()
        {
            if (texture != null) UnityEngine.Object.Destroy(texture);
        }
    }
}
