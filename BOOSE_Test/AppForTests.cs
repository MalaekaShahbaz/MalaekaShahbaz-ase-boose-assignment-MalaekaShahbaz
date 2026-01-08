using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using BooseApp;

namespace BooseApp.Tests
{
    /// <summary>
    /// Unit tests for the <see cref="AppFor"/> interpreter, verifying behavior of for-loops
    /// and effects on the canvas state.
    /// </summary>
    [TestClass]
    public class AppForTests
    {
        /// <summary>
        /// Verifies that a <c>for</c> loop executes its body the correct number of times and that
        /// the final <c>moveto</c> command reflects the last iteration's coordinates.
        /// </summary>
        [TestMethod]
        public void ForLoop_ExecutesLastMoveto()
        {
            var canvas = new IAppCanvas(200,200);
            var interpreter = new AppFor(canvas);
            var program = "for i = 1 to 3\n  moveto i * 10, 0\nend for";
            interpreter.Run(program);
            Assert.AreEqual(30, canvas.Xpos);
            Assert.AreEqual(0, canvas.Ypos);
        }
    }
}
