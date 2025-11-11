using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using BooseApp;
using System.Drawing;
using BOOSE;

namespace BooseApp.Tests
{
    [TestClass]
    public class IAppCanvasTests
    {
        [TestMethod]
        public void MoveTo_Updates_Xpos_And_Ypos()
        {
            var canvas = new IAppCanvas(200, 200);

            canvas.MoveTo(100, 150);

            Assert.AreEqual(100, canvas.Xpos, "Xpos should be updated by MoveTo");
            Assert.AreEqual(150, canvas.Ypos, "Ypos should be updated by MoveTo");
        }

        [TestMethod]
        public void DrawTo_Updates_Xpos_And_Ypos_EvenIfMethodThrows()
        {
            var canvas = new IAppCanvas(200, 200);

            // ensure a known start position
            canvas.MoveTo(10, 10);

            try
            {
                // DrawTo may throw (existing implementation throws NotImplementedException after updating state).
                canvas.DrawTo(50, 60);
            }
            catch (NotImplementedException)
            {
                // swallow; we only care about state change
            }

            Assert.AreEqual(50, canvas.Xpos, "Xpos should be updated by DrawTo");
            Assert.AreEqual(60, canvas.Ypos, "Ypos should be updated by DrawTo");
        }

        [TestMethod]
        public void MultilineProgram_Sequence_Produces_Expected_FinalState()
        {
            // This test simulates a multiline program by invoking canvas methods directly.
            // If you later expose Parser + StoredProgram for testing, replace these direct calls
            // with end-to-end parser/program execution.
            var canvas = new IAppCanvas(400, 400);

            // Simulate program:
            // moveto 100,100
            // pen 0,255,0
            // circle 50
            // pen 255,0,0
            // moveto 150,50
            // rect 50,100
            canvas.MoveTo(100, 100);
            canvas.SetColour(0, 255, 0);
            canvas.Circle(50, filled: true);
            canvas.SetColour(255, 0, 0);
            canvas.MoveTo(150, 50);
            canvas.Rect(50, 100, filled: false);

            // Verify final pen position equals last moveto
            Assert.AreEqual(150, canvas.Xpos, "Final Xpos should match last moveto");
            Assert.AreEqual(50, canvas.Ypos, "Final Ypos should match last moveto");

            // Backing bitmap should exist and keep the configured size
            var bmp = canvas.getBitmap() as Bitmap;
            Assert.IsNotNull(bmp, "Backing bitmap should not be null");
            Assert.AreEqual(400, bmp.Width, "Bitmap width should match canvas size");
            Assert.AreEqual(400, bmp.Height, "Bitmap height should match canvas size");
        }
    }
}
