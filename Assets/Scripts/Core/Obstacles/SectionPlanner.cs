using System;
using System.Collections.Generic;

namespace ToTheStars.Core.Obstacles
{
    public readonly struct Section
    {
        public readonly float Start;
        public readonly float End;
        public readonly SectionType Type;

        public float Length => End - Start;

        public Section(float start, float end, SectionType type)
        {
            Start = start; End = end; Type = type;
        }
    }

    /// <summary>
    /// Dzieli strefę przeszkód na sekcje tematyczne: pierwsza zawsze spokojna, brak dwóch takich samych pod rząd,
    /// typy losowane z wag zależnych od postępu (na początku spokojniej, dalej więcej mieszanek).
    /// </summary>
    public class SectionPlanner
    {
        static readonly SectionType[] Types =
            { SectionType.Calm, SectionType.RockField, SectionType.DroneZone, SectionType.CrawlerCanyon, SectionType.Mixed };

        readonly SectionSettings s;
        readonly float zStart, zEnd;
        readonly Random rng;

        public SectionPlanner(SectionSettings settings, float zStart, float zEnd, int seed)
        {
            s = settings ?? throw new ArgumentNullException(nameof(settings));
            this.zStart = zStart;
            this.zEnd = zEnd;
            rng = new Random(unchecked(seed * 1103515245 + 12345));
        }

        public IReadOnlyList<Section> Plan()
        {
            var result = new List<Section>();
            float cursor = zStart;
            SectionType previous = SectionType.Calm;
            while (cursor < zEnd - 1e-3f)
            {
                float length = result.Count == 0 ? s.firstSectionLength : Range(s.sectionLengthMin, s.sectionLengthMax);
                float end = cursor + length;
                // końcówka krótsza niż minimum dołączana do ostatniej sekcji
                if (zEnd - end < s.sectionLengthMin * 0.5f) end = zEnd;
                end = Math.Min(end, zEnd);

                float progress = (0.5f * (cursor + end) - zStart) / Math.Max(1e-3f, zEnd - zStart);
                SectionType type = result.Count == 0 ? SectionType.Calm : Pick(progress, previous);
                result.Add(new Section(cursor, end, type));
                previous = type;
                cursor = end;
            }
            return result;
        }

        SectionType Pick(float progress, SectionType exclude)
        {
            float total = 0f;
            foreach (var t in Types) if (t != exclude) total += Math.Max(0f, s.WeightAt(t, progress));
            if (total <= 0f) return exclude == SectionType.Calm ? SectionType.RockField : SectionType.Calm;

            float pick = (float)rng.NextDouble() * total;
            foreach (var t in Types)
            {
                if (t == exclude) continue;
                pick -= Math.Max(0f, s.WeightAt(t, progress));
                if (pick <= 0f) return t;
            }
            return exclude == SectionType.Calm ? SectionType.RockField : SectionType.Calm;
        }

        float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
    }
}
