using BOOSE;
using System;
using Microsoft.VisualBasic;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace BooseApp
{
    /// <summary>
    /// Main application form for the BOOSE interpreter UI.
    /// HOSTS the program in out textbox, a run button, an error log and a picture box that dispalyes the drawing canvas.
    /// </summary>
    /// <remarks>
    /// the form creates as <see cref="IAppCanvas"/>, provides an <see cref="AppCommandFactory"/> to the parser and displayes concise
    /// user facing error messages in <see cref="txtErrors"/>
    /// </remarks>
    public partial class Form1 : Form

    {
        public ICanvas myCanvas;
        public CommandFactory Factory;
        public StoredProgram Program;
        IParser Parser;

        /// <summary>
        /// Initializes a new instance of the <see cref="Form1"/> class.
        /// Creates canvas and parser/factory instances amd writes BOOSE about info to the debug output and error log.
        /// </summary>
        public Form1()
        {
            InitializeComponent();
            Debug.WriteLine("starting BOOSE.app");
            Debug.WriteLine(AboutBOOSE.about());

            // Use singleton canvas
            myCanvas = CanvasSingleton.Instance;
            Factory = new AppCommandFactory();
            Program = new StoredProgram(myCanvas);
            Parser = new Parser(Factory, Program);
        }


        private void Form1_Load(object sender, EventArgs e)
        {
            myCanvas.Set(pictureBox1.Width, pictureBox1.Height);
        }

        public string UserInput { get => textBox1.Text; set => textBox1.Text = value; }
        private void button1_Click(object sender, EventArgs e)
        {
            // clear visual canvas and error log before running new commands
            myCanvas.Reset();
            textBox2.Clear();

            var programText = UserInput ?? string.Empty;

            try
            {
                // Choose interpreter by feature-detection (most specific -> fallback)
                IInterpreter interpreter;

                if (Regex.IsMatch(programText, @"\b(array|poke|peek)\b", RegexOptions.IgnoreCase))
                {
                    interpreter = new Array(myCanvas);
                }
                // If program defines/uses methods or calls them, use AppMethods
                else if (Regex.IsMatch(programText, @"\b(method|call)\b", RegexOptions.IgnoreCase))
                {
                    interpreter = new AppMethods(myCanvas);
                }
                else if (Regex.IsMatch(programText, @"\bfor\b", RegexOptions.IgnoreCase))
                {
                    interpreter = new AppFor(myCanvas);
                }
                else if (Regex.IsMatch(programText, @"\bwhile\b", RegexOptions.IgnoreCase))
                {
                    interpreter = new AppWhile(myCanvas);
                }
                else if (Regex.IsMatch(programText, @"\bif\b", RegexOptions.IgnoreCase))
                {
                    interpreter = new Applfs(myCanvas);
                }
                else if (Regex.IsMatch(programText, @"\b(boolean|true|false)\b|&&|\|\||!", RegexOptions.IgnoreCase))
                {
                    interpreter = new AppBool(myCanvas);
                }
                else if (Regex.IsMatch(programText, @"\breal\b|\bwrite\b|\d+\.\d+", RegexOptions.IgnoreCase))
                {
                    interpreter = new AppReal(myCanvas);
                }
                else
                {
                    // fallback to integer interpreter
                    interpreter = new AppInt(myCanvas);
                }

                // Run the selected interpreter
                interpreter.Run(programText);
            }
            catch (Exception ex)
            {
                LogError($"Error ({ex.GetType().Name}): {ex.Message}");
                LogError(ex.ToString());
                Debug.WriteLine(ex.ToString());
            }
            finally
            {
                pictureBox1.Invalidate();
            }
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
        }

        private void pictureBox1_Paint(object sender, PaintEventArgs e)
        {
            var bmp = (Bitmap)myCanvas.getBitmap();
            e.Graphics.DrawImageUnscaled(bmp, 0, 0);
        }

        private void LogError(string message)
        {
            if (textBox2 == null)
                return;

            if (textBox2.InvokeRequired)
            {
                textBox2.Invoke(new Action(() => LogError(message)));
                return;
            }

            var timestamp = DateTime.Now.ToString("HH:mm:ss");
            textBox2.AppendText($"{timestamp} - {message}{Environment.NewLine}");
        }

        private void textBox2_TextChanged(object sender, EventArgs e)
        {
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {
        }
    }
}
