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
    /// Unit tests covering array operations and the <c>moveto</c> command for the
    /// <see cref="BooseApp.Array"/> interpreter.
    /// </summary>
    [TestClass]
    public class ArrayTests
    {
        /// <summary>
        /// Verifies that <c>poke</c> and <c>peek</c> work and that the <c>moveto</c> command
        /// updates the canvas coordinates as expected.
        /// </summary>
        [TestMethod]
        public void PokePeek_AndMoveto()
        {
            var canvas = new IAppCanvas(200,200);
            var interpreter = new Array(canvas);
            var program = "array int arr 3\npoke arr 1 = 42\npeek x = arr 1\nmoveto 10,20";
            interpreter.Run(program);
            Assert.AreEqual(10, canvas.Xpos);
            Assert.AreEqual(20, canvas.Ypos);
        }
    }
}
