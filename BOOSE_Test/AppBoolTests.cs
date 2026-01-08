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
    /// Unit tests for the <see cref="AppBool"/> interpreter, verifying boolean write behavior
    /// and that subsequent commands (like <c>moveto</c>) update the canvas as expected.
    /// </summary>
    [TestClass]
    public class AppBoolTests
    {
        /// <summary>
        /// Verifies that a boolean value can be written by the interpreter and that a following
        /// <c>moveto</c> command updates the canvas coordinates.
        /// </summary>
        [TestMethod]
        public void WriteBoolean_AndMoveto()
        {
            var canvas = new IAppCanvas(120,120);
            var interpreter = new AppBool(canvas);
            var program = "boolean a = true\nwrite a\nmoveto 5,6";
            interpreter.Run(program);
            Assert.AreEqual(5, canvas.Xpos);
            Assert.AreEqual(6, canvas.Ypos);
        }
    }
}
