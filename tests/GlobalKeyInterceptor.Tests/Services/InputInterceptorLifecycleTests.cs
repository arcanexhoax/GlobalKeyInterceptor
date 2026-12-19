using GlobalKeyInterceptor.Enums;
using System;
using Xunit;

namespace GlobalKeyInterceptor.Tests.Services
{
    public class InputInterceptorLifecycleTests
    {
        [Fact]
        public void StartDefaultsToBothDevices()
        {
            var requestedDevices = InputDevice.None;

            using (var interceptor = new InputInterceptor(devices =>
            {
                requestedDevices = devices;
                return new TestNativeInterceptor();
            }, new TestKeyUtilsService()))
            {
                interceptor.Start();

                Assert.Equal(InputDevice.Keyboard | InputDevice.Mouse, requestedDevices);
                Assert.True(interceptor.IsRunning);
            }
        }

        [Theory]
        [InlineData(InputDevice.Keyboard)]
        [InlineData(InputDevice.Mouse)]
        [InlineData(InputDevice.Keyboard | InputDevice.Mouse)]
        public void StartSubscribesToSelectedDevices(InputDevice devices)
        {
            var native = new TestNativeInterceptor();
            var requestedDevices = InputDevice.None;

            using (var interceptor = new InputInterceptor(selectedDevices =>
            {
                requestedDevices = selectedDevices;
                return native;
            }, new TestKeyUtilsService()))
            {
                var keyboardCount = 0;
                var mouseCount = 0;
                interceptor.KeyChanged += (_, e) => keyboardCount++;
                interceptor.MouseMoved += (_, e) => mouseCount++;

                interceptor.Start(devices);
                native.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyDown);
                native.RaiseMouseAction(NativeMouseMessage.Move);

                Assert.Equal(devices, requestedDevices);
                Assert.Equal(devices.HasFlag(InputDevice.Keyboard) ? 1 : 0, keyboardCount);
                Assert.Equal(devices.HasFlag(InputDevice.Mouse) ? 1 : 0, mouseCount);
            }
        }

        [Theory]
        [InlineData(InputDevice.None)]
        [InlineData((InputDevice)4)]
        [InlineData((InputDevice)5)]
        [InlineData((InputDevice)(-1))]
        public void InvalidDevicesDoNotStartInterception(InputDevice devices)
        {
            using (var interceptor = new InputInterceptor(_ => throw new Exception("Factory must not be called."), new TestKeyUtilsService()))
            {
                Assert.Throws<ArgumentOutOfRangeException>(() => interceptor.Start(devices));
                Assert.False(interceptor.IsRunning);
            }
        }

        [Fact]
        public void ChangingDevicesRequiresStop()
        {
            var createCount = 0;

            using (var interceptor = new InputInterceptor(_ =>
            {
                createCount++;
                return new TestNativeInterceptor();
            }, new TestKeyUtilsService()))
            {
                interceptor.Start(InputDevice.Keyboard);
                interceptor.Start(InputDevice.Keyboard);

                Assert.Equal(1, createCount);
                Assert.Throws<InvalidOperationException>(() => interceptor.Start(InputDevice.Mouse));
                Assert.True(interceptor.IsRunning);
                Assert.Equal(1, createCount);

                interceptor.Stop();
                interceptor.Start(InputDevice.Mouse);

                Assert.True(interceptor.IsRunning);
                Assert.Equal(2, createCount);
            }
        }

        [Fact]
        public void FailedStartAllowsRetry()
        {
            var fail = true;

            using (var interceptor = new InputInterceptor(_ =>
            {
                if (fail)
                    throw new InvalidOperationException("Hook installation failed.");

                return new TestNativeInterceptor();
            }, new TestKeyUtilsService()))
            {
                Assert.Throws<InvalidOperationException>(() => interceptor.Start(InputDevice.Keyboard));
                Assert.False(interceptor.IsRunning);

                fail = false;
                interceptor.Start(InputDevice.Mouse);

                Assert.True(interceptor.IsRunning);
            }
        }

        [Fact]
        public void DisposedInterceptorCannotStart()
        {
            var interceptor = new InputInterceptor(_ => new TestNativeInterceptor(), new TestKeyUtilsService());

            interceptor.Dispose();

            Assert.Throws<ObjectDisposedException>(() => interceptor.Start(InputDevice.Mouse));
            Assert.False(interceptor.IsRunning);
        }

        [Fact]
        public void StopPreservesSubscriptionForNextStart()
        {
            var native = new TestNativeInterceptor();

            using (var interceptor = new InputInterceptor(_ => native, new TestKeyUtilsService()))
            {
                var receivedCount = 0;
                interceptor.KeyChanged += (_, e) => receivedCount++;

                Assert.False(interceptor.IsRunning);

                interceptor.Start();
                native.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyDown);

                Assert.True(interceptor.IsRunning);
                Assert.Equal(1, receivedCount);

                interceptor.Stop();
                native.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyDown);

                Assert.False(interceptor.IsRunning);
                Assert.Equal(1, receivedCount);

                native = new TestNativeInterceptor();
                interceptor.Start();
                native.RaiseKeyPressed((int)Key.A, NativeKeyState.KeyDown);

                Assert.True(interceptor.IsRunning);
                Assert.Equal(2, receivedCount);
            }
        }
    }
}
