using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace GlobalKeyInterceptor.Utils;

/// <summary>
/// A class that provides helper methods for keystrokes/shortcuts in the system
/// </summary>
public static class ShortcutUtils
{
    /// <summary>
    /// Converts the string representation of a shortcut to the <see cref="Key"/> and <see cref="KeyModifier"/> values.
    /// </summary>
    /// <param name="shortcutStr">A string representation of a shortcut</param>
    /// <param name="key">The key value of the conversion</param>
    /// <param name="modifier">The modifier value of the conversion</param>
    /// <returns>true if <paramref name="shortcutStr"/> was converted successfully; otherwise, false.</returns>
    public static bool TryParse(string shortcutStr, out Key key, out KeyModifier modifier)
    {
        key = default;
        modifier = default;

        if (string.IsNullOrWhiteSpace(shortcutStr))
            return false;

        var parts = Regex.Split(shortcutStr, @"[\s\+\-]+")
            .Where(part => !string.IsNullOrEmpty(part))
            .ToArray();

        if (parts.Length == 0)
            return false;

        if (!Key.TryFormattedParse(parts[parts.Length - 1], out var parsedKey))
            return false;

        var parsedModifiers = KeyModifier.None;

        for (var i = 0; i < parts.Length - 1; i++)
        {
            if (!KeyModifier.TryFormattedParse(parts[i], out var parsedModifier))
                return false;

            parsedModifiers |= parsedModifier;
        }

        key = parsedKey;
        modifier = NormalizeModifier(key, parsedModifiers);
        return true;
    }

    public static string ToString(Key key, KeyModifier modifier) => Format(key.ToString(), NormalizeModifier(key, modifier));

    /// <summary>
    /// Converts the specified key and modifier to a string in format <b>Ctrl + Shift + E</b>.
    /// </summary>
    public static string ToFormattedString(Key key, KeyModifier modifier) => Format(key.ToFormattedString(), NormalizeModifier(key, modifier));

    private static string Format(string key, KeyModifier modifier)
    {
        var builder = new StringBuilder();

        if (modifier.HasWin())
            builder.Append("Win + ");
        if (modifier.HasCtrl())
            builder.Append("Ctrl + ");
        if (modifier.HasShift())
            builder.Append("Shift + ");
        if (modifier.HasAlt())
            builder.Append("Alt + ");

        builder.Append(key);

        return builder.ToString();
    }

    private static KeyModifier NormalizeModifier(Key key, KeyModifier modifier)
    {
        if (key.IsCtrl())
            return modifier & ~KeyModifier.Ctrl;
        if (key.IsShift())
            return modifier & ~KeyModifier.Shift;
        if (key.IsAlt())
            return modifier & ~KeyModifier.Alt;
        if (key.IsWin())
            return modifier & ~KeyModifier.Win;

        return modifier;
    }
}
