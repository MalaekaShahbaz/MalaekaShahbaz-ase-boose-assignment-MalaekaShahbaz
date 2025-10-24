using BOOSE;
using Microsoft.VisualBasic;
using System.Diagnostics;

namespace BooseApp
{
    public partial class Form1 : Form

    {
        public ICanvas myCanvas;
        public CommandFactory Factory;
        public StoredProgram Program;
        IParser Parser;

        public Form1()
        {
            InitializeComponent();
            Debug.WriteLine("starting BOOSE.app");
            Debug.WriteLine(AboutBOOSE.about());
            myCanvas = new IAppCanvas(640,480);
            Factory = new AppCommandFactory();
            Program = new StoredProgram(myCanvas);
            Parser = new Parser(Factory, Program);
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }
        
        public string UserInput { get => textBox1.Text ; set => textBox1.Text = value; }
        private void button1_Click(object sender, EventArgs e)
        {
            string userInput = UserInput;
            pictureBox1.Invalidate();
        }

        private void pictureBox1_Click(object sender, EventArgs e)
        {


        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {

        }

        private void pictureBox1_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            Bitmap bmp = (Bitmap)myCanvas.getBitmap();
            Parser.ParseProgram(UserInput);
            Program.Run();
            g.DrawImage(bmp, 0, 0);
        }
    }
}
