using GlobalKeyInterceptor.Utils;
using System;
using Xunit;

namespace GlobalKeyInterceptor.Tests.Utils
{
    public class ShortcutUtilsTests
    {
        [Theory]
        [InlineData("Ctrl + Shift + E", Key.E, KeyModifier.Ctrl | KeyModifier.Shift)]
        [InlineData("alt shift win ctrl e", Key.E, KeyModifier.Win | KeyModifier.Ctrl | KeyModifier.Shift | KeyModifier.Alt)]
        [InlineData("e", Key.E, KeyModifier.None)]
        [InlineData("Home", Key.Home, KeyModifier.None)]
        [InlineData("NumLeftArrow", Key.NumLeftArrow, KeyModifier.None)]
        [InlineData("StandardPageUp", Key.StandardPageUp, KeyModifier.None)]
        [InlineData("  control - SHIFT - 3  ", Key.D3, KeyModifier.Ctrl | KeyModifier.Shift)]
        [InlineData("Windows + Menu + =", Key.Plus, KeyModifier.Win | KeyModifier.Alt)]
        [InlineData("Ctrl + Ctrl + E", Key.E, KeyModifier.Ctrl)]
        [InlineData("Ctrl + Alt + Ctrl", Key.Ctrl, KeyModifier.Alt)]
        [InlineData("Shift + Ctrl + LeftShift", Key.LeftShift, KeyModifier.Ctrl)]
        [InlineData("Ctrl + Shift + Alt", Key.Alt, KeyModifier.Ctrl | KeyModifier.Shift)]
        [InlineData("Alt + RightAlt", Key.RightAlt, KeyModifier.None)]
        [InlineData("Win + LeftWindows", Key.LeftWindows, KeyModifier.None)]
        public void TryParse_ParsesShortcutStrings(string input, Key expectedKey, KeyModifier expectedModifier)
        {
            var result = ShortcutUtils.TryParse(input, out var key, out var modifier);

            Assert.True(result);
            Assert.Equal(expectedKey, key);
            Assert.Equal(expectedModifier, modifier);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" \t\r\n ")]
        [InlineData("+-+")]
        [InlineData("e ctrl shift")]
        [InlineData("Ctrl + InvalidModifier + E")]
        [InlineData("Ctrl + InvalidKey")]
        public void TryParse_InvalidShortcutString_ResetsOutputs(string input)
        {
            var key = Key.E;
            var modifier = KeyModifier.Ctrl;

            var result = ShortcutUtils.TryParse(input, out key, out modifier);

            Assert.False(result);
            Assert.Equal(default(Key), key);
            Assert.Equal(KeyModifier.None, modifier);
        }

        [Theory]
        [InlineData(Key.A, KeyModifier.None, "A")]
        [InlineData(Key.D3, KeyModifier.None, "D3")]
        [InlineData(Key.E, KeyModifier.Ctrl | KeyModifier.Shift, "Ctrl + Shift + E")]
        [InlineData(Key.StandardEnter, KeyModifier.Alt | KeyModifier.Win | KeyModifier.Ctrl | KeyModifier.Shift, "Win + Ctrl + Shift + Alt + StandardEnter")]
        [InlineData(Key.NumEnd, KeyModifier.None, "NumEnd")]
        [InlineData(Key.Delete, KeyModifier.None, "Delete")]
        [InlineData(Key.Ctrl, KeyModifier.Ctrl | KeyModifier.Alt | KeyModifier.Shift | KeyModifier.Win, "Win + Shift + Alt + Ctrl")]
        [InlineData(Key.LeftShift, KeyModifier.Shift | KeyModifier.Ctrl, "Ctrl + LeftShift")]
        [InlineData(Key.RightAlt, KeyModifier.Alt, "RightAlt")]
        [InlineData(Key.LeftWindows, KeyModifier.Win, "LeftWindows")]
        public void ToString_ProducesExpectedFormat(Key key, KeyModifier modifier, string expected)
        {
            var result = ShortcutUtils.ToString(key, modifier);

            Assert.Equal(expected, result);
        }

        [Theory]
        [InlineData(Key.A, KeyModifier.None, "A")]
        [InlineData(Key.D3, KeyModifier.None, "3")]
        [InlineData(Key.E, KeyModifier.Ctrl | KeyModifier.Shift, "Ctrl + Shift + E")]
        [InlineData(Key.StandardEnter, KeyModifier.Alt | KeyModifier.Win | KeyModifier.Ctrl | KeyModifier.Shift, "Win + Ctrl + Shift + Alt + Enter")]
        [InlineData(Key.NumEnd, KeyModifier.None, "NumEnd")]
        [InlineData(Key.Delete, KeyModifier.None, "Delete")]
        [InlineData(Key.Minus, KeyModifier.Ctrl, "Ctrl + -")]
        [InlineData(Key.LeftShift, KeyModifier.Shift | KeyModifier.Ctrl, "Ctrl + LeftShift")]
        public void ToFormattedString_ProducesExpectedFormat(Key key, KeyModifier modifier, string expected)
        {
            var result = ShortcutUtils.ToFormattedString(key, modifier);

            Assert.Equal(expected, result);
        }

        [Fact]
        public void ToString_PreservesEveryKeyAndModifierCombinationWhenParsed()
        {
            foreach (var key in Enum.GetValues<Key>())
            {
                for (var flags = 0; flags < 16; flags++)
                {
                    var modifier = (KeyModifier)flags;
                    var text = ShortcutUtils.ToString(key, modifier);

                    var result = ShortcutUtils.TryParse(text, out var parsedKey, out var parsedModifier);

                    Assert.True(result, text);
                    Assert.Equal(key, parsedKey);
                    Assert.Equal(text, ShortcutUtils.ToString(parsedKey, parsedModifier));
                }
            }
        }
    }
}
