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
    /// <summary>
    /// Lightweight test helper that mimics the minimal <c>moveto</c> behaviour of the
    /// real-number interpreter for unit tests.
    /// </summary>
    /// <remarks>
    /// This class is used by unit tests to exercise rounding behaviour when moving the canvas pen
    /// using floating-point coordinates. It deliberately implements only the subset of commands
    /// required by the tests (currently only <c>moveto</c>).
    /// </remarks>
    internal class TestAppReal
    {
        private IAppCanvas _canvas;

        /// <summary>
        /// Initializes a new instance of the <see cref="TestAppReal"/> class.
        /// </summary>
        /// <param name="canvas">Canvas instance used to observe pen position changes.</param>
        public TestAppReal(IAppCanvas canvas)
        {
            _canvas = canvas;
        }

        /// <summary>
        /// Execute a single-line test command.
        /// </summary>
        /// <param name="command">
        /// Command text to execute. Currently supports:
        /// - <c>moveto x,y</c> or <c>moveto x y</c> (commas or spaces accepted).
        /// Coordinates may be floating-point; they are parsed using
        /// <see cref="CultureInfo.InvariantCulture"/> and rounded to the nearest integer
        /// before calling <see cref="IAppCanvas.MoveTo(int,int)"/>.
        /// </param>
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
