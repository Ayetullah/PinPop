using System;
using System.Collections.Generic;

namespace PinPop
{
    internal sealed class BoardBallQueue
    {
        int nextIndex;
        public List<int> Colors { get; } = new List<int>();

        public void Reset()
        {
            Colors.Clear();
            nextIndex = 0;
        }

        public void Rotate()
        {
            int first = Colors[0];
            Colors.RemoveAt(0);
            Colors.Add(first);
        }

        public void Fill(int level, int moves, Predicate<int> colorRemains)
        {
            if (moves <= 0 || Colors.Count > moves) return;

            int colorCount = PinPopLayouts.ColorCount(level);
            int available = 0;
            for (int color = 0; color < colorCount; color++)
                if (colorRemains(color)) available |= 1 << color;
            if (available == 0) return;

            while (Colors.Count <= moves)
            {
                int color = PinPopLayouts.QueueColor(level, nextIndex);
                nextIndex = (nextIndex + 1) % colorCount;
                if ((available & (1 << color)) != 0) Colors.Add(color);
            }
        }
    }
}
