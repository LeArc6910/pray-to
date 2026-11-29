using System.Collections.Generic;
using UnityEngine;

namespace Game.Client
{
    // The painted talk portraits (Docs/NpcPortraits.md, the person's choice on 2026-11-29): a picture for each person of
    // PortraitArt.People and each Expression, made with the local AI tools (DevTools/ArtImport/LocalAi) and kept in
    // Resources/Portraits as "<id>_<expression>.png", each the shape of PortraitArt's canvas (Width by Height) at
    // Scale times its size, the background cleared. Someone without a picture keeps PortraitArt's drawing.
    static class PortraitPictures
    {
        public const string Folder = "Portraits";

        // How many times PortraitArt's canvas a picture is across and down (252 by 312): a PC's talk box at 3 points
        // a pixel on a screen of two device pixels a point shows it a pixel for a pixel.
        public const int Scale = 6;

        static readonly Dictionary<(string, Expression), Texture2D> Loaded = new Dictionary<(string, Expression), Texture2D>();

        public static string PathOf(string personId, Expression expression) =>
            $"{Folder}/{personId}_{expression.ToString().ToLowerInvariant()}";

        // The picture of a person with a face, or null when there is none (an id not painted, a sheet's new person).
        public static Texture2D Of(string personId, Expression expression)
        {
            if (string.IsNullOrEmpty(personId)) return null;
            var key = (personId, expression);
            if (!Loaded.TryGetValue(key, out var picture))
            {
                picture = Resources.Load<Texture2D>(PathOf(personId, expression));
                // A missing face borrows the plain one, so one lost file never brings back the drawn portrait mid-talk.
                if (picture == null && expression != Expression.Neutral) picture = Of(personId, Expression.Neutral);
                if (picture != null) picture.wrapMode = TextureWrapMode.Clamp;
                Loaded[key] = picture;
            }
            return picture;
        }
    }
}
