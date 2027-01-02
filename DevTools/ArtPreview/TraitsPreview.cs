using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Game.Core;

namespace Game.Client
{
    // --only weapontraits (Docs/WeaponTable.md 4절): each boss weapon's trait as the game draws it (SkillFx.Traits.cs) beside the hero
    // and a row of slimes, a row a trait, at four moments (out/weapon_traits.png).
    static class TraitsPreview
    {
        const int T = TileArt.Size, W = 10 * T, H = 72, Label = 9, Gap = 2, Scale = 2, HeroX = 36, HeroY = 52, Foe = 28;
        static readonly Rgba Backdrop = Rgba.Hex("#0A0A0F"), Tag = Rgba.Hex("#E8E0C8");

        public static void Write(string output, LootData loot)
        {
            Directory.CreateDirectory(output);
            var floor = TileArt.Ground(TileArt.Index(GroundKind.Floor, 0, 0));
            var slime = CreatureArt.Monster("slime", Rgba.Hex("#6FCF5A"), 0);
            var bosses = loot.Bases.Where(b => b.Trait != null).GroupBy(b => b.Trait.Value.Kind).OrderBy(g => g.Key).Select(g => g.First()).ToList();
            // The elites' cores' beside them, on a plain sword.
            var rows = bosses.Select(b => (Weapon: b, From: b.Legendary, Trait: b.Trait.Value)).ToList();
            var sword = loot.FindBase("iron_sword");
            foreach (var core in loot.Cores)
                foreach (var effect in core.Weapon)
                    if (effect.Kind.ToString().StartsWith("Trait", StringComparison.Ordinal) && rows.All(x => x.Trait.Kind != effect.Kind)) rows.Add((sword, core.Id, effect));
            // And what the armour cores show: the threads a roll leaves, and Kyle's last stand.
            rows.Add((sword, "core_silk_mother", new GearEffect(GearEffectKind.TraitSilk, 1.2f)));
            rows.Add((sword, "core_hero_kyle", new GearEffect(GearEffectKind.TraitLastStand, 1.2f)));
            int half = (rows.Count + 1) / 2, rowH = H + Label + Gap;
            var sheet = new PixelImage(8 * (W + Gap), half * rowH);
            sheet.Fill(0, 0, sheet.Width, sheet.Height, Backdrop);
            for (int r = 0; r < rows.Count; r++)
            {
                var trait = rows[r].Trait;
                int left = r / half * 4 * (W + Gap), top = r % half * rowH;
                sheet.Small(left + 2, top + 1, $"{rows[r].From.ToUpperInvariant().Replace('_', ' ')}  {trait.Kind.ToString().Substring(5).ToUpperInvariant()}", Tag);
                var moments = MomentsOf(trait);
                for (int i = 0; i < 4; i++) sheet.Draw(Render(rows[r].Weapon, trait, moments[i].Phase, moments[i].Time, floor, slime), left + i * (W + Gap), top + Label);
            }
            string path = Path.Combine(output, "weapon_traits.png");
            Png.Save(SkillFxPreview.Scaled(sheet, Scale), path);
            Console.WriteLine($"Wrote {path}");
        }

        static (TraitPhase Phase, float Time)[] MomentsOf(GearEffect trait)
        {
            const TraitPhase S = TraitPhase.Strike, B = TraitPhase.Start, M = TraitPhase.Mark;
            return trait.Kind switch
            {
                GearEffectKind.TraitSandpit => new[] { (S, 0.05f), (S, 0.3f), (S, 0.7f), (S, 1.15f) },
                GearEffectKind.TraitLava => new[] { (S, 0.06f), (S, 0.2f), (S, 1f), (S, 2.4f) },
                GearEffectKind.TraitSeed => new[] { (M, 0.3f), (S, 0.03f), (S, 0.12f), (S, 0.24f) },
                GearEffectKind.TraitFeather => new[] { (M, 0.05f), (M, 0.4f), (S, 0.03f), (S, 0.1f) },
                GearEffectKind.TraitSentence => new[] { (M, 0.5f), (M, 2.9f), (S, 0.07f), (S, 0.2f) },
                GearEffectKind.TraitSoul => new[] { (B, 0.08f), (B, 0.2f), (S, 0.05f), (S, 0.2f) },
                GearEffectKind.TraitEcho => new[] { (B, 0.1f), (B, 0.3f), (S, 0.05f), (S, 0.18f) },
                GearEffectKind.TraitRats => new[] { (B, 0.08f), (B, 0.3f), (S, 0.08f), (S, 0.25f) },
                GearEffectKind.TraitTwin => new[] { (B, 0.05f), (B, 0.12f), (B, 0.18f), (B, 0.3f) },
                GearEffectKind.TraitStar => new[] { (B, 0.2f), (B, 0.6f), (S, 0.1f), (S, 0.3f) },
                GearEffectKind.TraitThread => new[] { (S, 0.04f), (S, 0.15f), (S, 0.3f), (M, 0.12f) },
                GearEffectKind.TraitTide => new[] { (S, 0.1f), (S, 0.3f), (S, 0.5f), (S, 0.65f) },
                GearEffectKind.TraitScorch => new[] { (S, 0.06f), (S, 0.3f), (S, 1.5f), (S, 2.9f) },
                GearEffectKind.TraitWorker => new[] { (B, 0.1f), (B, 0.35f), (S, 0.1f), (S, 0.3f) },
                GearEffectKind.TraitLone => new[] { (B, 0.08f), (B, 0.3f), (S, 0.06f), (S, 0.2f) },
                GearEffectKind.TraitSilk => new[] { (S, 0.06f), (S, 0.3f), (S, 1.5f), (S, 2.95f) },
                GearEffectKind.TraitLastStand => new[] { (S, 0.05f), (S, 0.2f), (S, 0.4f), (S, 0.7f) },
                _ => new[] { (S, 0.04f), (S, 0.12f), (S, 0.22f), (S, 0.38f) },
            };
        }

        static PixelImage Render(ItemBase weapon, GearEffect trait, TraitPhase phase, float time, PixelImage floor, PixelImage slime)
        {
            var scene = new SkillFxPreview.Scene { Width = W, Height = H, HeroX = HeroX, HeroY = HeroY, Slime = slime };
            scene.Hero = HeroArt.Draw(Look.Side, phase == TraitPhase.Strike && time < 0.15f ? HeroMove.Attack3 : HeroMove.Stand, 0, HeroGear.PlainKind(weapon.Kind.Id), Rgba.Hex("#3F7FD8"));
            foreach (int x in new[] { Foe, Foe + 40, Foe + 72 }) scene.Slimes.Add((HeroX + x, HeroY));
            var image = new PixelImage(W, H);
            for (int y = 0; y < H; y += floor.Height)
                for (int x = 0; x < W; x += floor.Width) image.Draw(floor, x, y);
            // The size the event carries, and where it is laid from: the player's own, or the struck one's.
            float size = trait.Kind switch
            {
                GearEffectKind.TraitDawn => 2.7f,
                GearEffectKind.TraitHeads => 3.2f,
                GearEffectKind.TraitThread or GearEffectKind.TraitSoul => 2.5f,
                GearEffectKind.TraitFeather => Foe / 16f,
                GearEffectKind.TraitGnaw => 1,
                GearEffectKind.TraitIai or GearEffectKind.TraitEcho or GearEffectKind.TraitRats or GearEffectKind.TraitTwin => 1.2f,
                GearEffectKind.TraitSplash => 2.5f,
                GearEffectKind.TraitFrost or GearEffectKind.TraitWorker => 1,
                GearEffectKind.TraitLone => 1.9f,
                GearEffectKind.TraitSilk or GearEffectKind.TraitLastStand => trait.A,
                _ => trait.B,
            };
            bool own = trait.Kind == GearEffectKind.TraitWave || trait.Kind == GearEffectKind.TraitTide || trait.Kind == GearEffectKind.TraitGrudge || trait.Kind == GearEffectKind.TraitDawn
                || trait.Kind == GearEffectKind.TraitHeads || trait.Kind == GearEffectKind.TraitBreath
                || trait.Kind is GearEffectKind.TraitLone or GearEffectKind.TraitSilk or GearEffectKind.TraitLastStand;
            bool feet = phase == TraitPhase.Mark && trait.Kind != GearEffectKind.TraitFeather || trait.Kind == GearEffectKind.TraitEcho && phase == TraitPhase.Start;
            float ox = trait.Kind is GearEffectKind.TraitSilk or GearEffectKind.TraitLastStand ? 0 : own ? 8 : Foe, oy = feet ? 0 : 8;
            var ways = trait.Kind == GearEffectKind.TraitHeads ? new[] { -32f, 0, 32 } : trait.Kind == GearEffectKind.TraitTwin || trait.Kind == GearEffectKind.TraitFeather ? new[] { 180f } : new[] { 0f };
            var stamps = new List<FxStamp>();
            foreach (float way in ways)
                SkillFx.Stamps(FxProgram.Cast, SkillFx.TraitId(trait.Kind, phase), new FxContext { Dir = way * (float)Math.PI / 180, Radius = size * T, Length = size * T, Seed = 7, Main = FxRamp.Steel }, time, stamps);
            foreach (var stamp in stamps) if (stamp.Ground) SkillFxPreview.Blit(image, scene, ox, oy, stamp);
            foreach (var stamp in stamps) if (stamp.Shape == FxShape.Light) SkillFxPreview.Blit(image, scene, ox, oy, stamp);
            foreach (var (x, y) in scene.Slimes) image.Draw(slime, x - slime.Width / 2, y - slime.Height + 2);
            image.Draw(scene.Hero, scene.HeroX - HeroArt.FeetX, scene.HeroY - HeroArt.FeetY);
            foreach (var stamp in stamps) if (!stamp.Ground && stamp.Shape != FxShape.Light) SkillFxPreview.Blit(image, scene, ox, oy, stamp);
            return image;
        }
    }
}
