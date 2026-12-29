using System;
using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEngine;

namespace Game.Client.Tests
{
    // The painted talk portraits (Docs/NpcPortraits.md): every person PortraitArt draws has pictures in Resources/Portraits,
    // the shape of the drawn portrait at PortraitPictures.Scale times its size, and shows one of their own for any face.
    public class PortraitPictureTests
    {
        static readonly Expression[] Every = (Expression[])Enum.GetValues(typeof(Expression));

        // The people of the story, whose lines say how they feel.
        static readonly string[] Telling =
        {
            "hero", "queen", "captain", "demon_elder", "demon_watch", "chief", "temple_keeper", "harbor_master", "foreman", "lu", "mina", "fisher_ida", "miner",
        };

        static Texture2D Own(string id, Expression face) => Resources.Load<Texture2D>(PortraitPictures.PathOf(id, face));

        [Test]
        public void EveryPersonIsPaintedAndShowsTheirOwnPictureForAnyFace()
        {
            foreach (string id in PortraitArt.People.Select(p => p.Id).Append("lucien"))
            {
                Assert.IsNotNull(Own(id, Expression.Neutral), $"{id} has no plain face.");
                var own = Every.Select(f => Own(id, f)).Where(p => p != null).ToList();
                foreach (var picture in own)
                {
                    Assert.AreEqual(PortraitArt.Width * PortraitPictures.Scale, picture.width, picture.name);
                    Assert.AreEqual(PortraitArt.Height * PortraitPictures.Scale, picture.height, picture.name);
                }
                foreach (var face in Every) CollectionAssert.Contains(own, PortraitPictures.Of(id, face), $"{id} {face}");
            }
        }

        [Test]
        public void ThePeopleOfTheStoryHaveTheCalmFaces()
        {
            var calm = new[] { Expression.Smile, Expression.Nostalgic, Expression.Surprised, Expression.Pity, Expression.Wistful, Expression.Sad, Expression.Angry };
            foreach (string id in Telling)
            {
                foreach (var face in calm) Assert.IsNotNull(Own(id, face), $"{PortraitPictures.PathOf(id, face)} is missing.");
            }
        }

        [Test]
        public void AFaceNotPaintedIsTheNearestOne()
        {
            Assert.AreSame(Own("queen", Expression.Smile), PortraitPictures.Of("queen", Expression.Happy), "a broad laugh is for the lively ones");
            Assert.AreSame(Own("hero", Expression.Sad), PortraitPictures.Of("hero", Expression.Tears));
            Assert.AreSame(Own("merchant", Expression.Neutral), PortraitPictures.Of("merchant", Expression.Smile));
        }

        // The mood a line opens with is the face's number.
        [Test]
        public void TheMoodsAreTheFaces()
        {
            Assert.AreEqual(Every.Length, StoryMood.Names.Length);
            Assert.AreEqual((int)Expression.Tears, Array.IndexOf(StoryMood.Names, "눈물"));
            Assert.AreEqual((int)Expression.Pity, Array.IndexOf(StoryMood.Names, "안타까움"));
        }

        [Test]
        public void LuGrownUpIsLucien()
        {
            Assert.AreEqual("lucien", PortraitPictures.PersonOf("lu", "king"));
            Assert.AreEqual("lu", PortraitPictures.PersonOf("lu", "girl"));
            Assert.AreEqual("hero", PortraitPictures.PersonOf("hero", "hero"));
        }

        [Test]
        public void SomeoneUnpaintedKeepsTheDrawnPortrait()
        {
            Assert.IsNull(PortraitPictures.Of("no_such_person", Expression.Happy));
            Assert.IsNull(PortraitPictures.Of(null, Expression.Neutral));
        }
    }
}
