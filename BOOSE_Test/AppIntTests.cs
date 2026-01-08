using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using BooseApp;
using System.Drawing;

namespace BOOSE_Test
{
    /// <summary>
    /// Unit tests for the <see cref="AppInt"/> interpreter, verifying integer-mode commands
    /// such as <c>moveto</c> and <c>pen</c> update the canvas state correctly.
    /// </summary>
    internal class AppIntTests
    {
        /// <summary>
        /// Verifies that a <c>moveto</c> command sets the canvas position and that a
        /// subsequent <c>pen</c> command sets the pen colour as a <see cref="Color"/>.
        /// </summary>
        [TestMethod]
        public void MovetoAndPen_UpdateCanvas()
        {
            var canvas = new IAppCanvas(200,200);
            var interpreter = new AppInt(canvas);
            var program = "moveto 123,45\npen 10,20,30";
            interpreter.Run(program);
            Assert.AreEqual(123, canvas.Xpos);
            Assert.AreEqual(45, canvas.Ypos);
            Assert.AreEqual(Color.FromArgb(10,20,30), (Color)canvas.PenColour);
        }
    }
}
