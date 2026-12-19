using GlobalKeyInterceptor.Enums;
using System.Collections.Generic;
using Xunit;

namespace GlobalKeyInterceptor.Tests.Services
{
    public class InputInterceptorKeyboardStateTests
    {
        [Theory]
        [InlineData(InputDevice.Keyboard, false)]
        [InlineData(InputDevice.All, false)]
        [InlineData(InputDevice.All, true)]
        public void ModifierChangesDuringStartupAreReflectedInFirstEvent(InputDevice devices, bool mouseFirst)
        {
            var native = new TestNativeInterceptor();
            var keys = new TestKeyUtilsService { PressedModifierKeys = new HashSet<Key> { Key.LeftCtrl } };

            using (var interceptor = new InputInterceptor(_ =>
            {
                native.RaiseKeyPressed((int)Key.LeftCtrl, NativeKeyState.KeyUp);
                native.RaiseKeyPressed((int)Key.LeftShift, NativeKeyState.KeyDown);
                keys.PressedModifierKeys = new HashSet<Key> { Key.LeftShift };
                return native;
            }, keys))
            {
                KeyChangedEventArgs keyEvent = null;
                MouseMovedEventArgs mouseEvent = null;
                interceptor.KeyChanged += (_, e) => keyEvent = e;
                interceptor.MouseMoved += (_, e) => mouseEvent = e;

                interceptor.Start(devices);

                if (mouseFirst)
                {
                    native.RaiseMouseAction(NativeMouseMessage.Move);

                    Assert.NotNull(mouseEvent);
                    Assert.Equal(KeyModifier.Shift, mouseEvent.Modifier);
                }

                native.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyDown);

                Assert.NotNull(keyEvent);
                Assert.Equal(KeyModifier.Shift, keyEvent.Modifier);

                native.RaiseKeyPressed((int)Key.LeftShift, NativeKeyState.KeyUp);
                native.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyDown);

                Assert.Equal(KeyModifier.None, keyEvent.Modifier);
            }
        }

        [Theory]
        [InlineData(NativeMouseMessage.Move)]
        [InlineData(NativeMouseMessage.Wheel)]
        [InlineData(NativeMouseMessage.HorizontalWheel)]
        [InlineData(NativeMouseMessage.LeftButtonDown)]
        internal void MouseOnlyEventsReadCurrentKeyboardModifiers(NativeMouseMessage message)
        {
            var native = new TestNativeInterceptor();
            var keys = new TestKeyUtilsService { PressedModifierKeys = new HashSet<Key> { Key.LeftCtrl } };

            using (var interceptor = new InputInterceptor(_ => native, keys))
            {
                MouseEventArgs received = null;
                interceptor.MouseMoved += (_, e) => received = e;
                interceptor.MouseWheel += (_, e) => received = e;
                interceptor.MouseButtonChanged += (_, e) => received = e;

                interceptor.Start(InputDevice.Mouse);
                native.RaiseMouseAction(message);

                Assert.Equal(KeyModifier.Ctrl, received.Modifier);

                keys.PressedModifierKeys = new HashSet<Key> { Key.RightAlt, Key.RightShift, Key.RightWindows };
                native.RaiseMouseAction(message);

                Assert.Equal(KeyModifier.Alt | KeyModifier.Shift | KeyModifier.Win, received.Modifier);

                keys.PressedModifierKeys = new HashSet<Key>();
                native.RaiseMouseAction(message);

                Assert.Equal(KeyModifier.None, received.Modifier);
            }
        }

        [Theory]
        [InlineData(Key.Ctrl, KeyModifier.Ctrl)]
        [InlineData(Key.LeftCtrl, KeyModifier.Ctrl)]
        [InlineData(Key.RightCtrl, KeyModifier.Ctrl)]
        [InlineData(Key.Shift, KeyModifier.Shift)]
        [InlineData(Key.LeftShift, KeyModifier.Shift)]
        [InlineData(Key.RightShift, KeyModifier.Shift)]
        [InlineData(Key.Alt, KeyModifier.Alt)]
        [InlineData(Key.LeftAlt, KeyModifier.Alt)]
        [InlineData(Key.RightAlt, KeyModifier.Alt)]
        [InlineData(Key.LeftWindows, KeyModifier.Win)]
        [InlineData(Key.RightWindows, KeyModifier.Win)]
        public void HandledModifierStatePersistsUntilRelease(Key key, KeyModifier modifier)
        {
            var native = new TestNativeInterceptor();

            using (var interceptor = new InputInterceptor(_ => native, new TestKeyUtilsService()))
            {
                interceptor.Start();

                KeyChangedEventArgs received = null;
                interceptor.KeyChanged += (_, e) =>
                {
                    received = e;
                    e.IsHandled = true;
                };

                native.RaiseKeyPressed((int)key, NativeKeyState.SysKeyDown);

                Assert.Equal(KeyModifier.None, received.Modifier);
                Assert.True(native.IsLastKeyHandled);

                native.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyDown);

                Assert.Equal(modifier, received.Modifier);

                native.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyUp);

                Assert.Equal(modifier, received.Modifier);

                native.RaiseKeyPressed((int)key, NativeKeyState.SysKeyUp);
                native.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyDown);

                Assert.Equal(KeyModifier.None, received.Modifier);
            }
        }

        [Theory]
        [InlineData(Key.LeftCtrl, Key.RightCtrl, KeyModifier.Ctrl)]
        [InlineData(Key.LeftShift, Key.RightShift, KeyModifier.Shift)]
        [InlineData(Key.LeftAlt, Key.RightAlt, KeyModifier.Alt)]
        [InlineData(Key.LeftWindows, Key.RightWindows, KeyModifier.Win)]
        public void ReleasingOneSideKeepsTheOtherPressed(Key left, Key right, KeyModifier modifier)
        {
            var native = new TestNativeInterceptor();
            var keys = new TestKeyUtilsService { PressedModifierKeys = new HashSet<Key> { left, right } };

            using (var interceptor = new InputInterceptor(_ => native, keys))
            {
                interceptor.Start();

                KeyChangedEventArgs received = null;
                interceptor.KeyChanged += (_, e) => received = e;

                native.RaiseKeyPressed((int)left, NativeKeyState.KeyUp);
                native.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyDown);

                Assert.Equal(modifier, received.Modifier);

                native.RaiseKeyPressed((int)right, NativeKeyState.KeyUp);
                native.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyDown);

                Assert.Equal(KeyModifier.None, received.Modifier);
            }
        }

        [Theory]
        [InlineData(NativeMouseMessage.Move)]
        [InlineData(NativeMouseMessage.Wheel)]
        [InlineData(NativeMouseMessage.HorizontalWheel)]
        [InlineData(NativeMouseMessage.LeftButtonDown)]
        internal void MouseEventsUseTrackedKeyboardModifiers(NativeMouseMessage message)
        {
            var native = new TestNativeInterceptor();
            var keys = new TestKeyUtilsService { PressedModifierKeys = new HashSet<Key> { Key.LeftCtrl } };

            using (var interceptor = new InputInterceptor(_ => native, keys))
            {
                interceptor.Start();

                MouseEventArgs received = null;
                interceptor.MouseMoved += (_, e) => received = e;
                interceptor.MouseWheel += (_, e) => received = e;
                interceptor.MouseButtonChanged += (_, e) => received = e;
                interceptor.KeyChanged += (_, e) => e.IsHandled = true;

                native.RaiseMouseAction(message);

                Assert.Equal(KeyModifier.Ctrl, received.Modifier);

                keys.PressedModifierKeys = new HashSet<Key>();
                native.RaiseKeyPressed((int)Key.LeftShift, NativeKeyState.KeyDown);
                native.RaiseMouseAction(message);

                Assert.Equal(KeyModifier.Ctrl | KeyModifier.Shift, received.Modifier);

                native.RaiseKeyPressed((int)Key.LeftCtrl, NativeKeyState.KeyUp);
                native.RaiseKeyPressed((int)Key.LeftShift, NativeKeyState.KeyUp);
                native.RaiseMouseAction(message);

                Assert.Equal(KeyModifier.None, received.Modifier);
            }
        }

        [Fact]
        public void RepeatedDownRequiresOnlyOneReleaseWithoutKeyboardSubscribers()
        {
            var native = new TestNativeInterceptor();

            using (var interceptor = new InputInterceptor(_ => native, new TestKeyUtilsService()))
            {
                interceptor.Start();

                MouseMovedEventArgs received = null;
                interceptor.MouseMoved += (_, e) => received = e;

                native.RaiseKeyPressed((int)Key.RightCtrl, NativeKeyState.KeyDown);
                native.RaiseKeyPressed((int)Key.RightCtrl, NativeKeyState.KeyDown);
                native.RaiseMouseAction(NativeMouseMessage.Move);

                Assert.Equal(KeyModifier.Ctrl, received.Modifier);

                native.RaiseKeyPressed((int)Key.RightCtrl, NativeKeyState.KeyUp);
                native.RaiseMouseAction(NativeMouseMessage.Move);

                Assert.Equal(KeyModifier.None, received.Modifier);
            }
        }

        [Fact]
        public void ModifierStateIsUpdatedBeforeHandlersRun()
        {
            var native = new TestNativeInterceptor();

            using (var interceptor = new InputInterceptor(_ => native, new TestKeyUtilsService()))
            {
                interceptor.Start();

                MouseMovedEventArgs received = null;
                interceptor.MouseMoved += (_, e) => received = e;
                interceptor.KeyChanged += (_, e) => native.RaiseMouseAction(NativeMouseMessage.Move);

                native.RaiseKeyPressed((int)Key.LeftAlt, NativeKeyState.SysKeyDown);

                Assert.Equal(KeyModifier.Alt, received.Modifier);

                native.RaiseKeyPressed((int)Key.LeftAlt, NativeKeyState.SysKeyUp);

                Assert.Equal(KeyModifier.None, received.Modifier);
            }
        }
    }
}
