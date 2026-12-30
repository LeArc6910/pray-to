using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The films of what is no skill of one press (Docs/PlayerMotion.md 7): a ranged class's passive at the moment it
    // shows, its own rule (aim, trap_bag, ammo, mixing) at work, and what the weapon in hand does by itself: strike, the
    // basic attack, and art, its own skill (--weapon gun). Each is asked for by its name in a skill's place.
    sealed partial class Stage
    {
        public static readonly HashSet<string> Extras = new HashSet<string>
        {
            "gun_instinct", "trapper", "gunnery", "concentration", ClassMechanics.Aim, ClassMechanics.TrapBag, ClassMechanics.Ammo, ClassMechanics.Mixing, "strike", "art",
        };
        // Skills that only make the basic attack better: the film has the player striking after them.
        static readonly HashSet<string> Strikes = new HashSet<string> { "rapid_stance", "hunting_instinct" };

        // The rule's points lie over the picture (the game has them on its bar, which is no part of the world).
        bool _points;

        void Learn(params string[] ids)
        {
            World.RestoreSkills(_player, _data.Classes, ids.Select(id => (id, 5)));
            _player.Mana = 9999;
        }

        // One of the skills learned, the points left as they are.
        void Again(string id, Vec2 aim)
        {
            var skill = _data.Classes.Skills.First(s => s.Id == id);
            _player.ClearCooldown(skill);
            _player.Mana = 9999;
            if (!World.UseSkill(_player.Id, _player.Skills.ToList().IndexOf(skill), aim)) Console.WriteLine($"  {id}: not used");
        }

        // Up and down before the foes, shooting all the way.
        void Run(Vec2 aim)
        {
            _follows = true;
            Play(0.4f, Vec2.Zero, aim);
            Play(1.1f, new Vec2(0, 1), aim, strike: true);
            Play(1.6f, new Vec2(0, -1), aim, strike: true);
            Play(0.5f, new Vec2(0, 1), aim, strike: true);
            _follows = false;
            _middle = _start;
        }

        List<Rgba[]> Extra(string id)
        {
            var right = new Vec2(1, 0);
            var up = new Vec2(0, 1);
            var down = new Vec2(-0.7071f, -0.7071f);
            _points = id != "strike" && id != "art";
            switch (id)
            {
                case "strike":
                    _follows = true;
                    Play(0.5f, Vec2.Zero, right);
                    Play(3.8f, Vec2.Zero, right, strike: true);
                    Play(0.4f, Vec2.Zero, down);
                    Play(1.8f, Vec2.Zero, down, strike: true);
                    Play(1.2f, up, right, strike: true);
                    Play(1.2f, up * -1, right, strike: true);
                    Play(0.8f, Vec2.Zero, right);
                    return _film;
                case "art":
                    for (int i = 0; i < 2; i++)
                    {
                        var aim = i == 0 ? right : down;
                        _player.ArtReady.Clear();
                        Play(0.5f, Vec2.Zero, aim);
                        if (!World.UseWeaponArt(_player.Id, aim)) Console.WriteLine("  art: not used");
                        Play(2.6f, Vec2.Zero, aim);
                    }
                    return _film;
                case "gun_instinct":
                    // The last step of the aim, twice: standing still, and between shots another way.
                    Learn(id, "quick_shot");
                    _player.MechanicValue = 3;
                    Play(1.5f, Vec2.Zero, right);
                    Again("quick_shot", right);
                    Play(1.3f, Vec2.Zero, right);
                    _player.MechanicValue = 3;
                    Play(2.2f, Vec2.Zero, down, strike: true);
                    return _film;
                case "trapper":
                    // The bag's last place filled, a trap out of it closing on a foe, and the place filled again.
                    Learn(id, "bear_trap");
                    Bag(4, 0.75f);
                    Play(1.5f, Vec2.Zero, right);
                    Again("bear_trap", right * 1.5f);
                    Play(0.1f, Vec2.Zero, right);
                    Bag(4, 0.45f);
                    Play(2.4f, Vec2.Zero, right);
                    Bag(4, 0.8f);
                    Play(1.4f, Vec2.Zero, down);
                    return _film;
                case "gunnery":
                    // The belt filled by the basic attack, then a gun set down that eats it, and filled again.
                    Learn(id, "gun_turret");
                    _player.MechanicValue = 6;
                    Play(0.5f, Vec2.Zero, right);
                    Play(1.8f, Vec2.Zero, right, strike: true);
                    Again("gun_turret", new Vec2(0.3f, 1.6f));
                    Play(4, Vec2.Zero, right, strike: true);
                    return _film;
                case "concentration":
                    Learn(id, "acid_flask", "healing_flask", "power_flask");
                    Play(0.4f, Vec2.Zero, right);
                    Again("acid_flask", right * 2.6f);
                    Play(1.1f, Vec2.Zero, right);
                    Again("healing_flask", right * 1.1f + up * 0.5f);
                    Play(1.7f, Vec2.Zero, right);
                    Again("power_flask", right * 1.2f - up * 1.2f);
                    Play(2.2f, Vec2.Zero, right);
                    return _film;
                case ClassMechanics.Aim:
                    // Filling as the player stands and shoots, spent by nothing, falling on the move.
                    Learn("snipe");
                    _player.MechanicValue = 0;
                    Play(0.4f, Vec2.Zero, right);
                    Play(2.6f, Vec2.Zero, right, strike: true);
                    Again("snipe", right);
                    Play(1.6f, Vec2.Zero, right);
                    _follows = true;
                    Play(0.9f, up, right, strike: true);
                    Play(0.9f, up * -1, right, strike: true);
                    Play(1.8f, Vec2.Zero, right, strike: true);
                    return _film;
                case ClassMechanics.TrapBag:
                    Learn("snare", "bear_trap", "blast_trap", "hunters_shot");
                    Bag(5, 0);
                    Play(0.5f, Vec2.Zero, right);
                    Again("bear_trap", right * 1.5f);
                    Play(0.9f, Vec2.Zero, right);
                    Again("snare", right * 2.6f + up * 0.9f);
                    Play(0.9f, Vec2.Zero, right);
                    Again("blast_trap", right * 3.4f - up * 0.7f);
                    Play(1.4f, Vec2.Zero, right);
                    Again("hunters_shot", right);
                    Play(4, Vec2.Zero, right);
                    return _film;
                case ClassMechanics.Ammo:
                    // A gun at its own pace with the belt empty, then fed.
                    Learn("gun_turret", "shell_shot");
                    _player.MechanicValue = 0;
                    Play(0.4f, Vec2.Zero, right);
                    Again("gun_turret", new Vec2(0.3f, 1.6f));
                    Play(2.6f, Vec2.Zero, right);
                    Again("shell_shot", right);
                    Play(1, Vec2.Zero, right);
                    Play(3.4f, Vec2.Zero, right, strike: true);
                    return _film;
                case ClassMechanics.Mixing:
                    Learn("acid_flask", "healing_flask", "power_flask", "haste_flask");
                    Play(0.4f, Vec2.Zero, right);
                    Again("healing_flask", right * 0.2f);
                    Play(1.1f, Vec2.Zero, right);
                    Again("power_flask", right * 1.7f + up * 0.8f);
                    Play(1.4f, Vec2.Zero, right);
                    Again("haste_flask", right * 1.4f - up * 1.3f);
                    Play(1.4f, Vec2.Zero, right);
                    Again("acid_flask", right * 3);
                    Play(2.8f, Vec2.Zero, right);
                    return _film;
            }
            throw new ArgumentException(id);
        }

        // How many traps the bag holds and how far the next has come.
        void Bag(int traps, float next)
        {
            _player.MechanicValue = traps;
            _player.Hunter.Bag = next;
        }

        // The points of the class's rule at the foot of the picture, in the colours of GameRoot.DrawMechanic.
        void Points(Rgba[] picture)
        {
            if (!_points || _player.Mechanic == null) return;
            string id = _player.Mechanic.Id;
            int most = _player.Mechanic.Max, value = _client.MechanicValue;
            float shimmer = 0.5f + 0.5f * MathF.Sin(Time.time * 7);
            var (lit, full, dark) = id == ClassMechanics.Aim ? ((255, 189, 82), (255, 247, 209), (51, 36, 18))
                : id == ClassMechanics.TrapBag ? ((219, 158, 97), (219, 158, 97), (43, 31, 20))
                : id == ClassMechanics.Ammo ? ((230, 173, 77), (255, 224, 128), (48, 38, 18))
                : ((92, 219, 179), (199, 255, 219), (18, 46, 38));
            if (value >= most || id == ClassMechanics.Mixing) lit = (Between(lit.Item1, full.Item1), Between(lit.Item2, full.Item2), Between(lit.Item3, full.Item3));
            const int size = 6, step = 8;
            int left = (Width - most * step) / 2, top = Height - 14;
            for (int y = -2; y < size + 2; y++)
                for (int x = -2; x < most * step; x++)
                {
                    int dot = x < 0 ? -1 : x / step;
                    bool on = y >= 0 && y < size && x >= 0 && x % step < size;
                    var colour = !on ? (12, 12, 16) : dot < value ? lit : dark;
                    picture[(top + y) * Width + left + x] = new Rgba((byte)colour.Item1, (byte)colour.Item2, (byte)colour.Item3, 255);
                }

            int Between(int a, int b) => (int)(a + (b - a) * shimmer);
        }
    }
}
