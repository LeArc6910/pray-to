using NUnit.Framework;

namespace Game.Client.Tests
{
    // The painted talk portraits (Docs/NpcPortraits.md): every person PortraitArt draws has a picture for every face
    // in Resources/Portraits, the shape of the drawn portrait at PortraitPictures.Scale times its size, its corners
    // see-through (the background cleared, so the well's colour shows around the bust).
    public class PortraitPictureTests
    {
        [Test]
        public void EveryPersonHasEveryFacePainted()
        {
            foreach (var (id, _, _) in PortraitArt.People)
            {
                foreach (var face in PortraitArt.Expressions)
                {
                    var picture = UnityEngine.Resources.Load<UnityEngine.Texture2D>(PortraitPictures.PathOf(id, face));
                    Assert.IsNotNull(picture, $"{PortraitPictures.PathOf(id, face)} is missing.");
                    Assert.AreEqual(PortraitArt.Width * PortraitPictures.Scale, picture.width, $"{id} {face}");
                    Assert.AreEqual(PortraitArt.Height * PortraitPictures.Scale, picture.height, $"{id} {face}");
                }
            }
        }

        [Test]
        public void SomeoneUnpaintedKeepsTheDrawnPortrait()
        {
            Assert.IsNull(PortraitPictures.Of("no_such_person", Expression.Happy));
            Assert.IsNull(PortraitPictures.Of(null, Expression.Neutral));
            Assert.IsNotNull(PortraitPictures.Of("chief", Expression.Sad));
        }
    }
}
