using BOOSE;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BooseApp
{
    /// <summary>
    /// Command that draws the Rectangle on the <see cref="Canvas"/>
    /// validates two integer parameters (width, height) and throws user facing <see cref="CanvasException"/>
    /// for invalid input.
    /// </summary>
    /// <remarks>
    /// this class derives from <see cref="CommandTwoParameters"/> and is intended to be created by 
    /// <see cref="AppCommandFactory"/> when the parser encounters the "rect" command.
    /// </remarks>
    internal class Rectangle : CommandTwoParameters
    {

        private int width;
        private int height;

        /// <summary>
        /// initializes a new instance of the <see cref="Rectangle"/> class.
        /// its used by the factory when creating a command instance with no runtime parameters.
        /// </summary>
        public Rectangle() : base()
        {
        }

        /// <summary>
        /// initializes a new instance of the <see cref="Rectangle"/> class with a canvas size.
        /// </summary>
        /// <param name="c">canvas instance is used to draw the rectangle.</param>
        /// <param name="width">initial rectangle width in pixels.</param>
        /// <param name="height">initial rectangle height in pixels.</param>
        public Rectangle(Canvas c, int width, int height) : base(c)
        {
            this.width = width;
            this.height = height;
        }

        /// <summary>
        /// execute the rect command: validate parameters and draw an unfilled rectangle. 
        /// using <see cref="Canvas.Rect(int, int, bool)"/>
        /// </summary>
        /// <exception cref="CanvasException">
        /// thrown when the command is supplied double parameters or when the width/height are not bigger than zero.
        /// Messages are intended to be user friendly and displayed in the application's error log.
        /// </exception>
        public override void Execute()
        {
            base.Execute();

            if (IsDouble)
                throw new CanvasException("Rectangle command does not support parameters");
          
            width = Paramsint[0];
            height = Paramsint[1];

            if (width < 1 || height < 1)
                throw new CanvasException("Rectangle width and height must be more than 0");

            Canvas.Rect(width, height, false);
        }
    }



}
