namespace Quantum {
  using System;
  using System.Text;

  /// <summary>The nickname rule both games share: every nickname shown is cut to <see cref="MaxNicknameLength"/>.</summary>
  public partial class RuntimePlayer {
    /// <summary>
    /// The longest nickname shown, in characters (Unicode code points, as Godot's <c>LineEdit.MaxLength</c> counts them).
    /// </summary>
    public const int MaxNicknameLength = 20;

    /// <summary>
    /// <paramref name="nickname"/> as it is shown: its first <see cref="MaxNicknameLength"/> code points, an invalid
    /// UTF-16 sequence replaced by U+FFFD; empty for null. Another player's nickname is that player's data: any length,
    /// any text.
    /// </summary>
    public static string CutNickname(string nickname) {
      if (string.IsNullOrEmpty(nickname)) {
        return string.Empty;
      }
      var cut = new StringBuilder(Math.Min(nickname.Length, 2 * MaxNicknameLength));
      Span<char> utf16 = stackalloc char[2];
      var count = 0;
      foreach (var rune in nickname.EnumerateRunes()) {
        if (count++ == MaxNicknameLength) {
          break;
        }
        cut.Append(utf16[..rune.EncodeToUtf16(utf16)]);
      }
      return cut.ToString();
    }
  }
}
