using System;
using System.Windows.Forms;

namespace BooseApp
{
    /// <summary>
    /// The <see cref="Program"/> class serves as the main entry point for the BooseApp application.
    /// </summary>
    /// <remarks>
    /// This class contains the <see cref="Main"/> method, which initializes the application settings
    /// and launches the main form (<see cref="Form1"/>).  
    /// Being declared as <c>static</c>, it cannot be instantiated and is only used to start the program.
    /// </remarks>
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the BooseApp Windows Forms application.
        /// </summary>
        /// <remarks>
        /// <para>
        /// This method performs two key actions:
        /// </para>
        /// <list type="number">
        ///   <item>
        ///     <description>
        ///     Calls <see cref="ApplicationConfiguration.Initialize"/> to set up application-wide
        ///     configurations such as high DPI awareness, default fonts, and visual styles.
        ///     </description>
        ///   </item>
        ///   <item>
        ///     <description>
        ///     Starts the main application message loop by creating and running a new instance of
        ///     <see cref="Form1"/>, which acts as the main window of the program.
        ///     </description>
        ///   </item>
        /// </list>
        /// <para>
        /// The <see cref="STAThreadAttribute"/> ensures that the COM threading model for the application
        /// is set to single-threaded apartment (STA), which is required for Windows Forms and WPF
        /// applications that interact with UI components.
        /// </para>
        /// </remarks>
        [STAThread]
        static void Main()
        {
            // Initializes application settings (e.g., DPI, default font, and visual styles)
            ApplicationConfiguration.Initialize();

            // Starts the application and opens the main user interface (Form1)
            Application.Run(new Form1());
        }
    }
}
