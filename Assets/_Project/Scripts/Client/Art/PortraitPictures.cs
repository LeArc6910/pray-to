using System.Collections.Generic;
using UnityEngine;

namespace Game.Client
{
    // The painted talk portraits (Docs/NpcPortraits.md, the person's choice on 2026-11-29): pictures of each person of
    // PortraitArt.People with the faces their lines need, made with the local AI tools (DevTools/ArtImport/LocalAi) and
    // kept in Resources/Portraits as "<id>_<expression>.png", each the shape of PortraitArt's canvas (Width by Height) at
    // Scale times its size, the background cleared. A face someone is not painted with is the nearest they have (Nearest).
    // Someone without a picture keeps PortraitArt's drawing.
    static class PortraitPictures
    {
        public const string Folder = "Portraits";

        // How many times PortraitArt's canvas a picture is across and down (252 by 312): a PC's talk box at 3 points
        // a pixel on a screen of two device pixels a point shows it a pixel for a pixel.
        public const int Scale = 6;

        static readonly Dictionary<(string, Expression), Texture2D> Loaded = new Dictionary<(string, Expression), Texture2D>();

        public static string PathOf(string personId, Expression expression) =>
            $"{Folder}/{personId}_{expression.ToString().ToLowerInvariant()}";

        // What stands in for a face someone is not painted with, the first they have; the plain one after these.
        static Expression[] Nearest(Expression face) => face switch
        {
            Expression.Happy or Expression.Proud => new[] { Expression.Smile },
            Expression.Playful => new[] { Expression.Happy, Expression.Smile },
            Expression.Angry => new[] { Expression.Resolute },
            Expression.Resolute => new[] { Expression.Angry },
            Expression.Tears => new[] { Expression.Sad, Expression.Pity },
            Expression.Sad => new[] { Expression.Pity, Expression.Wistful },
            Expression.Pity => new[] { Expression.Wistful, Expression.Nostalgic },
            Expression.Wistful or Expression.Thinking => new[] { Expression.Nostalgic },
            Expression.Nostalgic => new[] { Expression.Thinking },
            Expression.Awkward => new[] { Expression.Pity },
            Expression.Anxious => new[] { Expression.Surprised },
            _ => System.Array.Empty<Expression>(),
        };

        // Whose pictures someone shows. Lu grown up again (the ending that makes her king: characters.csv gives "lu" the
        // look "king") is Lucien, not the child.
        public static string PersonOf(string personId, string look) => personId == "lu" && look == "king" ? "lucien" : personId;

        // The picture of a person with a face, or null when there is none (an id not painted, a sheet's new person).
        public static Texture2D Of(string personId, Expression expression)
        {
            if (string.IsNullOrEmpty(personId)) return null;
            var key = (personId, expression);
            if (!Loaded.TryGetValue(key, out var picture))
            {
                picture = Resources.Load<Texture2D>(PathOf(personId, expression));
                foreach (var near in Nearest(expression))
                {
                    if (picture == null) picture = Resources.Load<Texture2D>(PathOf(personId, near));
                }
                // Then the plain one, so a missing face never brings back the drawn portrait mid-talk.
                if (picture == null && expression != Expression.Neutral) picture = Of(personId, Expression.Neutral);
                if (picture != null) picture.wrapMode = TextureWrapMode.Clamp;
                Loaded[key] = picture;
            }
            return picture;
        }
    }
}
