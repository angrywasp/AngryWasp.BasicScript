using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace AngryWasp.BasicScript.App
{
    public class ExternalTool
    {
        private static string ResolveFileName(string fileName, bool keepExtension) => keepExtension ? Path.GetFileName(fileName) : Path.GetFileNameWithoutExtension(fileName);

        private static string ResolvePath(string fileName)
        {
            if (File.Exists(fileName)) return Path.GetFullPath(fileName);

            bool checkExtension = Path.HasExtension(fileName);

            var pathVar = Environment.GetEnvironmentVariable("PATH");
            if (string.IsNullOrWhiteSpace(pathVar))
                return null;

            var paths = pathVar.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (var p in paths)
            {
                if (string.IsNullOrEmpty(p))
                    continue;

                if (!Directory.Exists(p))
                    continue;

                var f = Directory.GetFiles(p).FirstOrDefault(x => ResolveFileName(x, checkExtension) == fileName);

                if (f != null)
                    return f;
            }

            return null;
        }

        public static int Run(string command, string arguments, string envVar = null)
        {
            command = ResolvePath(command);

            if (string.IsNullOrEmpty(command))
                throw new ArgumentException("Could not find process to start");

            var processInfo = new ProcessStartInfo
            {
                Arguments = arguments,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                ErrorDialog = false,
                FileName = command,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                RedirectStandardInput = true,
            };

            using (var process = new Process() { StartInfo = processInfo })
            {
                var outputBuilder = new StringBuilder();

                process.OutputDataReceived += (sender, args) =>
                {
                    if (string.IsNullOrEmpty(args.Data))
                        return;

                    if (envVar == null)
                    {
                        Console.WriteLine(args.Data);
                        return;
                    }

                    outputBuilder.AppendLine(args.Data);
                };

                process.ErrorDataReceived += (sender, args) =>
                {
                    if (string.IsNullOrEmpty(args.Data))
                        return;

                    Console.WriteLine(args.Data);
                };

                process.Start();

                Task.Run(() =>
                {
                    while (!process.HasExited)
                    {
                        if (Console.KeyAvailable)
                        {
                            ConsoleKeyInfo keyInfo = Console.ReadKey(true);

                            if (keyInfo.Key == ConsoleKey.Enter)
                                process.StandardInput.Write(Environment.NewLine);
                            else
                                process.StandardInput.Write(keyInfo.KeyChar);
                                
                            process.StandardInput.Flush();
                        }

                        Thread.Sleep(10);
                    }
                });

                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                process.WaitForExit();

                if (envVar != null)
                    Environment.SetEnvironmentVariable(envVar, outputBuilder.ToString());

                return process.ExitCode;
            }
        }
    }
}
