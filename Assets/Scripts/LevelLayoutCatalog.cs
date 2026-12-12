using System;
using UnityEngine;

namespace PinPop
{
    [Serializable]
    internal sealed class LevelLayoutCatalog
    {
        [Serializable]
        internal sealed class Pattern
        {
            public float xOddRow, xEvenRow, xCenteredRow, xBandCenteredRow, rowSpread;
            public float zOddGroup, zEvenGroup, zColumn, zFromCenter;

            public void Apply(int row, int column, int group, int band, float center, float gap, ref float x, ref float z)
            {
                if (rowSpread != 0)
                    x = center + (column - .5f) * gap * (1 + row * rowSpread);
                bool oddRow = row % 2 != 0;
                bool oddGroup = group % 2 != 0;
                x += (oddRow ? xOddRow : xEvenRow) + (row - 1) * (xCenteredRow + (band == 0 ? -xBandCenteredRow : xBandCenteredRow));
                z += (oddGroup ? zOddGroup : zEvenGroup) + column * zColumn + Mathf.Abs(center) * zFromCenter;
            }
        }

        public int[] openLaneLevels;
        public int[] staggeredLaneLevels;
        public Pattern[] patterns;
        static LevelLayoutCatalog current;

        public static LevelLayoutCatalog Current
        {
            get
            {
                if (current != null) return current;
                var asset = Resources.Load<TextAsset>("Levels/layout-catalog");
                if (asset == null) throw new InvalidOperationException("PinPop level layout catalog is missing.");
                var catalog = JsonUtility.FromJson<LevelLayoutCatalog>(asset.text);
                if (catalog?.openLaneLevels == null || catalog.staggeredLaneLevels == null
                    || catalog.patterns == null || catalog.patterns.Length == 0 || Array.Exists(catalog.patterns, item => item == null))
                    throw new InvalidOperationException("PinPop level layout catalog is incomplete.");
                return current = catalog;
            }
        }

        public bool UsesOpenLanes(int level) => Array.IndexOf(openLaneLevels, level + 1) >= 0;
        public bool UsesStaggeredLanes(int level) => Array.IndexOf(staggeredLaneLevels, level + 1) >= 0;
    }
}
