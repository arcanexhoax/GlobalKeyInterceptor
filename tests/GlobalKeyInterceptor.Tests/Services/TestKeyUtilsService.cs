using GlobalKeyInterceptor.Utils;
using System.Collections.Generic;

namespace GlobalKeyInterceptor.Tests.Services
{
    internal class TestKeyUtilsService : IKeyUtilsService
    {
        public HashSet<Key> PressedModifierKeys { get; set; } = new HashSet<Key>();

        public MouseButtons PressedMouseButtons { get; set; }
    }
}
