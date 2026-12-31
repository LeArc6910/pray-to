using System;
using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // A shifted druid on screen (Docs/PlayerMotion.md 2 "변신한 몸"): the beast's body does what the person's would have,
    // its blows, skills, flinches and rolls (DruidFormArt.Moves), and the shift itself is handed over from the one body to
    // the other. The host changes the form within a tick; only the picture takes its time, and a blow never waits for it.
    sealed partial class WorldView
    {
        sealed class BeastBody
        {
            // The form drawn, the one it is going over to and for how long already (below nought: it is not).
            public int Shown, Next;
            public float Turning = -1;
            // Since a shift was last used: the event may come a frame or more before the form does.
            public float SinceShift = 100;
            public DruidFormArt.Move Move;
            public float Time;
            // A blow or a skill of a form not on screen yet.
            public DruidFormArt.Move Asked;
            public bool Fresh = true;
        }

        // How long after a shift is used the person is still seen, going down into the leaves: until the husk hides them
        // (SkillFx's DruidHusk), so that the beast's own way out of it falls in with the effect's beats.
        static float ShiftSeconds(int form) => form == DruidForms.Treant ? 0.2f : form == DruidForms.Dragon ? 0.28f : 0.13f;

        // How far into a motion its paws hold the ground before they may walk under it.
        static float PlantedFor(int form, DruidFormArt.Move move) => move switch
        {
            DruidFormArt.Move.Open => form == DruidForms.Wolf ? 0.15f : form == DruidForms.Bear ? 0.31f : 0.26f,
            DruidFormArt.Move.Claw => 0.12f,
            DruidFormArt.Move.Hunt => 0.12f,
            DruidFormArt.Move.Howl => 0.15f,
            DruidFormArt.Move.Hide => 0,
            DruidFormArt.Move.Hurt => 0,
            _ => DruidFormArt.BlowOf(form, move) + PlantSeconds,
        };

        // A basic attack's step or a skill, used in a form.
        static void BeastBlow(Body body, int step) => BeastStart(body, (DruidFormArt.Move)((int)DruidFormArt.Move.Blow1 + step));

        static void BeastSkill(Body body, SkillDefinition skill)
        {
            if (skill.Class?.Id != "druid") return;
            // The host's form may not be here yet: the skill says which it is.
            if (skill.Form > 0 && DruidFormArt.MoveOf(skill.Form, skill.Id) is var move && move != DruidFormArt.Move.Rest)
            {
                BeastStart(body, move);
                return;
            }
            if (skill.Rule == SkillRuleNames.WolfForm || skill.Rule == SkillRuleNames.BearForm || skill.IsUltimate) (body.Beast ??= new BeastBody()).SinceShift = 0;
        }

        static void BeastStart(Body body, DruidFormArt.Move move)
        {
            if (body.Kind != BodyKind.Player || body.Form == 0) return;
            (body.Beast ??= new BeastBody()).Asked = move;
        }

        // Keeps which body is on screen and what it does; true while it is the beast's.
        static bool BeastSettle(Body body, float deltaTime, bool dead)
        {
            int form = !dead && DruidFormArt.Has(body.Form) ? body.Form : 0;
            var beast = body.Beast;
            if (beast == null)
            {
                if (form == 0) return false;
                beast = body.Beast = new BeastBody();
            }
            beast.SinceShift += deltaTime;
            beast.Time += deltaTime;
            // Someone first seen in a form is simply in it; the fallen are a person at once.
            if (beast.Fresh && body.Frame == -1 || dead)
            {
                beast.Shown = form;
                beast.Turning = -1;
                BeastGo(beast, DruidFormArt.Move.Rest);
            }
            beast.Fresh = false;
            if (form == beast.Shown) beast.Turning = -1;
            else
            {
                if (beast.Turning < 0 || beast.Next != form)
                {
                    beast.Turning = beast.Shown == 0 && beast.SinceShift < 0.4f ? beast.SinceShift : 0;
                    beast.Next = form;
                    if (beast.Shown != 0) BeastGo(beast, DruidFormArt.Move.Close);
                }
                else beast.Turning += deltaTime;
                bool hurried = form != 0 && beast.Asked != DruidFormArt.Move.Rest;
                if (hurried || beast.Turning >= (beast.Shown != 0 ? DruidFormArt.SecondsOf(beast.Shown, DruidFormArt.Move.Close) : ShiftSeconds(form)))
                {
                    int left = beast.Shown;
                    beast.Shown = form;
                    beast.Turning = -1;
                    if (form != 0) BeastGo(beast, DruidFormArt.Move.Open);
                    // Up again from where the beast lay.
                    else StartOwn(body, HeroArt.OwnMove("druid", left == DruidForms.Wolf || left == DruidForms.Dragon ? "wolf_form" : "bear_form", body.Gear.Style));
                }
            }
            if (beast.Shown == 0)
            {
                beast.Asked = DruidFormArt.Move.Rest;
                // Going down: into the husk by the way they come up from it, backwards, and held on all fours.
                if (beast.Turning >= 0 && beast.Next is DruidForms.Wolf or DruidForms.Bear && beast.Turning >= 0 && body.Motion == Motion.Own && body.MotionTime > 0)
                    body.MotionTime = body.MotionLength - Mathf.Max(0, 0.1f - beast.Turning * 1.4f);
                return false;
            }
            if (beast.Asked != DruidFormArt.Move.Rest && beast.Turning < 0) BeastGo(beast, beast.Asked);
            beast.Asked = DruidFormArt.Move.Rest;
            return true;
        }

        static void BeastGo(BeastBody beast, DruidFormArt.Move move)
        {
            beast.Move = move;
            beast.Time = 0;
        }

        void ShowBeast(Body body, Look look, bool left, bool moving)
        {
            var beast = body.Beast;
            int form = beast.Shown;
            var move = beast.Move;
            float elapsed = beast.Time;
            if (move != DruidFormArt.Move.Close && body.Motion == Motion.Roll && body.MotionTime > 0)
            {
                move = DruidFormArt.Move.Roll;
                elapsed = body.MotionLength - body.MotionTime;
                BeastGo(beast, DruidFormArt.Move.Rest);
            }
            else if (move != DruidFormArt.Move.Rest && move != DruidFormArt.Move.Close && elapsed >= DruidFormArt.SecondsOf(form, move))
            {
                BeastGo(beast, move = DruidFormArt.Move.Rest);
                elapsed = 0;
            }
            // A flinch shows on a body that is doing nothing else: a blow under way is not broken off by one.
            if (move == DruidFormArt.Move.Rest && body.HurtTime > 0)
            {
                move = DruidFormArt.Move.Hurt;
                elapsed = HurtSeconds - body.HurtTime;
            }
            int walk = -1, settled = 0;
            if (moving && move != DruidFormArt.Move.Roll && move != DruidFormArt.Move.Close)
            {
                int step = DruidFormArt.FrameAt(form, DruidFormArt.Move.Walk, body.Walked);
                float planted = move == DruidFormArt.Move.Rest ? 0 : PlantedFor(form, move);
                if (move == DruidFormArt.Move.Rest)
                {
                    move = DruidFormArt.Move.Walk;
                    elapsed = body.Walked;
                    beast.Time = 0;
                }
                else if (elapsed > planted)
                {
                    walk = step;
                    // A plain blow goes over into the walk as a whole; the rest is done to its end over walking paws.
                    if (move <= DruidFormArt.Move.Blow3 || move == DruidFormArt.Move.Maul)
                    {
                        settled = 1 + (int)((elapsed - planted) / HeroArt.SettleSeconds);
                        if (settled > DruidFormArt.SettleSteps)
                        {
                            BeastGo(beast, DruidFormArt.Move.Rest);
                            move = DruidFormArt.Move.Walk;
                            elapsed = body.Walked;
                            walk = -1;
                            settled = 0;
                        }
                    }
                }
            }
            int frame = DruidFormArt.FrameAt(form, move, elapsed);
            int code = -2 - (((((((form * 16 + (int)move) * 64 + frame) * 16 + walk + 1) * 4 + settled) * 8 + (int)look) * 2) + (left ? 1 : 0));
            if (code == body.Frame) return;
            body.Frame = code;
            string key = $"beast/{form}/{look}/{move}/{frame}" + (walk < 0 ? "" : $"/{walk}/{settled}");
            Func<PixelImage> draw = () => DruidFormArt.Picture(form, look, move, frame, walk, settled);
            body.Shape.sprite = Sprites.Anchored(key, draw, DruidFormArt.MoveFeetX, DruidFormArt.MoveFeetY);
            body.White = () => Sprites.Anchored(key + "/white", () => draw().Silhouette(), DruidFormArt.MoveFeetX, DruidFormArt.MoveFeetY);
            body.Edge = () => Sprites.Anchored(key + "/edge", () => draw().Rim(RimColor), DruidFormArt.MoveFeetX + 1, DruidFormArt.MoveFeetY + 1);
            body.Shape.flipX = left;
            body.Glow.flipX = left;
            body.Top = -body.Feet + DruidFormArt.Tall(form) / (float)Sprites.PixelsPerUnit;
        }
    }
}
