using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using BOOSE;
using System.Drawing;

namespace BooseApp
{
    /// <summary>
    /// simple bitmap canvas implimentation of ICanvas from BOOSE
    /// Provides basic drawning methods like moveto, drawto, circle, rect, tri, writetext.
    /// </summary>
    /// <seealso cref="BOOSE.ICanvas"/>
    public class IAppCanvas : ICanvas
    {
        Bitmap CanvasBitmap;
        Graphics g; 
        private int xPos, yPos; //pen position when drawing
        Pen Pen;
        Color bakround_colour = Color.FromArgb(96, 96, 96);

        /// <summary>
        /// initializes a new instance of the <see cref="IAppCanvas"/> class.
        /// </summary>
        /// <param name="xsize">The width of the bitmap in pixels.</param>
        /// <param name="ysize">The height of the bitmap in pixels.</param>
        public IAppCanvas(int xsize, int ysize)
        {
            CanvasBitmap = new Bitmap(xsize, ysize);
            g = Graphics.FromImage(CanvasBitmap);
            Xpos = 100;
            Ypos = 100;
            Pen = new Pen(Color.Black, 4);
            Clear();
        }
        /// <summary>
        /// gets or sets the xpos.
        /// </summary>
        /// <value>
        /// The Xpos.
        /// </value>
        public int Xpos { get => xPos; set => xPos = value; }
      
        /// <summary>
        /// get or sets the ypos.
        /// </summary>
        /// <value>
        /// the Ypos.
        /// </value>
        public int Ypos { get => yPos; set => yPos = value; }

        /// <summary>
        /// Gets or sets the current pen colour. Accepts a <see cref="Color"/> or an ARGB integer.
        /// </summary>
        /// <value>
        /// the pen colour.
        /// </value>
        public object PenColour
        {
            
            get => Pen.Color;
            set
            {
                if (value is Color c)
                {
                    Pen.Color = c;
                }
                else if (value is int argb)
                    Pen.Color = Color.FromArgb(argb);

            }

        }
        /// <summary>
        /// Draws Circle with the specified radius.
        /// </summary>
        /// <param name="radius">Radius in pixel has to be bigger than or equal to 1</param>
        /// <param name="filled">if set to <c>true</c> [filled], else it just draws the outline.</param>
        public void Circle(int radius, bool filled)
        {
            // bounding rectangle for the ellipse
            var rect = new System.Drawing.Rectangle(Xpos - radius, Ypos - radius, radius * 2, radius * 2);

            if (filled)
            {
                using (var brush = new SolidBrush(Pen.Color))
                {
                    g.FillEllipse(brush, rect);
                }
            }
            else
            {
                g.DrawEllipse(Pen, rect);
            }
        }
        /// <summary>
        /// clears the canvas and textbox.
        /// </summary>
        public void Clear()
        {
            g.Clear(Color.White);
        }
        /// <summary>
        /// draws from one point to another.Provides the x and y cordinates ton draw.
        /// </summary>
        /// <param name="x">Target X coordinate.</param>
        /// <param name="y">Target Y coordinate.</param>
        /// <exception cref="NotImplementedException"></exception>
        public void DrawTo(int x, int y)
        {
            g.DrawLine(Pen, Xpos, Ypos, x, y);
            Xpos = x;
            Ypos = y;
            throw new NotImplementedException();
        }
        /// <summary>
        /// gets the bitmap used for rendering.
        /// </summary>
        /// <returns></returns>
        public object getBitmap()
        {
            return CanvasBitmap;
        }
        /// <summary>
        ///  moves the pen point to the specified coordinates without drawing.
        /// </summary>
        /// <param name="x">Provide X coordinate.</param>
        /// <param name="y">Provide Y coordinate.</param>
        public void MoveTo(int x, int y)
        {
            Xpos = x;
            Ypos = y;
        }
        /// <summary>
        /// Draws Rectangle at the current pen position with the specified width and height.
        /// </summary>
        /// <param name="width">the width is measured in pixels, must be bigger than or equal to 1.</param>
        /// <param name="height">the height is measures in pixels,must be bigger than or equal to 1.</param>
        /// <param name="filled">tif set to <c>true</c> [filled], else, draws only the outline.</param>
        public void Rect(int width, int height, bool filled)
        {
            // fully qualify System.Drawing.Rectangle to avoid name collisions with BOOSE.Rectangle
            var rect = new System.Drawing.Rectangle(Xpos, Ypos, width, height);

            if (filled)
            {
                using (var brush = new SolidBrush(Pen.Color))
                {
                    g.FillRectangle(brush, rect);
                }
            }
            else
            {
                g.DrawRectangle(Pen, rect);
            }
        }
     
        /// <summary>
        /// resets the pen position, colour &amp; width to defaults and clears the canvas.
        /// </summary>
        public void Reset()
        {
            Xpos = 100;
            Ypos = 100;
            Pen.Color = Color.Black;
            Pen.Width = 4;
            Clear();

        }

        /// <summary>
        /// sets the specified width.
        /// </summary>
        /// <param name="width">the width.</param>
        /// <param name="height">the height.</param>
        public void Set(int width, int height)
        {
            //throw new NotImplementedException();
            CanvasBitmap = new Bitmap(width, height);
            g = Graphics.FromImage(CanvasBitmap);
        }

        /// <summary>
        /// sets the colour.
        /// </summary>
        /// <param name="red">the red.</param>
        /// <param name="green">the green.</param>
        /// <param name="blue">the blue.</param>
        public void SetColour(int red, int green, int blue)
        {
          Pen.Color = Color.FromArgb(red, green, blue);
        }

    /// <summary>
    /// Draws the triangle using the pen position as the top vertex.
    /// </summary>
    /// <param name="width"></param>
    /// <param name="height"></param>
    /// <exception cref="NotImplementedException"></exception>
        public void Tri(int width, int height)
        {
            Point[] points = new Point[]
            {
                new Point(Xpos + width / 2, Ypos),
                new Point(Xpos, Ypos + height),
                new Point(Xpos +width , Ypos + height),
            };
            g.DrawPolygon(Pen, points);
        }

        /// <summary>
        /// It draws the text at the current pen position using default font.
        /// </summary>
        /// <param name="text">text to draw.</param>
        public void WriteText(string text)
        {
            using (var font = new Font("Arial", 12))
            using (var brush = new SolidBrush(Pen.Color))
            {
                g.DrawString(text, font, brush, Xpos, Ypos);
            }



        }
    }
}
