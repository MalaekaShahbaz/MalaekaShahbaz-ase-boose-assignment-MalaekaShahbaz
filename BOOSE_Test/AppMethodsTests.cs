using Microsoft.VisualStudio.TestTools.UnitTesting;
using BooseApp;

namespace BooseApp.Tests
{
    /// <summary>
    /// Tests for method declaration, autocorrection and invocation behavior in the AppMethods interpreter.
    /// </summary>
    [TestClass]
    public class AppMethodsTests
    {
        /// <summary>
        /// Verifies that a method declared as <c>mulMethod</c> can be called using a misspelled name
        /// (<c>mullMethod</c>), that autocorrection runs the method, and that subsequent commands
        /// such as <c>moveto</c> execute without error.
        /// </summary>
        [TestMethod]
        public void CallMethod_AutoCorrectsAndRuns()
        {
            var canvas = new IAppCanvas(300,300);
            var interpreter = new AppMethods(canvas);
            var program = @"
method int mulMethod int one, int two
  mulMethod = one * two
end method
call mullMethod 10 5
moveto 100,100
";
            interpreter.Run(program);
            Assert.AreEqual(100, canvas.Xpos);
            Assert.AreEqual(100, canvas.Ypos);
        }
    }
}
