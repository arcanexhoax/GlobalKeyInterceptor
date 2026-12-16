using GlobalKeyInterceptor.Enums;
using GlobalKeyInterceptor.Utils;
using System.Collections.Generic;
using System.Drawing;
using Xunit;

namespace GlobalKeyInterceptor.Tests.Services
{
    public class InputInterceptorMouseTests
    {
        [Theory]
        [InlineData(NativeMouseMessage.LeftButtonDown, 0u, MouseButton.Left, ButtonState.Down)]
        [InlineData(NativeMouseMessage.LeftButtonUp, 0u, MouseButton.Left, ButtonState.Up)]
        [InlineData(NativeMouseMessage.RightButtonDown, 0u, MouseButton.Right, ButtonState.Down)]
        [InlineData(NativeMouseMessage.RightButtonUp, 0u, MouseButton.Right, ButtonState.Up)]
        [InlineData(NativeMouseMessage.MiddleButtonDown, 0u, MouseButton.Middle, ButtonState.Down)]
        [InlineData(NativeMouseMessage.MiddleButtonUp, 0u, MouseButton.Middle, ButtonState.Up)]
        [InlineData(NativeMouseMessage.XButtonDown, 0x10000u, MouseButton.XButton1, ButtonState.Down)]
        [InlineData(NativeMouseMessage.XButtonUp, 0x10000u, MouseButton.XButton1, ButtonState.Up)]
        [InlineData(NativeMouseMessage.XButtonDown, 0x20000u, MouseButton.XButton2, ButtonState.Down)]
        [InlineData(NativeMouseMessage.XButtonUp, 0x20000u, MouseButton.XButton2, ButtonState.Up)]
        internal void ButtonChangesIncludeCurrentState(NativeMouseMessage message, uint data, MouseButton button, ButtonState state)
        {
            var native = new TestNativeInterceptor();
            var buttonFlag = button.ToMouseButtons();
            var buttons = MouseButtons.Left | MouseButtons.Right | MouseButtons.Middle | MouseButtons.XButton1 | MouseButtons.XButton2;
            var keys = new TestKeyUtilsService { PressedMouseButtons = state == ButtonState.Down ? buttons & ~buttonFlag : buttons };

            using (var interceptor = new InputInterceptor(_ => native, keys))
            {
                interceptor.Start();

                MouseButtonChangedEventArgs received = null;
                interceptor.MouseButtonChanged += (_, e) => received = e;
                interceptor.MouseMoved += (_, __) => Assert.Fail("Unexpected move event.");
                interceptor.MouseWheel += (_, __) => Assert.Fail("Unexpected wheel event.");

                native.RaiseMouseAction(message, data);

                Assert.NotNull(received);
                Assert.Equal(button, received.Button);
                Assert.Equal(state, received.State);
                var expected = state == ButtonState.Down ? keys.PressedMouseButtons | buttonFlag : keys.PressedMouseButtons & ~buttonFlag;
                Assert.Equal(expected, received.PressedButtons);
            }
        }

        [Fact]
        public void FirstMoveHasZeroDelta()
        {
            var native = new TestNativeInterceptor();

            using (var interceptor = new InputInterceptor(_ => native, new TestKeyUtilsService()))
            {
                interceptor.Start();

                MouseMovedEventArgs received = null;
                interceptor.MouseMoved += (_, e) => received = e;

                native.RaiseMouseAction(NativeMouseMessage.Move, x: -300, y: 200);

                Assert.NotNull(received);
                Assert.Equal(new Point(-300, 200), received.Position);
                Assert.Equal(Point.Empty, received.Delta);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void MoveDeltaUsesPreviousMoveRegardlessOfHandled(bool handled)
        {
            var native = new TestNativeInterceptor();

            using (var interceptor = new InputInterceptor(_ => native, new TestKeyUtilsService()))
            {
                interceptor.Start();

                MouseMovedEventArgs received = null;
                interceptor.MouseMoved += (_, e) =>
                {
                    received = e;
                    e.IsHandled = handled;
                };

                native.RaiseMouseAction(NativeMouseMessage.Move, x: -300, y: 200);
                native.RaiseMouseAction(NativeMouseMessage.Move, x: -280, y: 170);

                Assert.Equal(new Point(20, -30), received.Delta);
                Assert.Equal(new Point(-280, 170), received.Position);
                Assert.Equal(handled, native.IsLastMouseHandled);

                native.RaiseMouseAction(NativeMouseMessage.Move, x: -310, y: 220);

                Assert.Equal(new Point(-30, 50), received.Delta);

                native.RaiseMouseAction(NativeMouseMessage.Move, x: -310, y: 220);

                Assert.Equal(Point.Empty, received.Delta);
            }
        }

        [Fact]
        public void OtherMouseEventsDoNotChangeMoveDeltaOrigin()
        {
            var native = new TestNativeInterceptor();

            using (var interceptor = new InputInterceptor(_ => native, new TestKeyUtilsService()))
            {
                interceptor.Start();

                MouseMovedEventArgs received = null;
                interceptor.MouseMoved += (_, e) => received = e;

                native.RaiseMouseAction(NativeMouseMessage.LeftButtonDown, x: 100, y: 200);
                native.RaiseMouseAction(NativeMouseMessage.Move, x: 110, y: 220);

                Assert.Equal(Point.Empty, received.Delta);

                native.RaiseMouseAction(NativeMouseMessage.Wheel, x: 120, y: 230);
                native.RaiseMouseAction(NativeMouseMessage.LeftButtonUp, x: 130, y: 240);
                native.RaiseMouseAction(NativeMouseMessage.Move, x: 140, y: 250);

                Assert.Equal(new Point(30, 30), received.Delta);
            }
        }

        [Theory]
        [InlineData(NativeMouseMessage.Wheel, 120, false)]
        [InlineData(NativeMouseMessage.Wheel, -120, false)]
        [InlineData(NativeMouseMessage.HorizontalWheel, 120, true)]
        [InlineData(NativeMouseMessage.HorizontalWheel, -120, true)]
        [InlineData(NativeMouseMessage.Wheel, 30, false)]
        internal void WheelPreservesSignedDelta(NativeMouseMessage message, int delta, bool horizontal)
        {
            var native = new TestNativeInterceptor();

            using (var interceptor = new InputInterceptor(_ => native, new TestKeyUtilsService()))
            {
                interceptor.Start();

                MouseWheelEventArgs received = null;
                interceptor.MouseWheel += (_, e) => received = e;
                interceptor.MouseButtonChanged += (_, __) => Assert.Fail("Unexpected button event.");
                interceptor.MouseMoved += (_, __) => Assert.Fail("Unexpected move event.");

                native.RaiseMouseAction(message, unchecked((uint)delta << 16));

                Assert.NotNull(received);
                Assert.Equal(delta, received.Delta);
                Assert.Equal(horizontal, received.IsHorizontal);
            }
        }

        [Theory]
        [InlineData(NativeMouseMessage.Move)]
        [InlineData(NativeMouseMessage.Wheel)]
        [InlineData(NativeMouseMessage.HorizontalWheel)]
        [InlineData(NativeMouseMessage.LeftButtonDown)]
        internal void EventsIncludeContextAndPropagateHandled(NativeMouseMessage message)
        {
            var native = new TestNativeInterceptor();
            var keys = new TestKeyUtilsService
            {
                PressedMouseButtons = MouseButtons.Left | MouseButtons.Right | MouseButtons.Middle | MouseButtons.XButton1 | MouseButtons.XButton2,
                PressedModifierKeys = new HashSet<Key> { Key.LeftCtrl, Key.LeftAlt, Key.LeftShift, Key.LeftWindows }
            };

            using (var interceptor = new InputInterceptor(_ => native, keys))
            {
                interceptor.Start();

                MouseEventArgs received = null;
                interceptor.MouseMoved += (_, e) => received = e;
                interceptor.MouseWheel += (_, e) => received = e;
                interceptor.MouseButtonChanged += (_, e) => received = e;

                native.RaiseMouseAction(message, x: -300, y: 200);

                Assert.NotNull(received);
                Assert.Equal(keys.PressedMouseButtons, received.PressedButtons);
                Assert.Equal(KeyModifier.Ctrl | KeyModifier.Alt | KeyModifier.Shift | KeyModifier.Win, received.Modifier);
                Assert.Equal(new Point(-300, 200), received.Position);
                Assert.False(native.IsLastMouseHandled);

                interceptor.MouseMoved += (_, e) => e.IsHandled = true;
                interceptor.MouseWheel += (_, e) => e.IsHandled = true;
                interceptor.MouseButtonChanged += (_, e) => e.IsHandled = true;

                native.RaiseMouseAction(message);

                Assert.True(native.IsLastMouseHandled);
            }
        }

        [Theory]
        [InlineData(NativeMouseMessage.Move)]
        [InlineData(NativeMouseMessage.Wheel)]
        [InlineData(NativeMouseMessage.LeftButtonDown)]
        internal void ExistingHandledStateIsPreserved(NativeMouseMessage message)
        {
            var native = new TestNativeInterceptor();

            using (var interceptor = new InputInterceptor(_ => native, new TestKeyUtilsService()))
            {
                interceptor.Start();

                interceptor.MouseMoved += (_, e) => e.IsHandled = false;
                interceptor.MouseWheel += (_, e) => e.IsHandled = false;
                interceptor.MouseButtonChanged += (_, e) => e.IsHandled = false;

                native.RaiseMouseAction(message, handled: true);

                Assert.True(native.IsLastMouseHandled);
            }
        }

        [Fact]
        public void HandledButtonStatePersistsAcrossMoveAndWheelEvents()
        {
            var native = new TestNativeInterceptor();
            var keys = new TestKeyUtilsService { PressedMouseButtons = MouseButtons.Right };

            using (var interceptor = new InputInterceptor(_ => native, keys))
            {
                interceptor.Start();

                MouseEventArgs received = null;
                interceptor.MouseButtonChanged += (_, e) => e.IsHandled = true;
                interceptor.MouseMoved += (_, e) => received = e;
                interceptor.MouseWheel += (_, e) => received = e;

                native.RaiseMouseAction(NativeMouseMessage.LeftButtonDown);
                native.RaiseMouseAction(NativeMouseMessage.Move);

                Assert.Equal(MouseButtons.Left | MouseButtons.Right, received.PressedButtons);

                native.RaiseMouseAction(NativeMouseMessage.Wheel);

                Assert.Equal(MouseButtons.Left | MouseButtons.Right, received.PressedButtons);

                native.RaiseMouseAction(NativeMouseMessage.LeftButtonUp);
                native.RaiseMouseAction(NativeMouseMessage.Move);

                Assert.Equal(MouseButtons.Right, received.PressedButtons);
            }
        }

        [Fact]
        public void DisposeClearsMouseHandlers()
        {
            var native = new TestNativeInterceptor();
            var interceptor = new InputInterceptor(_ => native, new TestKeyUtilsService());

            interceptor.Start();
            interceptor.MouseMoved += (_, __) => Assert.Fail("Handler invoked after disposal.");
            interceptor.MouseWheel += (_, __) => Assert.Fail("Handler invoked after disposal.");
            interceptor.MouseButtonChanged += (_, __) => Assert.Fail("Handler invoked after disposal.");

            interceptor.Dispose();
            native.RaiseMouseAction(NativeMouseMessage.Move);
            native.RaiseMouseAction(NativeMouseMessage.Wheel);
            native.RaiseMouseAction(NativeMouseMessage.LeftButtonDown);
        }
    }
}
