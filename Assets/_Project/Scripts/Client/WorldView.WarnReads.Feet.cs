using Game.Core;
using UnityEngine;

namespace Game.Client
{
    // ---- What the mad general's, the black knight's, the shrine samurai's, the kingdom colossus's, the hero Kyle's and the
    // plague marshal's screens have besides the order of their
    // warnings (WorldView.WarnReads.cs): a ring at one's own feet over every effect, and small pieces of a blow thinner over it
    // (the external review, Docs/EffectReview). How each fills its warnings is in its own file (GeneralFill, KnightFill,
    // SamuraiFill in WorldView.ShrineSamurai.Signs.cs, ColossusFill, KyleFill and PlagueFill in the .Reads.cs of each). ----
    sealed partial class WorldView
    {
        SpriteRenderer _readsFoot;
        float _readsFootShown;

        bool ReadsFeet => _bossInView != null && (_bossInView.Id == GeneralId || _bossInView.Id == KnightId || _bossInView.Id == SamuraiId
            || _bossInView.Id == ColossusId || _bossInView.Id == KyleId || _bossInView.Id == MarshalId);

        // While the boss is out of sight himself nothing of him is laid over the red.
        bool BossHides => _readsBoss?.Shape == null || !_readsBoss.Shape.enabled || _readsBoss.Shape.color.a < 0.5f;

        // The same men march in most of his orders, so what lies on the floor under them is each order's own.
        WarnFill GeneralFill(HazardState hazard, string attack, string beat)
        {
            bool line = hazard.Shape == HazardShape.Line, round = hazard.Shape == HazardShape.Circle;
            string kind = beat.TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9');
            if (line)
                switch (attack)
                {
                    case "cleave": return WarnFill.GeneralCrack;
                    case "dark_cross": return kind == "trap" ? WarnFill.GeneralTrap : WarnFill.GeneralPike;
                    case "ember_spiral": return WarnFill.GeneralBend;
                    case "ember_wake": return WarnFill.GeneralWake;
                    case "flame_ring": return WarnFill.GeneralRally;
                    case "ghost_cavalry": return kind == "ride" || kind == "back" ? WarnFill.GeneralMist : WarnFill.GeneralLane;
                    case "marked_volley": return WarnFill.GeneralQuarrel;
                    case "meteors": return WarnFill.GeneralFalling;
                    case "war_charge": return kind == "lance" ? WarnFill.GeneralHooves : WarnFill.GeneralTeeth;
                }
            if (round)
                switch (attack)
                {
                    case "hellfire": return kind == "volley" ? WarnFill.GeneralArrow : WarnFill.GeneralHeart;
                    case "flame_ring": return WarnFill.GeneralBanner;
                    case "marked_volley": return WarnFill.GeneralAimed;
                    case "meteors": return WarnFill.GeneralSpark;
                }
            return WarnFill.General;
        }

        WarnFill KnightFill(HazardState hazard, string attack, string beat) => KnightArt.FillOf(attack, beat, hazard.Shape == HazardShape.Line);

        void KeepFeetOver()
        {
            bool on = false;
            if (ReadsFeet && _self != null && _self.Root != null && _self.Shape.enabled)
                foreach (var read in _reads.Values) on |= read.Seen;
            _readsFootShown = Mathf.MoveTowards(_readsFootShown, on ? 1 : 0, Time.deltaTime * (on ? 6 : 1.2f));
            if (_readsFoot == null)
            {
                if (_readsFootShown <= 0) return;
                _readsFoot = Renderer(_root.transform, "Own feet over warnings", Sprites.Centered("fx/great/foot", GreatMarkArt.Foot), Color.white);
                _readsFoot.sortingOrder = ReadsBodyOrder - 1;
            }
            _readsFoot.enabled = _readsFootShown > 0 && _self != null && _self.Root != null;
            if (!_readsFoot.enabled) return;
            var at = _self.Position;
            _readsFoot.transform.localPosition = new Vector3(at.x, at.y - _self.Feet + 0.12f, 0);
            _readsFoot.color = new Color(1, 1, 1, 0.8f * _readsFootShown);
        }
    }
}
