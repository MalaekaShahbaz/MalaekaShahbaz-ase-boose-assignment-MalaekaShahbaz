using System;
using BOOSE;

namespace BooseApp
{
    /// <summary>
    /// Provides a single shared <see cref="ICanvas"/> instance for the application.
    /// </summary>
    /// <remarks>
    /// The singleton is implemented with <see cref="Lazy{T}"/> for safe, lazy, thread-safe initialization.
    /// The concrete canvas instance created is an <see cref="IAppCanvas"/> with a default size of 1178x719.
    /// Consumers should access the canvas via the static <see cref="Instance"/> property.
    /// </remarks>
    public sealed class CanvasSingleton
    {
        /// <summary>
        /// Backing lazy instance that creates the application's single <see cref="ICanvas"/>.
        /// </summary>
        private static readonly Lazy<ICanvas> _instance =
            new Lazy<ICanvas>(() => new IAppCanvas(1178, 719), isThreadSafe: true);

        /// <summary>
        /// Prevents external instantiation of the singleton class.
        /// </summary>
        private CanvasSingleton() { }

        /// <summary>
        /// Gets the application's shared <see cref="ICanvas"/> instance.
        /// </summary>
        /// <returns>The singleton <see cref="ICanvas"/>.</returns>
        /// <remarks>
        /// The instance is created on first access in a thread-safe manner by the Lazy&lt;ICanvas&gt;.
        /// </remarks>
        public static ICanvas Instance => _instance.Value;
    }
}
