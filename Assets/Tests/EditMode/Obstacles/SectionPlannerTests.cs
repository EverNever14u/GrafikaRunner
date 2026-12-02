using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ToTheStars.Core.Obstacles;

namespace ToTheStars.Tests.EditMode.Obstacles
{
    public class SectionPlannerTests
    {
        static readonly SectionSettings S = new SectionSettings();

        static IReadOnlyList<Section> Plan(int seed, float start = 80f, float end = 4810f) =>
            new SectionPlanner(S, start, end, seed).Plan();

        [Test]
        public void Plan_IsDeterministic()
        {
            var a = Plan(4); var b = Plan(4);

            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++)
            {
                Assert.AreEqual(a[i].Type, b[i].Type);
                Assert.AreEqual(a[i].Start, b[i].Start, 1e-5f);
            }
        }

        [Test]
        public void Sections_CoverWholeRange_Contiguously_WithLengthsInBounds()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                var plan = Plan(seed);
                Assert.AreEqual(80f, plan[0].Start, 1e-4f);
                Assert.AreEqual(4810f, plan[plan.Count - 1].End, 1e-4f);
                for (int i = 0; i < plan.Count; i++)
                {
                    if (i > 0) Assert.AreEqual(plan[i - 1].End, plan[i].Start, 1e-4f, "contiguous");
                    // pierwsza sekcja ma własną (krótką) długość, ostatnia może być dociągnięta do końca strefy
                    if (i > 0 && i < plan.Count - 1)
                        Assert.That(plan[i].Length, Is.InRange(S.sectionLengthMin - 1e-3f, S.sectionLengthMax + 1e-3f));
                }
            }
        }

        [Test]
        public void FirstSection_IsCalm_AndNoTypeRepeatsBackToBack()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var plan = Plan(seed);
                Assert.AreEqual(SectionType.Calm, plan[0].Type);
                for (int i = 1; i < plan.Count; i++)
                    Assert.AreNotEqual(plan[i - 1].Type, plan[i].Type, $"seed={seed} section {i}");
            }
        }

        [Test]
        public void LaterSections_AreHarder()
        {
            int earlyMixed = 0, lateMixed = 0;
            for (int seed = 0; seed < 40; seed++)
                foreach (var s in Plan(seed))
                {
                    bool early = s.End < 80f + (4810f - 80f) / 3f;
                    bool late = s.Start > 4810f - (4810f - 80f) / 3f;
                    if (s.Type == SectionType.Mixed) { if (early) earlyMixed++; if (late) lateMixed++; }
                }

            Assert.Greater(lateMixed, earlyMixed, "mixed sections are more common later");
        }

        [Test]
        public void FirstCalmSection_IsShort_AndCalmSectionsAreRare()
        {
            int calm = 0, total = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var plan = Plan(seed);
                Assert.AreEqual(S.firstSectionLength, plan[0].Length, 1e-3f, "short warm-up, then straight into action");
                for (int i = 1; i < plan.Count; i++)
                {
                    total++;
                    if (plan[i].Type == SectionType.Calm) calm++;
                }
            }

            Assert.Less(calm, total * 0.15f, $"calm sections: {calm}/{total}");
        }

        [Test]
        public void EveryEnemyType_Appears_OnFullTrack()
        {
            var types = new HashSet<SectionType>();
            for (int seed = 0; seed < 10; seed++) foreach (var s in Plan(seed)) types.Add(s.Type);

            CollectionAssert.IsSupersetOf(types, new[]
            {
                SectionType.Calm, SectionType.RockField, SectionType.DroneZone, SectionType.CrawlerCanyon, SectionType.Mixed
            });
        }

        [Test]
        public void Plan_WorksForAnyTrackLength()
        {
            foreach (float end in new[] { 600f, 1500f, 12000f })
            {
                var plan = Plan(1, 80f, end);
                Assert.Greater(plan.Count, 0);
                Assert.AreEqual(end, plan.Last().End, 1e-3f);
            }
        }

        [Test]
        public void Mix_ForEachType_HasExpectedContent()
        {
            Assert.AreEqual(0f, S.MixFor(SectionType.Calm).drones);
            Assert.Greater(S.MixFor(SectionType.RockField).walls, 0f);
            Assert.Greater(S.MixFor(SectionType.DroneZone).drones, 0f);
            Assert.Greater(S.MixFor(SectionType.CrawlerCanyon).crawlers, 0f);
            var mixed = S.MixFor(SectionType.Mixed);
            Assert.Greater(mixed.rocks * mixed.drones * mixed.crawlers, 0f);
        }
    }
}
