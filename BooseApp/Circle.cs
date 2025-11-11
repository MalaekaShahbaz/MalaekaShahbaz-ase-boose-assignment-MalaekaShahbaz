using BOOSE;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BooseApp
{
    /// <summary>
    /// it declares that public class <see cref="Circle"/> that inherits from <see cref="CommandOneParameter"/> a BOOSE base class.
    /// this shows that <see cref="Circle"/> is a command that takes one parameter (the radius).
    /// it allows the command to integrate into the BOOSE interpreter system.
    /// </summary>
    public class Circle : CommandOneParameter
    {
        private int radius;


        /// <summary>
        /// this is the default constructor. calls the parent class constructor (base()), which initalise basic command set up like (parameter lists, canvas references,etc).
        /// it doesnt take any parameters itself.
        /// </summary>
        public Circle() : base()
        {

        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Circle"/> class with the specified canvas and radius.
        /// </summary>
        /// <remarks>The <see cref="Circle"/> class represents a drawable circle on a canvas. The
        /// specified radius determines the size of the circle.</remarks>
        /// <param name="c">The <see cref="Canvas"/> on which the circle will be drawn.</param>
        /// <param name="radius">The radius of the circle. Must be a positive integer.</param>
        public Circle(Canvas c, int radius) : base(c)
        {
            this.radius = radius;
        }

        /// <summary>
        /// Executes the circle drawing command with the specified radius.
        /// </summary>
        /// <remarks>This method validates the radius parameter and draws a circle on the canvas.  The
        /// radius must be a positive integer. If the radius is not valid, an exception is thrown.</remarks>
        /// <exception cref="CanvasException">Thrown if the radius is not a positive integer or if the radius is specified as a non-integer value.</exception>
        public override void Execute()
        {
            base.Execute();
            if (IsDouble)
                throw new CanvasException("Circle command requires an integer radius");
            radius = Paramsint[0];

            if (radius < 1)
                throw new CanvasException("Circle radius must be non-negative");
            Canvas.Circle(radius, false);
        }
    }
   
}
