using System;

namespace ToTheStars.Core.Terrain
{
    /// <summary>Adapter: profil 1D h(z) jako pole 2D niezależne od x (testy, proste tory).</summary>
    public class ProfileField : ITerrainField
    {
        readonly IHeightProfile profile;

        public ProfileField(IHeightProfile profile, float trackHalfWidth)
        {
            this.profile = profile ?? throw new ArgumentNullException(nameof(profile));
            TrackHalfWidth = trackHalfWidth;
        }

        public float TrackHalfWidth { get; }

        public float Height(float x, float z) => profile.Height(z);

        public TerrainSample Sample(float x, float z) => new TerrainSample(profile.Height(z), 0f, profile.Slope(z));
    }
}
