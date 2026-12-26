namespace Game.Client
{
    // The songs of the finishers that have a place of their own (Song.Finale, WorldView.Ultimate.cs). Each boss's are in a
    // file of its own (MusicArt.<Boss>.cs); a line nobody has filled in is a boss with none.
    static partial class MusicArt
    {
        static partial void BlackKnightFinales(int which, ref Style style);
        static partial void SilkMotherFinales(int which, ref Style style);
        static partial void VoidLordFinales(int which, ref Style style);
        static partial void ShrineSamuraiFinales(int which, ref Style style);
        static partial void VeinEaterFinales(int which, ref Style style);
        static partial void LavaTitanFinales(int which, ref Style style);
        static partial void CrownWraithFinales(int which, ref Style style);
        static partial void TideSerpentFinales(int which, ref Style style);
        static partial void MadGeneralFinales(int which, ref Style style);
        static partial void CrystalQueenFinales(int which, ref Style style);
        static partial void AntlionFinales(int which, ref Style style);
        static partial void CaveWardenFinales(int which, ref Style style);
        static partial void GateTwinsFinales(int which, ref Style style);
        static partial void RoyalColossusFinales(int which, ref Style style);
        static partial void PlagueMarshalFinales(int which, ref Style style);
        static partial void VoidDevourerFinales(int which, ref Style style);
        static partial void FallenApostleFinales(int which, ref Style style);
        static partial void RedDragonFinales(int which, ref Style style);
        static partial void BlackHydraFinales(int which, ref Style style);
        static partial void OldDemonKingFinales(int which, ref Style style);
        static partial void HeroKyleFinales(int which, ref Style style);

        // Null where there is none.
        static Style Finale(string boss, int which)
        {
            Style style = null;
            switch (boss)
            {
                case "black_knight": BlackKnightFinales(which, ref style); break;
                case "silk_mother": SilkMotherFinales(which, ref style); break;
                case "void_lord": VoidLordFinales(which, ref style); break;
                case "shrine_samurai": ShrineSamuraiFinales(which, ref style); break;
                case "vein_eater": VeinEaterFinales(which, ref style); break;
                case "lava_titan": LavaTitanFinales(which, ref style); break;
                case "crown_wraith": CrownWraithFinales(which, ref style); break;
                case "tide_serpent": TideSerpentFinales(which, ref style); break;
                case "mad_general": MadGeneralFinales(which, ref style); break;
                case "crystal_queen": CrystalQueenFinales(which, ref style); break;
                case "antlion": AntlionFinales(which, ref style); break;
                case "cave_warden": CaveWardenFinales(which, ref style); break;
                case "gate_twins": case "gate_twins_ember": GateTwinsFinales(which, ref style); break;
                case "royal_colossus": RoyalColossusFinales(which, ref style); break;
                case "plague_marshal": PlagueMarshalFinales(which, ref style); break;
                case "void_devourer": VoidDevourerFinales(which, ref style); break;
                case "fallen_apostle": FallenApostleFinales(which, ref style); break;
                case "red_dragon": RedDragonFinales(which, ref style); break;
                case "black_hydra": BlackHydraFinales(which, ref style); break;
                case "old_demon_king": OldDemonKingFinales(which, ref style); break;
                case "hero_kyle": HeroKyleFinales(which, ref style); break;
            }
            return style;
        }

        internal static bool HasFinale(string boss, int which) => Finale(boss, which) != null;
    }
}
