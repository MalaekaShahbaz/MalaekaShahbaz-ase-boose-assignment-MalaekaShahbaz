using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Globalization;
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
            var parts = command.Split(new[] { ' ' }, 2);
            var cmd = parts[0];
            var rest = parts.Length > 1 ? parts[1] : string.Empty;

            if (cmd == "moveto")
            {
                // Accept coordinates in either "x,y" or "x y" or "x, y" formats.
                var coordText = rest.Trim();
                coordText = coordText.Replace(',', ' ');
                var tokens = coordText.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                if (tokens.Length >= 2)
                {
                    var x = (int)Math.Round(double.Parse(tokens[0], CultureInfo.InvariantCulture));
                    var y = (int)Math.Round(double.Parse(tokens[1], CultureInfo.InvariantCulture));
                    _canvas.MoveTo(x, y);
                }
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
