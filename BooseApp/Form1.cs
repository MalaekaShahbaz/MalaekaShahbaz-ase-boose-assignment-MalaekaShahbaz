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
    /// Hosts the program input textbox, a Run button, an error log and a picture box that displays the drawing canvas.
    /// </summary>
    /// <remarks>
    /// The form creates a shared <see cref="ICanvas"/> (via <see cref="CanvasSingleton"/>),
    /// provides an <see cref="AppCommandFactory"/> to the parser and shows concise user-facing
    /// error messages in the error log textbox.
    /// </remarks>
    public partial class Form1 : Form
    {
        /// <summary>
        /// Shared canvas used by interpreters and commands.
        /// </summary>
        public ICanvas myCanvas;

        /// <summary>
        /// Application command factory used by the parser.
        /// </summary>
        public CommandFactory Factory;

        /// <summary>
        /// StoredProgram instance used by the parser/command system.
        /// </summary>
        public StoredProgram Program;

        IParser Parser;

        /// <summary>
        /// Initializes a new instance of the <see cref="Form1"/> class.
        /// Creates canvas and parser/factory instances and writes BOOSE about info to debug output.
        /// </summary>
        public Form1()
        {
            InitializeComponent();
            Debug.WriteLine("starting BOOSE.app");
            Debug.WriteLine(AboutBOOSE.about());

            // also write the about text into the UI error log textbox
            LogError(AboutBOOSE.about());

            // Use singleton canvas
            myCanvas = CanvasSingleton.Instance;
            Factory = new AppCommandFactory();
            Program = new StoredProgram(myCanvas);
            Parser = new Parser(Factory, Program);
        }

        /// <summary>
        /// Handles the form load event and initializes canvas size to match the picture box.
        /// </summary>
        private void Form1_Load(object sender, EventArgs e)
        {
            myCanvas.Set(pictureBox1.Width, pictureBox1.Height);
        }

        /// <summary>
        /// Gets or sets the program text displayed in the main input textbox.
        /// </summary>
        public string UserInput { get => textBox1.Text; set => textBox1.Text = value; }

        /// <summary>
        /// Click handler for the Run button. Selects the appropriate interpreter and runs the program text.
        /// Errors are caught and displayed in the UI error log.
        /// </summary>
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

        /// <summary>
        /// Picture box click handler (no-op by default).
        /// </summary>
        private void pictureBox1_Click(object sender, EventArgs e)
        {
        }

        /// <summary>
        /// Text changed handler for the main input textbox (no-op hook).
        /// </summary>
        private void textBox1_TextChanged(object sender, EventArgs e)
        {
        }

        /// <summary>
        /// Paint handler that draws the canvas backing bitmap into the picture box.
        /// </summary>
        private void pictureBox1_Paint(object sender, PaintEventArgs e)
        {
            var bmp = (Bitmap)myCanvas.getBitmap();
            e.Graphics.DrawImageUnscaled(bmp, 0, 0);
        }

        /// <summary>
        /// Appends a timestamped message to the error log textbox in a thread-safe manner.
        /// </summary>
        /// <param name="message">Message to append to the error log.</param>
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

        /// <summary>
        /// Text changed handler for the error log textbox (no-op hook).
        /// </summary>
        private void textBox2_TextChanged(object sender, EventArgs e)
        {
        }

        /// <summary>
        /// Panel paint handler (no-op hook).
        /// </summary>
        private void panel1_Paint(object sender, PaintEventArgs e)
        {
        }
    }
}
