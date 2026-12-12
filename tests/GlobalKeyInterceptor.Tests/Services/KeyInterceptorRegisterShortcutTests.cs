using GlobalKeyInterceptor.Enums;
using GlobalKeyInterceptor.Utils;
using System;
using Xunit;

namespace GlobalKeyInterceptor.Tests.Services
{
    public class KeyInterceptorRegisterShortcutTests
    {
        [Theory]
        [InlineData(Key.A, KeyModifier.None, ButtonState.Down, false)]
        [InlineData(Key.D2, KeyModifier.Ctrl, ButtonState.Up, true)]
        [InlineData(Key.LeftCtrl, KeyModifier.Shift | KeyModifier.Alt, ButtonState.Down, true)]
        [InlineData(Key.RightAlt, KeyModifier.Shift | KeyModifier.Alt | KeyModifier.Win, ButtonState.Up, false)]
        [InlineData(Key.Enter, KeyModifier.Shift | KeyModifier.Alt | KeyModifier.Win | KeyModifier.Ctrl, ButtonState.Down, false)]
        public void RegisterShortcut_FuncBool_HandlerIsCalledAndReturnsIsHandled(Key key, KeyModifier keyModifier, ButtonState state, bool isHandled)
        {
            var nativeInterceptor = new TestNativeInterceptor();
            var keyUtilsService = new TestKeyUtilsService()
            {
                IsWinPressed = keyModifier.HasWin(),
                IsCtrlPressed = keyModifier.HasCtrl(),
                IsShiftPressed = keyModifier.HasShift(),
                IsAltPressed = keyModifier.HasAlt(),
            };

            using (var keyInterceptor = new KeyInterceptor(nativeInterceptor, keyUtilsService))
            {
                var shortcut = new Shortcut(key, keyModifier, state);
                var called = false;

                keyInterceptor.RegisterShortcut(shortcut, () =>
                {
                    called = true;
                    return isHandled;
                });

                var nativeKeyState = state == ButtonState.Down ? NativeKeyState.KeyDown : NativeKeyState.KeyUp;
                nativeInterceptor.RaiseKeyPressed((int)key.GetBaseKey(), nativeKeyState);

                Assert.True(called);
                Assert.Equal(isHandled, nativeInterceptor.IsLastKeyHandled);
            }
        }

        [Theory]
        [InlineData(Key.B, KeyModifier.None, ButtonState.Down, false)]
        [InlineData(Key.A, KeyModifier.Ctrl, ButtonState.Down, false)]
        [InlineData(Key.A, KeyModifier.None, ButtonState.Up, false)]
        public void RegisterShortcut_FuncBool_HandlerIsNotCalledOnMismatch(Key key, KeyModifier keyModifier, ButtonState state, bool isHandled)
        {
            var nativeInterceptor = new TestNativeInterceptor();
            var keyUtilsService = new TestKeyUtilsService()
            {
                IsWinPressed = keyModifier.HasWin(),
                IsCtrlPressed = keyModifier.HasCtrl(),
                IsShiftPressed = keyModifier.HasShift(),
                IsAltPressed = keyModifier.HasAlt(),
            };

            using (var keyInterceptor = new KeyInterceptor(nativeInterceptor, keyUtilsService))
            {
                var shortcut = new Shortcut(Key.A, KeyModifier.None, ButtonState.Down);
                var called = false;

                keyInterceptor.RegisterShortcut(shortcut, () =>
                {
                    called = true;
                    return isHandled;
                });

                var nativeKeyState = state == ButtonState.Down ? NativeKeyState.KeyDown : NativeKeyState.KeyUp;
                nativeInterceptor.RaiseKeyPressed((int)key.GetBaseKey(), nativeKeyState);

                Assert.False(called);
                Assert.False(nativeInterceptor.IsLastKeyHandled);
            }
        }

        [Theory]
        [InlineData(Key.A, KeyModifier.None, ButtonState.Down, false)]
        [InlineData(Key.D2, KeyModifier.Ctrl, ButtonState.Up, true)]
        [InlineData(Key.LeftCtrl, KeyModifier.Shift | KeyModifier.Alt, ButtonState.Down, true)]
        [InlineData(Key.RightAlt, KeyModifier.Shift | KeyModifier.Alt | KeyModifier.Win, ButtonState.Up, false)]
        [InlineData(Key.Enter, KeyModifier.Shift | KeyModifier.Alt | KeyModifier.Win | KeyModifier.Ctrl, ButtonState.Down, false)]
        public void RegisterShortcut_Action_HandlerIsCalledAndSetsIsHandled(Key key, KeyModifier keyModifier, ButtonState state, bool isHandled)
        {
            var nativeInterceptor = new TestNativeInterceptor();
            var keyUtilsService = new TestKeyUtilsService()
            {
                IsWinPressed = keyModifier.HasWin(),
                IsCtrlPressed = keyModifier.HasCtrl(),
                IsShiftPressed = keyModifier.HasShift(),
                IsAltPressed = keyModifier.HasAlt(),
            };

            using (var keyInterceptor = new KeyInterceptor(nativeInterceptor, keyUtilsService))
            {
                var shortcut = new Shortcut(key, keyModifier, state);
                var called = false;

                keyInterceptor.RegisterShortcut(shortcut, () => called = true, isHandled);

                var nativeKeyState = state == ButtonState.Down ? NativeKeyState.KeyDown : NativeKeyState.KeyUp;
                nativeInterceptor.RaiseKeyPressed((int)key.GetBaseKey(), nativeKeyState);

                Assert.True(called);
                Assert.Equal(isHandled, nativeInterceptor.IsLastKeyHandled);
            }
        }

        [Theory]
        [InlineData(Key.B, KeyModifier.None, ButtonState.Down, false)]
        [InlineData(Key.A, KeyModifier.Ctrl, ButtonState.Down, false)]
        [InlineData(Key.A, KeyModifier.None, ButtonState.Up, false)]
        public void RegisterShortcut_Action_HandlerIsNotCalledOnMismatch(Key key, KeyModifier keyModifier, ButtonState state, bool isHandled)
        {
            var nativeInterceptor = new TestNativeInterceptor();
            var keyUtilsService = new TestKeyUtilsService()
            {
                IsWinPressed = keyModifier.HasWin(),
                IsCtrlPressed = keyModifier.HasCtrl(),
                IsShiftPressed = keyModifier.HasShift(),
                IsAltPressed = keyModifier.HasAlt(),
            };

            using (var keyInterceptor = new KeyInterceptor(nativeInterceptor, keyUtilsService))
            {
                var shortcut = new Shortcut(Key.A, KeyModifier.None, ButtonState.Down);
                var called = false;

                keyInterceptor.RegisterShortcut(shortcut, () => called = true, isHandled);

                var nativeKeyState = state == ButtonState.Down ? NativeKeyState.KeyDown : NativeKeyState.KeyUp;
                nativeInterceptor.RaiseKeyPressed((int)key.GetBaseKey(), nativeKeyState);

                Assert.False(called);
                Assert.False(nativeInterceptor.IsLastKeyHandled);
            }
        }

        [Theory]
        [InlineData(Key.LeftCtrl, KeyModifier.None, ButtonState.Down, Key.Ctrl)]
        [InlineData(Key.RightShift, KeyModifier.Ctrl, ButtonState.Up, Key.Shift)]
        [InlineData(Key.LeftAlt, KeyModifier.Ctrl | KeyModifier.Win | KeyModifier.Shift | KeyModifier.Alt, ButtonState.Up, Key.Alt)]
        public void RegisterShortcut_FuncBool_HandlerIsCalledWithGenericKeys(Key raiseKey, KeyModifier modifier, ButtonState state, Key registerKey)
        {
            var nativeInterceptor = new TestNativeInterceptor();
            var keyUtilsService = new TestKeyUtilsService()
            {
                IsWinPressed = modifier.HasWin(),
                IsCtrlPressed = modifier.HasCtrl(),
                IsShiftPressed = modifier.HasShift(),
                IsAltPressed = modifier.HasAlt(),
            };

            using (var keyInterceptor = new KeyInterceptor(nativeInterceptor, keyUtilsService))
            {
                var shortcut = new Shortcut(registerKey, modifier, state);
                var called = false;

                keyInterceptor.RegisterShortcut(shortcut, () =>
                {
                    called = true;
                    return false;
                });

                var nativeKeyState = state == ButtonState.Down ? NativeKeyState.KeyDown : NativeKeyState.KeyUp;
                nativeInterceptor.RaiseKeyPressed((int)raiseKey.GetBaseKey(), nativeKeyState);

                Assert.True(called);
            }
        }

        [Theory]
        [InlineData(Key.Ctrl, KeyModifier.None, ButtonState.Down, Key.LeftCtrl)]
        [InlineData(Key.Shift, KeyModifier.Ctrl, ButtonState.Up, Key.RightShift)]
        [InlineData(Key.Alt, KeyModifier.Ctrl | KeyModifier.Win | KeyModifier.Shift | KeyModifier.Alt, ButtonState.Up, Key.LeftAlt)]
        public void RegisterShortcut_FuncBool_HandlerIsNotCalledOnMismatchWithGenericKeys(Key raiseKey, KeyModifier modifier, ButtonState state, Key registerKey)
        {
            var nativeInterceptor = new TestNativeInterceptor();
            var keyUtilsService = new TestKeyUtilsService()
            {
                IsWinPressed = modifier.HasWin(),
                IsCtrlPressed = modifier.HasCtrl(),
                IsShiftPressed = modifier.HasShift(),
                IsAltPressed = modifier.HasAlt(),
            };

            using (var keyInterceptor = new KeyInterceptor(nativeInterceptor, keyUtilsService))
            {
                var shortcut = new Shortcut(registerKey, modifier, state);
                var called = false;

                keyInterceptor.RegisterShortcut(shortcut, () =>
                {
                    called = true;
                    return false;
                });

                var nativeKeyState = state == ButtonState.Down ? NativeKeyState.KeyDown : NativeKeyState.KeyUp;
                nativeInterceptor.RaiseKeyPressed((int)raiseKey.GetBaseKey(), nativeKeyState);

                Assert.False(called);
            }
        }

        [Theory]
        [InlineData(Key.Enter, KeyModifier.None, ButtonState.Down, 0x00, Key.StandardEnter)]
        [InlineData(Key.Enter, KeyModifier.None, ButtonState.Down, 0x00, Key.Enter)]
        [InlineData(Key.Enter, KeyModifier.Ctrl, ButtonState.Up, 0x01, Key.Enter)]
        [InlineData(Key.Enter, KeyModifier.Ctrl, ButtonState.Up, 0x01, Key.NumEnter)]
        [InlineData(Key.PageDown, KeyModifier.Ctrl | KeyModifier.Win, ButtonState.Down, 0x01, Key.PageDown)]
        [InlineData(Key.PageDown, KeyModifier.Ctrl | KeyModifier.Win, ButtonState.Down, 0x01, Key.StandardPageDown)]
        [InlineData(Key.PageDown, KeyModifier.Ctrl | KeyModifier.Win | KeyModifier.Shift | KeyModifier.Alt, ButtonState.Up, 0x00, Key.NumPageDown)]
        [InlineData(Key.PageDown, KeyModifier.Ctrl | KeyModifier.Win | KeyModifier.Shift | KeyModifier.Alt, ButtonState.Up, 0x00, Key.PageDown)]
        public void RegisterShortcut_FuncBool_HandlerIsCalledWithGenericExtendedKeys(Key raiseKey, KeyModifier modifier, ButtonState state, int raiseKeyFlags, Key registerKey)
        {
            var nativeInterceptor = new TestNativeInterceptor();
            var keyUtilsService = new TestKeyUtilsService()
            {
                IsWinPressed = modifier.HasWin(),
                IsCtrlPressed = modifier.HasCtrl(),
                IsShiftPressed = modifier.HasShift(),
                IsAltPressed = modifier.HasAlt(),
            };

            using (var keyInterceptor = new KeyInterceptor(nativeInterceptor, keyUtilsService))
            {
                var shortcut = new Shortcut(registerKey, modifier, state);
                var called = false;

                keyInterceptor.RegisterShortcut(shortcut, () =>
                {
                    called = true;
                    return false;
                });

                var nativeKeyState = state == ButtonState.Down ? NativeKeyState.KeyDown : NativeKeyState.KeyUp;
                nativeInterceptor.RaiseKeyPressed((int)raiseKey.GetBaseKey(), nativeKeyState, raiseKeyFlags);

                Assert.True(called);
            }
        }

        [Theory]
        [InlineData(Key.Enter, KeyModifier.None, ButtonState.Down, 0x00, Key.NumEnter)]
        [InlineData(Key.Enter, KeyModifier.Ctrl, ButtonState.Up, 0x01, Key.StandardEnter)]
        [InlineData(Key.PageDown, KeyModifier.Ctrl | KeyModifier.Win, ButtonState.Down, 0x01, Key.NumPageDown)]
        [InlineData(Key.PageDown, KeyModifier.Ctrl | KeyModifier.Win | KeyModifier.Shift | KeyModifier.Alt, ButtonState.Up, 0x00, Key.StandardPageDown)]
        public void RegisterShortcut_FuncBool_HandlerIsNotCalledOnMismatchWithGenericExtendedKeys(Key raiseKey, KeyModifier modifier, ButtonState state, int raiseKeyFlags, Key registerKey)
        {
            var nativeInterceptor = new TestNativeInterceptor();
            var keyUtilsService = new TestKeyUtilsService()
            {
                IsWinPressed = modifier.HasWin(),
                IsCtrlPressed = modifier.HasCtrl(),
                IsShiftPressed = modifier.HasShift(),
                IsAltPressed = modifier.HasAlt(),
            };

            using (var keyInterceptor = new KeyInterceptor(nativeInterceptor, keyUtilsService))
            {
                var shortcut = new Shortcut(registerKey, modifier, state);
                var called = false;

                keyInterceptor.RegisterShortcut(shortcut, () =>
                {
                    called = true;
                    return false;
                });

                var nativeKeyState = state == ButtonState.Down ? NativeKeyState.KeyDown : NativeKeyState.KeyUp;
                nativeInterceptor.RaiseKeyPressed((int)raiseKey.GetBaseKey(), nativeKeyState, raiseKeyFlags);

                Assert.False(called);
            }
        }

        [Fact]
        public void RegisterShortcut_HandlerCanRegisterAnotherHandler()
        {
            var nativeInterceptor = new TestNativeInterceptor();
            var keyUtilsService = new TestKeyUtilsService();

            using (var keyInterceptor = new KeyInterceptor(nativeInterceptor, keyUtilsService))
            {
                var shortcut = new Shortcut(Key.A);
                var calls = 0;
                Func<bool> handler = () =>
                {
                    calls++;
                    return true;
                };

                keyInterceptor.RegisterShortcut(shortcut, () => keyInterceptor.RegisterShortcut(shortcut, handler));

                nativeInterceptor.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyUp);

                Assert.Equal(0, calls);
                Assert.False(nativeInterceptor.IsLastKeyHandled);

                nativeInterceptor.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyUp);

                Assert.Equal(1, calls);
                Assert.True(nativeInterceptor.IsLastKeyHandled);
            }
        }

        [Theory]
        [InlineData(false, false, false, false)]
        [InlineData(true, false, false, true)]
        [InlineData(false, true, false, true)]
        [InlineData(false, false, true, true)]
        [InlineData(true, true, false, true)]
        [InlineData(false, true, true, true)]
        [InlineData(true, true, true, true)]
        public void RegisterShortcut_Combined_IsHandledSetOnce(bool handledSpecific, bool handledGeneric, bool handledEvent, bool expected)
        {
            var nativeInterceptor = new TestNativeInterceptor();
            var keyUtilsService = new TestKeyUtilsService();

            using (var keyInterceptor = new KeyInterceptor(nativeInterceptor, keyUtilsService))
            {
                keyInterceptor.RegisterShortcut(new Shortcut(Key.LeftCtrl), () => handledSpecific);
                keyInterceptor.RegisterShortcut(new Shortcut(Key.Ctrl), () => handledGeneric);
                keyInterceptor.ShortcutPressed += (_, e) => e.IsHandled = handledEvent;

                nativeInterceptor.RaiseKeyPressed((int)Key.LeftCtrl, NativeKeyState.KeyUp);

                Assert.Equal(expected, nativeInterceptor.IsLastKeyHandled);
            }
        }
    }
}
