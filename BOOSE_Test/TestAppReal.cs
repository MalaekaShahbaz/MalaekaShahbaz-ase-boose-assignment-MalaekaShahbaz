using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using BooseApp;

namespace BOOSE_Test
{
    internal class TestAppReal
    {
        private IAppCanvas _canvas;

        public TestAppReal(IAppCanvas canvas)
        {
            _canvas = canvas;
        }

        public void Run(string command)
        {
            var parts = command.Split(' ');
            var cmd = parts[0];
            var args = parts.Skip(1).ToArray();

            if (cmd == "moveto")
            {
                var x = (int)Math.Round(double.Parse(args[0].TrimEnd(',')));
                var y = (int)Math.Round(double.Parse(args[1]));
                _canvas.MoveTo(x, y);
            }
        }
    }

    [TestClass]
    public class AppRealTests
    {
        [TestMethod]
        public void Moveto_RoundsCoordinates()
        {
            var canvas = new IAppCanvas(200,200);
            var interpreter = new TestAppReal(canvas);
            interpreter.Run("moveto 10.6,20.4");
            Assert.AreEqual(11, canvas.Xpos);
            Assert.AreEqual(20, canvas.Ypos);
        }
    }
}
