using BOOSE;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BooseApp
{
    /// <summary>
    /// Command that draws an outlined circle on the application's canvas.
    /// </summary>
    /// <remarks>
    /// <see cref="Circle"/> derives from <see cref="CommandOneParameter"/>, so it expects a single
    /// integer parameter: the circle radius. The command integrates with the BOOSE parser/command
    /// factory and uses the base class to parse and validate parameters before execution.
    /// </remarks>
    public class Circle : CommandOneParameter
    {
        private int radius;

        /// <summary>
        /// Initializes a new instance of the <see cref="Circle"/> command.
        /// </summary>
        /// <remarks>
        /// This default constructor is used by the command factory when the command is created
        /// without pre-specified parameters. Parameter parsing occurs in <see cref="Execute"/>.
        /// </remarks>
        public Circle() : base()
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Circle"/> command with a canvas and radius.
        /// </summary>
        /// <param name="c">Canvas instance used to draw the circle.</param>
        /// <param name="radius">Initial radius for the command.</param>
        public Circle(Canvas c, int radius) : base(c)
        {
            this.radius = radius;
        }

        /// <summary>
        /// Executes the circle command.
        /// </summary>
        /// <remarks>
        /// - Invokes <see cref="CommandOneParameter.Execute"/> to ensure parameters are parsed.
        /// - Rejects double (floating-point) parameters (the interpreter surface for this command
        ///   is integer-only) by throwing a <see cref="CanvasException"/>.
        /// - Reads the radius from the parsed integer parameter collection (<c>Paramsint[0]</c>).
        /// - Validates that the radius is positive and draws an outlined circle via
        ///   <see cref="Canvas.Circle(int,bool)"/> (filled flag: <c>false</c>).
        /// </remarks>
        /// <exception cref="CanvasException">
        /// Thrown when the command receives a double parameter or when the radius is less than 1.
        /// The message is intended to be user-facing and displayed by the UI's error log.
        /// </exception>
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
