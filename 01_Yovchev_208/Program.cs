using System;
using System.Windows.Forms;

namespace _01_Yovchev_208;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainWindow());
    }
}
