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
    /// Unit tests for the <see cref="AppWhile"/> interpreter, verifying that while-loops
    /// execute their body and update the canvas state as expected.
    /// </summary>
    [TestClass]
    public class AppWhileTests
    {
        /// <summary>
        /// Verifies that a <c>while</c> loop executes its body the correct number of times.
        /// The test runs a small program that increments a counter and moves the pen; the final
        /// moveto should reflect the last iteration's coordinates.
        /// </summary>
        [TestMethod]
        public void WhileLoop_ExecutesBody()
        {
            var canvas = new IAppCanvas(200,200);
            var interpreter = new AppWhile(canvas);
            var program = "int c = 0\nwhile c < 2\n  moveto (c+1) * 50, 5\n  c = c + 1\nend while";
            interpreter.Run(program);
            Assert.AreEqual(100, canvas.Xpos);
            Assert.AreEqual(5, canvas.Ypos);
        }
    }
}
