using BOOSE;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BooseApp
{
    /// <summary>
    /// command that moves the current pen position to the specific coordinates on the canvas.
    /// </summary>
    /// <seealso cref="BOOSE.CommandTwoParameters"/>
    /// <remarks>
    /// this class derives from <c>CommandTwoParameters</c> and expects two integer parameters:
    /// the X and Y coordinates. The command validates the parameter types and ranges and throws
    /// user facing <see cref="CanvasException"/> messages for invalid input.
    /// </remarks>
    internal class MoveTo : CommandTwoParameters
     {
        private int x;
        private int y;

        /// <summary>
        /// initializes a new instance of the <see cref="MoveTo"/> class
        /// used by the command factory when creating a command with no returns parameters.
        /// </summary>
        public MoveTo() : base()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="MoveTo"/> class with a canvas and coordinates.
        /// </summary>
        /// <param name="c">Canvas instance to operate on.</param>
        /// <param name="x">Initial X coordinate for the command.</param>
        /// <param name="y">Initial Y coordinate for the command.</param>
        public MoveTo(Canvas c, int x, int y) : base(c)
        {
            this.x = x;
            this.y = y;
        }


        /// <summary>
        /// executes the moveto command
        /// </summary>
        /// <remarks>
        /// The method:
        /// invokes the base execution to ensure parameters are parsed.
        /// rejects the double parameters (floating point) with a <see cref="CanvasException"/>.
        /// reads the integer parameters from the base <c>Paramsint</c> collection.
        /// validates that coordinates must be 0 or more and moves the canvas pen position via <see cref="Canvas.MoveTo(int, int)"/> 
        /// </remarks>
        /// <exception cref="CanvasException">
        /// Thrown when the command was supplied double parameters or when coordinates are negative.
        /// the exception message is intended to to be user facing and displayed in the application's error log
        /// </exception>
        public override void Execute()
        {
            base.Execute();
            if (IsDouble)
                throw new CanvasException("MoveTo command does not support double parameters.");

            x = Paramsint[0];
            y = Paramsint[1];

            if (x < 0 || y < 0)
                throw new CanvasException("MoveTo coordinates must be 0 or more.");

            Canvas.MoveTo(x, y);
        }
    
    }
}
