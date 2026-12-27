using System;

namespace Game.Client
{
    // The cryomancer's grown ice is made smaller as well as thinner when its ordinary skills are turned down (FxTone):
    // it stands in crowds of one blue, so thinning it alone hardly shows. The other classes' figures keep their size.
    static partial class FxTone
    {
        // How big it still is at Strength 1.
        public const float Figure = 0.85f;

        static partial void CryomancerFigure(ref FxStamp stamp, float wide)
        {
            if (wide <= 0) return;
            int size = SkillFxArt.Wide(stamp.Size * Part(Keep(Figure), wide)), kind = stamp.Frame & ~63;
            if (kind == SkillFxArt.IceSpire || kind == SkillFxArt.IceBerg)
            {
                // What stands on the floor still stands where it stood.
                float down = (stamp.Size - size) / 2f * (kind == SkillFxArt.IceBerg ? SkillFxArt.BergTall : 1), turn = stamp.Angle * (float)Math.PI / 180;
                stamp.X += (float)Math.Sin(turn) * down;
                stamp.Y -= (float)Math.Cos(turn) * down;
            }
            stamp.Size = size;
        }
    }
}
