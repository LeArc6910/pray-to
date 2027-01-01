using System.Linq;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // The quick slots: the skills, then the potion. On PC a row of Q E R F and C at the bottom middle; on touch
    // screens the skills are a block of buttons two wide in the bottom right corner, under the thumb that aims, with
    // the potion button left of its bottom row. The dodge roll has a smaller slot of its own: right of the potion on
    // PC, above the potion button on touch screens (beside the skills' upper row, nearest the thumb that aims).
    // Each is a panel (UiSkin) with a stripe in its colour, a shade that
    // shrinks as it cools down, and for a skill a coloured edge while its buff runs; the potion shows its icon. Using
    // them goes through Controls; this draws and marks the buttons.
    static class SkillBar
    {
        const float KeySize = 64;
        // The most skill slots a player can have, for keeping room for all of them.
        public const int MostSkills = ClassRules.SkillSlots;
        const float ButtonSize = 62;
        // The roll's slot, on PC and touch alike (Docs/WorldRework.md 구르기: a 48-point button).
        public const float RollSize = 48;
        const float Gap = 6;
        const float Margin = 12;
        const float TooltipWidth = 260;
        // Inside the panel's frame.
        const float Inner = UiArt.PanelBorder * UiArt.Scale;
        const float IconSize = 28;

        static GUIStyle _nameStyle;
        static GUIStyle _timeStyle;
        static GUIStyle _keyStyle, _rankStyle;

        // How many skill slots the bar lays out: one row of four at most (2026-12-03: eight slots in rows A and B, one
        // shown at a time).
        public static int Shown(int skills) => Mathf.Min(skills, ClassRules.RowSlots);

        // Slot `skills` (one past the last skill shown) is the potion. Slots are places on the bar, 0 to 3, whichever
        // row is shown.
        public static Rect Area(int slot, int skills)
        {
            if (slot >= skills) slot = Shown(skills);
            skills = Shown(skills);
            if (Controls.UsingTouch)
            {
                int columns = Mathf.Min(2, skills);
                float blockLeft = Ui.Width - Margin - columns * ButtonSize - Mathf.Max(0, columns - 1) * Gap;
                float bottom = Ui.Height - Margin - ButtonSize;
                if (slot == skills) return new Rect(blockLeft - (columns > 0 ? Gap : 0) - ButtonSize, bottom, ButtonSize, ButtonSize);
                int rows = (skills + 1) / 2;
                float top = bottom - (rows - 1) * (ButtonSize + Gap);
                return new Rect(blockLeft + slot % 2 * (ButtonSize + Gap), top + slot / 2 * (ButtonSize + Gap), ButtonSize, ButtonSize);
            }
            int count = skills + 1;
            float width = count * KeySize + (count - 1) * Gap;
            return new Rect((Ui.Width - width) / 2 + slot * (KeySize + Gap), Ui.Height - Margin - KeySize, KeySize, KeySize);
        }

        // The [A→B] button that flips rows A and B, with more than four skills: on touch over the skills' block (over the
        // roll on a low screen, where the lines under the minimap come down to the block); on PC right of the roll.
        public static Rect RowArea(int skills)
        {
            var roll = RollArea(skills);
            if (!Controls.UsingTouch) return new Rect(roll.xMax + Gap, roll.y, RollSize, RollSize);
            if (Ui.Short) return new Rect(roll.x, roll.y - Gap - RollSize, RollSize, RollSize);
            var first = Area(0, skills);
            return new Rect(first.x, first.y - Gap - RollSize, RollSize, RollSize);
        }

        // The dodge roll's slot.
        public static Rect RollArea(int skills)
        {
            var potion = Area(skills, skills);
            return Controls.UsingTouch
                ? new Rect(potion.xMax - RollSize, potion.y - Gap - RollSize, RollSize, RollSize)
                : new Rect(potion.xMax + Gap, potion.yMax - RollSize, RollSize, RollSize);
        }

        // The weapons' slot (Docs/Weapons.md, 무기 두 벌): on the PC bar left of the first skill, on touch left of the
        // roll button.
        public static Rect WeaponArea(int skills)
        {
            if (Controls.UsingTouch)
            {
                var roll = RollArea(skills);
                return new Rect(roll.x - Gap - RollSize, roll.y, RollSize, RollSize);
            }
            var first = Area(0, skills);
            return new Rect(first.x - Gap - KeySize, first.y, KeySize, KeySize);
        }

        // The weapon art's slot (Docs/Weapons.md 묶음 C): on the PC bar left of the weapons' slot, on touch right above
        // it, a little bigger (there is no fixed attack button on touch, the right half is the attack stick; this is the
        // nearest the aiming thumb gets without covering the stick).
        public const float ArtSize = 56;

        public static Rect ArtArea(int skills)
        {
            var weapons = WeaponArea(skills);
            // Before the first skill the slots stand close in the corner, and on a low screen one over the weapons' would
            // reach [가방]·[메뉴] and the button under them (740×360, 2026-12-27): left of the weapons' there.
            if (Controls.UsingTouch && Ui.Short && skills == 0) return new Rect(weapons.x - Gap - ArtSize, weapons.yMax - ArtSize, ArtSize, ArtSize);
            if (Controls.UsingTouch) return new Rect(weapons.center.x - ArtSize / 2, weapons.y - Gap - ArtSize, ArtSize, ArtSize);
            return new Rect(weapons.x - Gap - KeySize, weapons.y, KeySize, KeySize);
        }

        // The ultimate's slot (Docs/ClassW0.md W0b), shown once one is learned: on touch a big button over the skills'
        // two by two block (on a low screen, a phone held sideways, where the lines under the minimap come down to the
        // block, left of the weapon art instead); on the PC bar left of the art.
        public const float UltimateSize = 72;
        const float ShortUltimateSize = 60;

        public static Rect UltimateArea(int skills)
        {
            var art = ArtArea(skills);
            if (!Controls.UsingTouch) return new Rect(art.x - Gap - KeySize, art.y, KeySize, KeySize);
            if (Ui.Short)
                return new Rect(art.x - Gap - ShortUltimateSize, art.center.y - ShortUltimateSize / 2, ShortUltimateSize, ShortUltimateSize);
            // Over the block and over the roll beside it (with one skill the block is one row, level with the roll: the
            // 2026-11-30 sweep found the button on the roll's corner).
            float top = Mathf.Min(Area(0, Mathf.Max(1, skills)).y, RollArea(skills).y);
            float right = Ui.Width - Margin;
            return new Rect(right - UltimateSize, top - Gap - UltimateSize, UltimateSize, UltimateSize);
        }

        // Whether the last bar drawn had the ultimate's slot (one learned), for Bounds.
        static bool _ultimateShown;
        internal static bool UltimateShown => _ultimateShown;

        // Everything the slots cover, for keeping other text clear of them.
        public static Rect Bounds(int skills)
        {
            var bounds = Area(skills, skills);
            var roll = RollArea(skills);
            bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, roll.xMin), Mathf.Min(bounds.yMin, roll.yMin), Mathf.Max(bounds.xMax, roll.xMax), Mathf.Max(bounds.yMax, roll.yMax));
            var weapons = WeaponArea(skills);
            bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, weapons.xMin), Mathf.Min(bounds.yMin, weapons.yMin), Mathf.Max(bounds.xMax, weapons.xMax), Mathf.Max(bounds.yMax, weapons.yMax));
            var art = ArtArea(skills);
            bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, art.xMin), Mathf.Min(bounds.yMin, art.yMin), Mathf.Max(bounds.xMax, art.xMax), Mathf.Max(bounds.yMax, art.yMax));
            if (_ultimateShown)
            {
                var ultimate = UltimateArea(skills);
                bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, ultimate.xMin), Mathf.Min(bounds.yMin, ultimate.yMin), Mathf.Max(bounds.xMax, ultimate.xMax), Mathf.Max(bounds.yMax, ultimate.yMax));
            }
            if (skills > ClassRules.RowSlots)
            {
                var row = RowArea(skills);
                bounds = Rect.MinMaxRect(Mathf.Min(bounds.xMin, row.xMin), Mathf.Min(bounds.yMin, row.yMin), Mathf.Max(bounds.xMax, row.xMax), Mathf.Max(bounds.yMax, row.yMax));
            }
            for (int slot = 0; slot < Shown(skills); slot++)
            {
                var area = Area(slot, skills);
                bounds = Rect.MinMaxRect(
                    Mathf.Min(bounds.xMin, area.xMin), Mathf.Min(bounds.yMin, area.yMin), Mathf.Max(bounds.xMax, area.xMax), Mathf.Max(bounds.yMax, area.yMax));
            }
            return bounds;
        }

        public static void Draw(WorldClient client)
        {
            _nameStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _timeStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter };
            // Unclipped and without padding: the Korean font's tall lines put a letter low in its box, and a clipped box
            // cut the letter's lower half off (LOCAL_TASKS.md, the 2026-10-31 UI recheck).
            _keyStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.UpperLeft,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                wordWrap = false,
            };
            // Against the right edge, clear of a row B key's two letters (우Q).
            _rankStyle ??= new GUIStyle(_keyStyle) { alignment = TextAnchor.UpperRight };
            Ui.Text(_nameStyle, 12);
            Ui.Text(_rankStyle, 12, bold: true);
            Ui.Text(_timeStyle, 20, bold: true);
            Ui.Text(_keyStyle, 12, bold: true);

            int count = client.Skills.Count;
            // The row shown (A, or B while the row key is held or after [A→B]); its four go in the bar's four places.
            int start = count > ClassRules.RowSlots ? Controls.SkillRowStart : 0;
            for (int place = 0; place < Shown(count); place++)
            {
                int slot = start + place;
                var area = Area(place, count);
                Ui.Probe($"스킬 버튼 {place + 1}", area);
                if (slot >= count)
                {
                    // Row B with fewer than four: the empty places stay, so the buttons do not move.
                    if (Controls.UsingTouch) Controls.Block(area);
                    Panel(area, new Color(0.5f, 0.5f, 0.5f));
                    continue;
                }
                var skill = client.Skills[slot];
                if (Controls.UsingTouch)
                {
                    Controls.Block(area);
                    Controls.SkillButton(area, slot);
                }

                float cooldown = client.CooldownLeft(slot);
                float buff = client.BuffLeft(slot);
                var color = Palette.Of(skill.Tags | skill.Grants);
                Panel(area, color);
                if (buff > 0) Outline(area, color, 3);

                var previous = GUI.color;
                // The skill's icon, dim while it waits, and also when there is not mana enough for it.
                GUI.color = cooldown > 0 || client.IsDead || !client.HasManaFor(slot) ? new Color(1, 1, 1, 0.45f) : Color.white;
                Sprites.DrawInGui(IconArea(area), Sprites.Icon(skill));
                GUI.color = previous;
                int rank = client.PowerOf(skill);
                if (rank > 1) GUI.Label(new Rect(area.xMax - Inner - 26, area.y + Inner, 24, 18), RankMark(rank), _rankStyle);
                if (!Controls.UsingTouch) GUI.Label(KeyArea(area), Controls.SkillKeyName(slot), _keyStyle);

                Shade(area, cooldown, skill.Cooldown);
                if (buff > 0)
                {
                    GUI.color = color;
                    GUI.Label(new Rect(area.x + Inner, area.yMax - Inner - 22, area.width - Inner * 2, 18), (SkillRuleNames.IsToggle(skill.Rule) ? "켬" : Mathf.CeilToInt(buff) + "초"), _keyStyle);
                    GUI.color = previous;
                }
                // On auto (the host uses it when it is ready in a fight): a small mark in the lower right corner.
                if (client.IsAuto(skill))
                    GUI.Label(new Rect(area.xMax - Inner - 26, area.yMax - Inner - 18, 26, 16), "자동", _keyStyle);

                if (!Controls.UsingTouch && area.Contains(Event.current.mousePosition))
                {
                    string tags = skill.Tags == SkillTag.None ? "" : " · " + StatText.TagNames(skill.Tags);
                    var gems = client.GemsIn(skill);
                    DrawTooltip($"{skill.Name} {rank}단계 ({skill.Class.Name}){tags}\n{skill.Description}\n{SkillText.Numbers(skill, rank, client.Stats, client.SupportsOf(skill))}"
                        + (gems.Count > 0 ? $"\n변형: {string.Join(", ", gems.Select(g => g.Name))}" : "")
                        + SkillText.WeaponNote(skill, client.Stats), area);
                }
            }
            if (count > ClassRules.RowSlots) DrawRow(RowArea(count));
            DrawPotion(client, Area(count, count));
            DrawRoll(client, RollArea(count));
            DrawWeapons(client, WeaponArea(count));
            DrawArt(client, ArtArea(count));
            _ultimateShown = client.Ultimate != null;
            if (_ultimateShown) DrawUltimate(client, UltimateArea(count));
        }

        // The learned ultimate: its icon on a gold-rimmed panel in its class's colour, shaded while its long cooldown
        // runs (the seconds, or minutes and seconds, left), and its rim glowing while it is ready (Docs/ClassOverhaul.md
        // 1절 휴대폰). Pressed by T, a click or a tap (Controls.UltimateButton); known to the playtests as 필살기.
        static void DrawUltimate(WorldClient client, Rect area)
        {
            var skill = client.Ultimate;
            Controls.Block(area);
            Controls.UltimateButton(area);
            Ui.Probe("필살기", area);
            var color = ToColor(GrowthArt.ClassColor(skill.Class));
            Panel(area, color);
            float left = client.UltimateCooldownLeft;
            bool ready = client.UltimateReady && !client.IsDead;
            var previous = GUI.color;
            GUI.color = ready ? Color.white : new Color(1, 1, 1, 0.45f);
            Sprites.DrawInGui(IconArea(area), Sprites.Icon(skill));
            GUI.color = previous;
            if (!Controls.UsingTouch) GUI.Label(KeyArea(area), Controls.UltimateKeyName, _keyStyle);
            if (left > 0)
            {
                float share = Mathf.Clamp01(client.UltimateCooldownShare);
                Fill(new Rect(area.x, area.y, area.width, area.height * share), new Color(0, 0, 0, 0.5f));
                int seconds = Mathf.CeilToInt(left);
                GUI.Label(area, seconds.ToString(), _timeStyle);
            }
            // Gold rim, beating while ready (steady with less motion); a thin dull one while it waits.
            float beat = Settings.ReduceMotion ? 1 : 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 3));
            Outline(area, ready ? new Color(1f, 0.85f, 0.35f, beat) : new Color(0.6f, 0.5f, 0.3f, 0.6f), ready ? 3 : 1);

            if (!Controls.UsingTouch && area.Contains(Event.current.mousePosition))
            {
                int rank = client.RankOf(skill);
                DrawTooltip($"필살기: {skill.Name} {rank}단계 ({skill.Class.Name}, {Controls.UltimateKeyName})\n{skill.Description}\n"
                    + $"{SkillText.Numbers(skill, client.PowerOf(skill), client.Stats, client.SupportsOf(skill))}"
                    + (skill.Guard > 0 ? $"\n쓰는 동안 {skill.Guard:0.#}초 다치지 않는다" : ""), area);
            }
        }

        // The [A→B] button: which row is shown, and a tap or click flips it. Known to the playtests as "스킬 줄".
        static void DrawRow(Rect area)
        {
            Controls.Block(area);
            bool b = Controls.SkillRowB;
            if (Ui.Button(area, b ? "B\n→A" : "A\n→B", "스킬 줄")) Controls.FlipSkillRow();
            if (!Controls.UsingTouch && area.Contains(Event.current.mousePosition))
                DrawTooltip($"스킬 {(b ? "B" : "A")}줄을 보는 중. 눌러서(또는 마우스 휠) 바꾼다. {KeyBindings.Name(KeyAction.SkillRow)}를 누르는 동안은 B줄", area);
        }

        static Color ToColor(Rgba c) => new Color(c.R / 255f, c.G / 255f, c.B / 255f, c.A / 255f);

        // The art of the weapon in hand: its icon, shaded while it cools (each kind its own), a bar filling while a
        // greatsword gathers; pressed by V, a click or a tap (held to gather). Dim with none.
        static void DrawArt(WorldClient client, Rect area)
        {
            var art = client.Art;
            Controls.Block(area);
            Controls.ArtButton(area);
            Panel(area, Palette.Weapons);

            var previous = GUI.color;
            float left = client.ArtCooldownLeft;
            if (art != null)
            {
                GUI.color = left > 0 || client.IsDead ? new Color(1, 1, 1, 0.45f) : Color.white;
                Sprites.DrawInGui(IconArea(area), Sprites.ArtIcon(art.Kind));
            }
            else
            {
                GUI.color = new Color(1, 1, 1, 0.5f);
                GUI.Label(NameArea(area), "기술\n없음", _nameStyle);
            }
            GUI.color = previous;
            if (!Controls.UsingTouch) GUI.Label(KeyArea(area), Controls.ArtKeyName, _keyStyle);
            if (art != null) Shade(area, left, art.Cooldown);
            float charge = client.ArtCharge;
            if (charge > 0)
            {
                var bar = new Rect(area.x + Inner, area.yMax - Inner - 6, (area.width - Inner * 2) * charge, 5);
                Fill(bar, charge >= 1 ? new Color(1f, 0.95f, 0.55f) : new Color(1f, 0.75f, 0.3f));
            }

            if (!Controls.UsingTouch && area.Contains(Event.current.mousePosition))
            {
                var spare = client.SpareArt;
                string spareLine = spare == null ? "" : $"\n보조 무기: {spare.Name}" + (client.SpareArtCooldownLeft > 0 ? $" ({Mathf.CeilToInt(client.SpareArtCooldownLeft)}초 뒤)" : " (준비됨)");
                DrawTooltip(art == null
                    ? "무기 기술 없음\n곡괭이와 맨손에는 기술이 없다. 무기마다 고유 기술이 있다" + spareLine
                    : $"{art.Name} ({Controls.ArtKeyName})\n{art.Description}\n마나 없이 {art.Cooldown:0.#}초마다. 무기 종류마다 재사용 대기시간이 따로다"
                      + (art.Holds ? "\n누르고 있는 동안 모으고, 떼면 벤다" : "") + spareLine, area);
            }
        }

        // The weapon in hand, big, and the spare, small in the corner; tapped, clicked or its key (X) swaps them
        // (Docs/Weapons.md, 무기 두 벌). Dim without a spare.
        static void DrawWeapons(WorldClient client, Rect area)
        {
            var held = client.Equipment[ItemSlot.Weapon];
            var spare = client.Equipment.Spare;
            Controls.Block(area);
            Controls.SwapButton(area);
            Panel(area, Palette.Weapons);

            var previous = GUI.color;
            GUI.color = spare != null || held == null ? Color.white : new Color(1, 1, 1, 0.6f);
            float big = area.width - Inner * 2 - 10;
            if (held != null) Sprites.DrawInGui(new Rect(area.x + Inner + 1, area.y + Inner + 1, big, big), Sprites.Icon(held.Base));
            float small = area.width * 0.42f;
            var corner = new Rect(area.xMax - Inner - small, area.yMax - Inner - small, small, small);
            Fill(corner, new Color(0, 0, 0, 0.45f));
            if (spare != null) Sprites.DrawInGui(corner, Sprites.Icon(spare.Base));
            GUI.color = previous;
            if (client.Magazine > 0) DrawRounds(client, new Rect(area.x + Inner + 1, area.yMax - Inner - 9, area.width - Inner * 2 - small - 3, 8));
            if (!Controls.UsingTouch) GUI.Label(KeyArea(area), Controls.SwapKeyName, _keyStyle);

            if (!Controls.UsingTouch && area.Contains(Event.current.mousePosition))
            {
                string Line(string label, Item item) => item == null ? $"{label}: 없음" : $"{label}: {ItemText.Name(item)} ({item.Base.Kind.Name})";
                DrawTooltip($"무기 바꾸기 ({Controls.SwapKeyName})\n{Line("손", held)}\n{Line("보조", spare)}\n"
                    + (client.Magazine > 0 ? $"탄 {client.LoadedRounds}/{client.Magazine}, 다 쏘거나 {client.Stats.ReloadSeconds:0.#}초 쉬면 다시 찬다\n" : "")
                    + "클래스 스킬은 손에 든 것과 상관없이 그 클래스 무기의 힘을 받는다. 보조 무기는 가방에서 [보조로]", area);
            }
        }

        static readonly Color RoundIn = new Color(1f, 0.82f, 0.36f), RoundOut = new Color(0.3f, 0.3f, 0.36f), Loading = new Color(1f, 0.62f, 0.26f);

        // The rounds of a weapon with a magazine (weapon_kinds.csv magazine): one mark each, bright while it is in; empty, a bar
        // that fills as it is loaded. Here in the weapon's slot, and at the hero's feet (WorldView.DrawMagazine).
        internal static void DrawRounds(WorldClient client, Rect area)
        {
            Fill(area, new Color(0, 0, 0, 0.6f));
            int loaded = client.LoadedRounds;
            var inside = new Rect(area.x + 1, area.y + 1, area.width - 2, area.height - 2);
            if (loaded == 0)
            {
                Fill(new Rect(inside.x, inside.y, inside.width * client.ReloadShare, inside.height), Loading);
                return;
            }
            float step = inside.width / client.Magazine;
            for (int i = 0; i < client.Magazine; i++) Fill(new Rect(inside.x + i * step + 0.5f, inside.y, step - 1, inside.height), i < loaded ? RoundIn : RoundOut);
        }

        static readonly Color RollIn = new Color(0.62f, 0.95f, 1f), RollFilling = new Color(0.33f, 0.55f, 0.66f);

        // The dodge roll: its picture over three marks, one for each roll that can be stored (World.MostRolls), bright
        // when it is ready and filling from the left while it comes back. The picture is dim and the slot shaded only
        // with none left. Tapped or clicked through Controls, like the potion, so it works while both sticks are held.
        static void DrawRoll(WorldClient client, Rect area)
        {
            Controls.Block(area);
            Controls.RollButton(area);
            Panel(area, Palette.Roll);

            var previous = GUI.color;
            var charges = client.RollCharges;
            GUI.color = charges.Ready > 0 && !client.IsDead ? Color.white : new Color(1, 1, 1, 0.45f);
            float icon = SkillArt.Size * 2;
            Sprites.DrawInGui(new Rect(area.center.x - icon / 2, area.y + Inner + (area.height - Inner * 2 - 6 - icon) / 2, icon, icon), Sprites.RollIcon);
            GUI.color = previous;
            if (!Controls.UsingTouch)
            {
                // A long name (LShift) would cover this small slot's picture: it stands on top of the slot instead, where
                // the taller slots beside it leave room.
                string key = Controls.RollKeyName;
                GUI.Label(key.Length > 2 ? new Rect(area.x, area.y - 17, area.width, 18) : KeyArea(area), key, _keyStyle);
            }
            if (charges.Ready == 0) Fill(new Rect(area.x, area.y, area.width, area.height * (1 - charges.Pip(0))), new Color(0, 0, 0, 0.5f));
            DrawRolls(charges, new Rect(area.x + Inner + 1, area.yMax - Inner - 8, area.width - Inner * 2 - 2, 7));

            if (!Controls.UsingTouch && area.Contains(Event.current.mousePosition))
            {
                DrawTooltip($"구르기 ({Controls.RollKeyName})\n움직이는 쪽으로 {World.RollDistance:0.#}칸을 구른다. 구르는 앞 {World.DodgeSeconds:0.#}초 동안은 공격이 지나간다.\n{World.MostRolls}번까지 모아 두고, 하나에 {World.RollChargeSeconds:0.#}초씩 차례로 찬다 (지금 {charges.Ready}/{World.MostRolls})", area);
            }
        }

        static void DrawRolls(RollCharges charges, Rect area)
        {
            Fill(area, new Color(0, 0, 0, 0.7f));
            // Whole points, two between the marks: at fractions of a point some gaps were drawn over.
            const float gap = 2;
            float step = (area.width - 2 + gap) / World.MostRolls;
            for (int i = 0; i < World.MostRolls; i++)
            {
                float from = Mathf.Round(area.x + 1 + i * step);
                var mark = new Rect(from, area.y + 1, Mathf.Round(area.x + 1 + (i + 1) * step - gap) - from, area.height - 2);
                float full = charges.Pip(i);
                Fill(mark, RoundOut);
                if (full > 0) Fill(new Rect(mark.x, mark.y, mark.width * full, mark.height), full >= 1 ? RollIn : RollFilling);
            }
        }

        // The first consumable in the bag and how many there are; dim when there is none or it is still waiting.
        static void DrawPotion(WorldClient client, Rect area)
        {
            if (Controls.UsingTouch)
            {
                Controls.Block(area);
                Controls.PotionButton(area);
            }
            var potion = client.QuickConsumable;
            int count = potion != null ? client.Bag.CountOf(potion) : 0;
            float wait = client.ConsumableCooldownLeft;
            Panel(area, Palette.Potion);

            var previous = GUI.color;
            GUI.color = count == 0 || wait > 0 || client.IsDead ? new Color(1, 1, 1, 0.45f) : Color.white;
            if (potion != null)
            {
                Sprites.DrawInGui(new Rect(area.center.x - IconSize / 2, area.y + Inner + 6, IconSize, IconSize), Sprites.Icon(potion));
                GUI.Label(new Rect(area.x + 3, area.y + Inner + 32, area.width - 6, 18), $"×{count}", _nameStyle);
            }
            else
            {
                GUI.Label(NameArea(area), "물약\n×0", _nameStyle);
            }
            GUI.color = previous;
            if (!Controls.UsingTouch) GUI.Label(KeyArea(area), Controls.PotionKeyName, _keyStyle);
            Shade(area, wait, potion?.Cooldown ?? wait);

            if (!Controls.UsingTouch && area.Contains(Event.current.mousePosition))
            {
                DrawTooltip(potion != null ? $"{potion.Name} ×{count}\n{potion.Description}" : "물약이 없다. 몬스터와 보스가 드롭한다", area);
            }
        }

        // The icon fills the slot inside its frame, above the colour stripe.
        static Rect IconArea(Rect slot)
        {
            float size = Mathf.Floor((slot.height - Inner * 2 - 8) / SkillArt.Size) * SkillArt.Size;
            size = Mathf.Max(SkillArt.Size * 2, size);
            return new Rect(slot.center.x - size / 2, slot.y + Inner + (slot.height - Inner * 2 - 6 - size) / 2, size, size);
        }

        // A rank past the first as Roman numerals, small in the top right corner.
        public static string RankMark(int rank) => rank switch { 2 => "II", 3 => "III", 4 => "IV", 5 => "V", 6 => "VI", 7 => "VII", 8 => "VIII", _ => "I" };

        // The key letter in the top left corner, inside the frame so its bevel does not hide the letter's top.
        static Rect KeyArea(Rect slot) => new Rect(slot.x + Inner + 2, slot.y + Inner, 24, 20);

        // The name, under the key letter and above the stripe.
        static Rect NameArea(Rect slot) => new Rect(slot.x + 3, slot.y + Inner + 10, slot.width - 6, slot.height - Inner * 2 - 16);

        // Darkens the share of the slot still cooling down and shows the seconds left.
        static void Shade(Rect area, float left, float total)
        {
            if (left <= 0) return;
            float share = Mathf.Clamp01(left / Mathf.Max(0.01f, total));
            Fill(new Rect(area.x, area.y, area.width, area.height * share), new Color(0, 0, 0, 0.5f));
            GUI.Label(area, left >= 1 ? Mathf.CeilToInt(left).ToString() : left.ToString("0.0"), _timeStyle);
        }

        // Above the hovered slot, kept on the screen.
        static void DrawTooltip(string text, Rect slot)
        {
            // A card drawn last (Ui.LateCard), over everything: drawn here the quick slots, drawn after the skills, hid
            // the roll's description (Docs/UiRework.md 2절, pc-boss-bar).
            var size = Ui.CardSize(text, TooltipWidth, out string wrapped);
            float x = Mathf.Clamp(slot.center.x - size.x / 2, 10, Ui.Width - size.x - 10);
            float y = Mathf.Max(10, slot.y - size.y - 8);
            Ui.LateCard(new Rect(x, y, size.x, size.y), wrapped);
        }

        // The slot's panel with a stripe of its colour along the bottom, inside the frame.
        static void Panel(Rect area, Color color)
        {
            UiSkin.Panel(area);
            Fill(new Rect(area.x + Inner, area.yMax - Inner - 4, area.width - Inner * 2, 4), color);
        }

        static void Fill(Rect area, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        static void Outline(Rect area, Color color, float width)
        {
            Fill(new Rect(area.x, area.y, area.width, width), color);
            Fill(new Rect(area.x, area.yMax - width, area.width, width), color);
            Fill(new Rect(area.x, area.y, width, area.height), color);
            Fill(new Rect(area.xMax - width, area.y, width, area.height), color);
        }
    }
}
