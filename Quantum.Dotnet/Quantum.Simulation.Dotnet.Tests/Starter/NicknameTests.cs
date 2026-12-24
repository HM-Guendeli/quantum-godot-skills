namespace Quantum.Starter.Tests {
  using NUnit.Framework;
  using Assert = NUnit.Framework.Assert;

  /// <summary>
  /// Every nickname shown is cut to <see cref="RuntimePlayer.MaxNicknameLength"/> code points by
  /// <see cref="RuntimePlayer.CutNickname"/>: the local one, as the game menu's field takes it, and the other players',
  /// which they write themselves.
  /// </summary>
  public class NicknameTests {
    const string Emoji = "\U0001F600"; // one code point, two UTF-16 chars

    [Test]
    public void TheLimit_IsTheGameMenusTwentyCharacters() {
      Assert.That(RuntimePlayer.MaxNicknameLength, Is.EqualTo(20));
    }

    [Test]
    public void AnOverlongNickname_IsCutToTheLimit() {
      Assert.That(RuntimePlayer.CutNickname(new string('x', 10_000)), Is.EqualTo(new string('x', 20)));
    }

    [TestCase("Player12345")]
    [TestCase("abcdefghijklmnopqrst")]
    public void ANicknameWithinTheLimit_IsKept(string nickname) {
      Assert.That(RuntimePlayer.CutNickname(nickname), Is.EqualTo(nickname));
    }

    [Test]
    public void NoNickname_IsEmpty() {
      Assert.That(RuntimePlayer.CutNickname(null), Is.Empty);
    }

    [Test]
    public void TheLimit_CountsCodePoints_AsGodotsLineEditDoes() {
      Assert.That(RuntimePlayer.CutNickname(Repeat(Emoji, 25)), Is.EqualTo(Repeat(Emoji, 20)));
      Assert.That(RuntimePlayer.CutNickname(new string('x', 19) + Emoji + "x"), Is.EqualTo(new string('x', 19) + Emoji), "not split");
    }

    [Test]
    public void CombiningMarks_CountAsCodePoints() {
      Assert.That(RuntimePlayer.CutNickname("e" + Repeat("\u0301", 1000)), Is.EqualTo("e" + Repeat("\u0301", 19)));
    }

    [Test]
    public void ALoneSurrogate_IsReplaced() {
      Assert.That(RuntimePlayer.CutNickname("a\uD83Db"), Is.EqualTo("a\uFFFDb"));
    }

    static string Repeat(string text, int count) {
      return string.Concat(System.Linq.Enumerable.Repeat(text, count));
    }
  }
}
