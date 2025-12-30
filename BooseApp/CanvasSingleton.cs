using System;
using BOOSE;

namespace BooseApp
{
    public sealed class CanvasSingleton
    {
        private static readonly Lazy<ICanvas> _instance =
            new Lazy<ICanvas>(() => new IAppCanvas(1178, 719), isThreadSafe: true);

        private CanvasSingleton() { }

        public static ICanvas Instance => _instance.Value;
    }
}
