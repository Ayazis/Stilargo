using System;
using NUnit.Framework;
using Stilargo.Core.Hud;

namespace Stilargo.Tests.EditMode.Hud
{
    public sealed class TextMemoTests
    {
        private int _formatCount;
        private TextMemo<(int Living, int Max)> _memo;

        [SetUp]
        public void SetUp()
        {
            _formatCount = 0;
            _memo = new TextMemo<(int Living, int Max)>(key =>
            {
                _formatCount++;
                return $"{key.Living} / {key.Max}";
            });
        }

        [Test]
        public void For_FormatsTheValues()
        {
            Assert.AreEqual("3 / 8", _memo.For((3, 8)));
        }

        [Test]
        public void For_SameValues_ReturnsTheSameTextWithoutFormattingAgain()
        {
            string first = _memo.For((3, 8));

            string second = _memo.For((3, 8));

            Assert.AreSame(first, second);
            Assert.AreEqual(1, _formatCount);
        }

        [Test]
        public void For_ChangedValues_FormatsAgain()
        {
            _memo.For((3, 8));

            Assert.AreEqual("4 / 8", _memo.For((4, 8)));
            Assert.AreEqual(2, _formatCount);
        }

        [Test]
        public void For_DefaultValuesFirst_StillFormats()
        {
            Assert.AreEqual("0 / 0", _memo.For((0, 0)));
        }

        [Test]
        public void Constructor_RejectsNullFormat()
        {
            Assert.Throws<ArgumentNullException>(() => new TextMemo<int>(null));
        }
    }
}
