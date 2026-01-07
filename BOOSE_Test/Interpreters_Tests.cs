using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using BooseApp;
using System.Drawing;
using BOOSE;

namespace BooseApp.Tests
{
    [TestClass]
    public class Interpreters_Tests
    {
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
