using Chatan.UI;
using NUnit.Framework;
using UnityEngine;

namespace Chatan.Tests
{
    /// <summary>Tests for <see cref="ChatText"/>.</summary>
    public class ChatTextTests
    {
        [TestCase("¡Qué oferta! 🌾⛏️", "¡Qué oferta!")]
        [TestCase("¿2 trigos por 1 mineral? No, señor…", "¿2 trigos por 1 mineral? No, señor...")]
        [TestCase(null, "")]
        public void Printable_OnlyRemovesEmojis(string text, string expected) =>
            Assert.AreEqual(expected, ChatText.Printable(text));

        [Test]
        public void ReadableOn_ContrastsWithTheBubble()
        {
            Assert.AreEqual(Color.black, ChatText.ReadableOn(new Color(0.9f, 0.9f, 0.9f)));
            Assert.AreEqual(Color.white, ChatText.ReadableOn(new Color(0.2f, 0.4f, 0.9f)));
        }
    }
}
