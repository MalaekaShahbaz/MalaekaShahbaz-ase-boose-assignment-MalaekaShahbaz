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
        private TextBox txtProgram;


        /// <summary>
        /// Initializes a new instance of the <see cref="Form1"/> class.
        /// Creates canvas and parser/factory instances amd writes BOOSE about info to the debug output and error log.
        /// </summary>
        public Form1()
        {
            InitializeComponent();
            Debug.WriteLine("starting BOOSE.app");
            Debug.WriteLine(AboutBOOSE.about());

            //Create canvas with initial size, will be resized on load.
            myCanvas = new IAppCanvas(1178, 719);
            Factory = new AppCommandFactory();
            Program = new StoredProgram(myCanvas);
            Parser = new Parser(Factory, Program);
          
            var info = AboutBOOSE.about();
            Debug.WriteLine(info);
            // if txtErrors != null) txtErrors.AppendText(info + Environment.NewLine);
        }


        /// <summary>
        /// Form Load handler. Resizes the canvas to the Picture box size and sets an example program in the input box.
        /// </summary>
        /// <param name="sender">the event source (the form).</param>
        /// <param name="e">Even arguments - <see cref="EventArgs"/></param>
        private void Form1_Load(object sender, EventArgs e)
        {
            myCanvas.Set(pictureBox1.Width, pictureBox1.Height);

        }

        public string UserInput { get => textBox1.Text; set => textBox1.Text = value; }
        private void button1_Click(object sender, EventArgs e)
        {
            myCanvas.Reset();
            string userInput = UserInput;
            try
            {
                // parse and run the program — capture any exceptions and show them in the error log
                Parser.ParseProgram(userInput);
                Program.Run();
            }
            catch (Exception ex)
            {
                // Log a short message and the full details (stack trace) to the error box and Debug output
                LogError($"Error: {ex.Message}");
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
