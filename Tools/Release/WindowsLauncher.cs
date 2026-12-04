using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows.Forms;

internal static class WindowsLauncher
{
    [STAThread]
    private static int Main(string[] args)
    {
        string gameDirectory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Juego");
        string game = Path.Combine(gameDirectory, "SCRAP.exe");
        try
        {
            if (!File.Exists(game))
            {
                MessageBox.Show("Extrae todos los archivos del ZIP antes de abrir SCRAP.", "SCRAP", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 1;
            }

            var command = new StringBuilder("-force-d3d12");
            foreach (string arg in args)
                command.Append(' ').Append(Quote(arg));

            using (Process process = Process.Start(new ProcessStartInfo(game, command.ToString())
            {
                UseShellExecute = false,
                WorkingDirectory = gameDirectory
            }))
            {
                process.WaitForExit();
                return process.ExitCode;
            }
        }
        catch (Exception error)
        {
            MessageBox.Show("No se pudo iniciar SCRAP. " + error.Message, "SCRAP", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    // Preserve quotes and backslashes when forwarding Windows command-line arguments.
    private static string Quote(string value)
    {
        var escaped = new StringBuilder("\"");
        int slashes = 0;
        foreach (char character in value)
        {
            if (character == '\\')
            {
                slashes++;
                continue;
            }

            escaped.Append('\\', character == '"' ? slashes * 2 + 1 : slashes);
            escaped.Append(character);
            slashes = 0;
        }
        return escaped.Append('\\', slashes * 2).Append('"').ToString();
    }
}
