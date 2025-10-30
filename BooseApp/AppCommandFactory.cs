using BOOSE;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BooseApp
{
    internal class AppCommandFactory : CommandFactory
    {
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
