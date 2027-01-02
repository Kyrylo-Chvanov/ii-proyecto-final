using System;
using System.Text;

// Comprueba comandos como palabras completas para no confundir "para" con "parado".
public static class WhisperCommandMatcher {
  public static bool IsSingleWord(string command) {
    string normalized = Normalize(command);
    return normalized.Length > 0 && normalized.IndexOf(' ') < 0;
  }

  public static bool ContainsWord(string text, string command) {
    if (string.IsNullOrWhiteSpace(text) || !IsSingleWord(command)) return false;

    string normalizedCommand = Normalize(command);
    string[] words = Normalize(text).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
    foreach (string word in words) {
      if (string.Equals(word, normalizedCommand, StringComparison.Ordinal)) {
        return true;
      }
    }

    return false;
  }

  private static string Normalize(string text) {
    if (string.IsNullOrWhiteSpace(text)) return string.Empty;

    StringBuilder result = new StringBuilder(text.Length);
    bool previousCharacterWasSeparator = true;
    foreach (char character in text) {
      if (char.IsLetterOrDigit(character)) {
        result.Append(char.ToLowerInvariant(character));
        previousCharacterWasSeparator = false;
      } else if (!previousCharacterWasSeparator) {
        result.Append(' ');
        previousCharacterWasSeparator = true;
      }
    }

    return result.ToString().Trim();
  }
}
