using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BooseApp
{
    /// <summary>
    /// Defines a simple interpreter contract for executing BOOSE-style program text.
    /// </summary>
    /// <remarks>
    /// Implementations execute the provided program text when <see cref="Run(string)"/> is called.
    /// Typical interpreters normalize line endings and split on LF; implementations decide how to
    /// handle null/empty input, comments and error reporting. Implementations are free to maintain
    /// internal state (variables, stacks, etc.) or be stateless as required by the specific language
    /// variant.
    /// </remarks>
    public interface IInterpreter
    {
        /// <summary>
        /// Execute the supplied program text.
        /// </summary>
        /// <param name="program">
        /// Program text to execute. Lines are commonly normalized to LF before processing.
        /// Implementations should document how they treat <c>null</c>, comments and line endings.
        /// </param>
        void Run(string program);
    }
}
