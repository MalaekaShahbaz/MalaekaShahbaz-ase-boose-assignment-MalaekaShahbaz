using BOOSE;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BooseApp
{
    public class Circle : CommandOneParameter
    {
        private int radius;

        public Circle() : base()
        {

        }
        public Circle(Canvas c, int radius) : base(c)
        {
            this.radius = radius;
        }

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
