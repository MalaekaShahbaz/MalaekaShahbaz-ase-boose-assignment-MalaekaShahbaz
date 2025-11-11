using BOOSE;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BooseApp
{
    /// <summary>
    /// factory that creates application specific <see cref="ICommand"/> instances.
    /// returns the restricted command implimentations for commands the application overrides.
    /// for e.g. circle, rect, moveto, and delegates to the base <see cref="CommandFactory"/>
    /// for any other command names.
    /// </summary>
    /// <seealso cref="BOOSE.CommandFactory"/>
    internal class AppCommandFactory : CommandFactory
    {

        /// <summary>
        /// Creates an <see cref="ICommand"/> for the specified command keyword.
        /// </summary>
        /// <param name="commandType">
        /// the command keyword expected lower case , e.g. circle, rect, moveto.
        /// </param>
        /// <returns>
        /// a new <see cref="ICommand"/> instance appropriate for <paramref name="commandType"/>.
        /// Returns application specific command class <see cref="Circle"/> <see cref="Rectangle"/>.
        /// <see cref="MoveTo"/> when the command is handled by the application, else, it returns
        /// the result from the base <see cref="CommandFactory"/> implimentation.
        /// </returns>
        public override ICommand MakeCommand(String commandType)
        {
           if (commandType == "circle")
                return new Circle();
           if (commandType == "rect")
                return new Rectangle();
           if (commandType == "moveto")
                return new MoveTo();
           return base.MakeCommand(commandType);
        }
    }
}
