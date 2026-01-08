using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using BooseApp;
using System.Drawing;
using BOOSE;

namespace BooseApp.Tests
{
    /// <summary>
    /// Collection of integration-style unit tests that exercise the various interpreter
    /// implementations provided by the BooseApp project.
    /// </summary>
    /// <remarks>
    /// Each test creates an <see cref="IAppCanvas"/> and a specific interpreter, runs a small
    /// program snippet and asserts the canvas final state (pen position, colour, etc.) or that
    /// commands execute without throwing. These tests validate interoperability between the
    /// interpreters and the application canvas implementation.
    /// </remarks>
    [TestClass]
    public class Interpreters_Tests
    {
        /// <summary>
        /// Verifies that the integer interpreter (<see cref="AppInt"/>) correctly processes
        /// <c>moveto</c> and <c>pen</c> commands and updates the canvas position and pen colour.
        /// </summary>
        [TestMethod]
        public void AppInt_MovetoAndPen_UpdatesCanvas()
        {
            var canvas = new IAppCanvas(200,200);
            var interpreter = new AppInt(canvas);

            var program = @"
                moveto 123,45
                pen 10,20,30
            ";

            interpreter.Run(program);

            Assert.AreEqual(123, canvas.Xpos);
            Assert.AreEqual(45, canvas.Ypos);
            Assert.IsInstanceOfType(canvas.PenColour, typeof(Color));
            Assert.AreEqual(Color.FromArgb(10,20,30), (Color)canvas.PenColour);
        }

        /// <summary>
        /// Verifies that the real-number interpreter (<see cref="AppReal"/>) rounds coordinates
        /// when executing a <c>moveto</c> with fractional values.
        /// </summary>
        [TestMethod]
        public void AppReal_Moveto_RoundsCoordinates()
        {
            var canvas = new IAppCanvas(200,200);
            var interpreter = new AppReal(canvas);

            var program = "moveto 10.6,20.4";

            interpreter.Run(program);

            Assert.AreEqual(11, canvas.Xpos); // rounded
            Assert.AreEqual(20, canvas.Ypos);
        }

        /// <summary>
        /// Verifies that the <see cref="AppFor"/> interpreter executes a <c>for</c> loop and that
        /// the final <c>moveto</c> reflects the last iteration.
        /// </summary>
        [TestMethod]
        public void AppFor_Loop_ExecutesLastMoveto()
        {
            var canvas = new IAppCanvas(200,200);
            var interpreter = new AppFor(canvas);

            var program = @"
                for i = 1 to 3
                  moveto i * 10, 0
                end for
            ";

            interpreter.Run(program);

            Assert.AreEqual(30, canvas.Xpos);
            Assert.AreEqual(0, canvas.Ypos);
        }

        /// <summary>
        /// Verifies that the <see cref="AppWhile"/> interpreter executes the body of a
        /// <c>while</c> loop the correct number of times and updates the canvas accordingly.
        /// </summary>
        [TestMethod]
        public void AppWhile_Loop_ExecutesBody()
        {
            var canvas = new IAppCanvas(200,200);
            var interpreter = new AppWhile(canvas);

            var program = @"
                int c = 0
                while c < 2
                  moveto (c+1) * 50, 5
                  c = c + 1
                end while
            ";

            interpreter.Run(program);

            Assert.AreEqual(100, canvas.Xpos);
            Assert.AreEqual(5, canvas.Ypos);
        }

        /// <summary>
        /// Verifies that method definitions and calls via <see cref="AppMethods"/> execute
        /// without exception (including minor name autocorrection) and that subsequent commands run.
        /// </summary>
        [TestMethod]
        public void AppMethods_CallAndWrite_NoExceptionAndMovetoWorks()
        {
            var canvas = new IAppCanvas(300,300);
            var interpreter = new AppMethods(canvas);

            var program = @"
                method int mulMethod int one, int two
                  mulMethod = one * two
                end method
                int global = 55
                call mullMethod 10 5
                moveto 100,100
            ";

            // should auto-correct mullMethod -> mulMethod, execute and then moveto
            interpreter.Run(program);

            Assert.AreEqual(100, canvas.Xpos);
            Assert.AreEqual(100, canvas.Ypos);
        }

        /// <summary>
        /// Verifies <c>array</c>, <c>poke</c> and <c>peek</c> operations in the <see cref="Array"/>
        /// interpreter and that a following <c>moveto</c> updates the canvas.
        /// </summary>
        [TestMethod]
        public void Array_PokePeek_NoExceptionAndMoveto()
        {
            var canvas = new IAppCanvas(200,200);
            var interpreter = new Array(canvas);

            var program = @"
                array int arr 3
                poke arr 1 = 42
                peek x = arr 1
                moveto 10,20
            ";

            interpreter.Run(program);

            Assert.AreEqual(10, canvas.Xpos);
            Assert.AreEqual(20, canvas.Ypos);
        }

        /// <summary>
        /// Verifies that the boolean interpreter (<see cref="AppBool"/>) can write a boolean
        /// value and that subsequent drawing commands (like <c>moveto</c>) still execute.
        /// </summary>
        [TestMethod]
        public void AppBool_Write_AndMoveto()
        {
            var canvas = new IAppCanvas(120,120);
            var interpreter = new AppBool(canvas);

            var program = @"
                boolean a = true
                write a
                moveto 5,6
            ";

            interpreter.Run(program);

            Assert.AreEqual(5, canvas.Xpos);
            Assert.AreEqual(6, canvas.Ypos);
        }

        /// <summary>
        /// Verifies that the application command factory (<see cref="AppCommandFactory"/>)
        /// returns concrete command implementations for common command names.
        /// </summary>
        [TestMethod]
        public void AppCommandFactory_Returns_AppCommands()
        {
            var factory = new AppCommandFactory();

            var c1 = factory.MakeCommand("circle");
            Assert.IsNotNull(c1);
            Assert.IsInstanceOfType(c1, typeof(ICommand));

            var c2 = factory.MakeCommand("rect");
            Assert.IsNotNull(c2);
            Assert.IsInstanceOfType(c2, typeof(ICommand));

            var c3 = factory.MakeCommand("moveto");
            Assert.IsNotNull(c3);
            Assert.IsInstanceOfType(c3, typeof(ICommand));
        }
    }
}
