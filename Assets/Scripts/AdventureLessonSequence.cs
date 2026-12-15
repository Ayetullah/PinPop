using System.Collections.Generic;

namespace PinPop
{
    internal enum LessonKind { Bumper, Ice, Band, Gate }

    internal readonly struct AdventureLesson
    {
        public readonly LessonKind Kind;
        public readonly int Color, Bit;

        public AdventureLesson(LessonKind kind, int color, int bit)
        {
            Kind = kind;
            Color = color;
            Bit = bit;
        }
    }

    internal sealed class LessonBeat
    {
        public IReadOnlyList<AdventureLesson> Lessons { get; }
        public int Color { get; }
        public int SeenMask { get; }
        public bool HasBumper { get; }
        public bool HasGate { get; }
        public bool HasIce { get; }
        public bool HasBand { get; }

        internal LessonBeat(IReadOnlyList<AdventureLesson> lessons)
        {
            Lessons = lessons;
            Color = lessons[0].Color;
            foreach (var lesson in lessons)
            {
                SeenMask |= 1 << lesson.Bit;
                switch (lesson.Kind)
                {
                    case LessonKind.Bumper: HasBumper = true; break;
                    case LessonKind.Gate: HasGate = true; break;
                    case LessonKind.Ice: HasIce = true; break;
                    case LessonKind.Band: HasBand = true; break;
                }
            }
        }
    }

    internal static class AdventureLessonSequence
    {
        public static List<LessonBeat> Plan(IEnumerable<AdventureLesson> pending)
        {
            var result = new List<LessonBeat>();
            var singleShot = new List<AdventureLesson>();
            int insertion = -1;
            foreach (var lesson in pending)
            {
                // Ice and links need a second hit. Keep each protection lesson clear on its own.
                if (lesson.Kind == LessonKind.Ice || lesson.Kind == LessonKind.Band)
                {
                    result.Add(new LessonBeat(new[] { lesson }));
                    continue;
                }

                if (insertion < 0) insertion = result.Count;
                singleShot.Add(lesson);
            }

            if (insertion >= 0)
            {
                // Show the sideways approach before timing the shot through the gate.
                singleShot.Sort((a,b) => a.Kind.CompareTo(b.Kind));
                result.Insert(insertion, new LessonBeat(singleShot));
            }

            return result;
        }
    }
}
