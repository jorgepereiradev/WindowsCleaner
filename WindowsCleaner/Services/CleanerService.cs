using System.Diagnostics;
using System.Runtime.InteropServices;
using WindowsCleaner.DTOs;

namespace WindowsCleaner.Services
{
    internal class CleanerService
    {
        [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
        private static extern uint SHEmptyRecycleBin(IntPtr hwnd, string? pszRootPath, uint dwFlags);

        public static void Start()
        {
            Console.Title = "Windows Cleaner Pro";
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            // Configurable target list
            var options = new List<CleanOption>
            {
                new() { Id=1, Name="User Temporary Files", Path = Path.GetTempPath() },
                new() { Id=2, Name="System Temporary Files", Path = @"C:\Windows\Temp", IsSystem = true },
                new() { Id=3, Name="Prefetch (Boot Cache)", Path = @"C:\Windows\Prefetch", IsSystem = true },
                new() { Id=4, Name="Windows Logs (CBS)", Path = @"C:\Windows\Logs\CBS", IsSystem = true },
                new() { Id=5, Name="Windows Error Reports", Path = @"C:\ProgramData\Microsoft\Windows\WER", IsSystem = true },
                new() { Id=6, Name="Recycle Bin", Path = "RECYCLE_BIN" }
            };

            while (true)
            {
                Console.Clear();
                DrawHeader();
                Console.WriteLine(" Select what to clean (Type ID to toggle [x]/[ ]):");
                Console.WriteLine("---------------------------------------------------------------");

                foreach (var opt in options)
                {
                    string check = opt.IsSelected ? "[x]" : "[ ]";
                    string adminBadge = opt.IsSystem ? "(Admin)" : "";
                    Console.ForegroundColor = opt.IsSelected ? ConsoleColor.Green : ConsoleColor.Gray;
                    Console.WriteLine($" {opt.Id}. {check} {opt.Name} {adminBadge}");
                }
                Console.ResetColor();
                Console.WriteLine("---------------------------------------------------------------");
                Console.WriteLine(" [ENTER] Start Cleanup   |   [S] Exit");

                var key = Console.ReadKey(true);

                if (key.Key == ConsoleKey.Enter) break;
                if (key.Key == ConsoleKey.S) return;

                // Toggle logic
                if (char.IsDigit(key.KeyChar))
                {
                    int id = int.Parse(key.KeyChar.ToString());
                    var selected = options.FirstOrDefault(o => o.Id == id);
                    if (selected != null) selected.IsSelected = !selected.IsSelected;
                }
            }

            // Execute cleanup
            Console.Clear();
            Console.WriteLine("Starting cleanup on selected items...\n");

            var sw = new Stopwatch();
            sw.Start();
            long totalBytes = 0;

            foreach (var opt in options.Where(o => o.IsSelected))
            {
                if (opt.Path == "RECYCLE_BIN")
                {
                    // Special Recycle Bin cleanup
                    try
                    {
                        SHEmptyRecycleBin(IntPtr.Zero, null, 0x00000001 | 0x00000002 | 0x00000004);
                        PrintResult(new CleanResult { Category = "Recycle Bin", BytesFreed = 0, ItemsRemoved = 1 });
                    }
                    catch { PrintResult(new CleanResult { Category = "Recycle Bin", Errors = 1 }); }
                }
                else
                {
                    var result = CleanDirectory(opt.Name, opt.Path);
                    totalBytes += result.BytesFreed;
                    PrintResult(result);
                }
            }

            sw.Stop();
            Console.WriteLine($"\nCompleted in {sw.Elapsed.TotalSeconds:F2}s. Total recovered: {FormatBytes(totalBytes)}");
            Console.ReadKey();
        }

        private static CleanResult CleanDirectory(string name, string path)
        {
            var result = new CleanResult { Category = name };
            if (!Directory.Exists(path)) return result;

            try
            {
                var files = Directory.GetFiles(path, "*.*", SearchOption.AllDirectories);
                foreach (var file in files)
                {
                    try
                    {
                        var fi = new FileInfo(file);
                        // SAFETY RULE: Only delete files older than 24h
                        // Prevents breaking active downloads or sessions
                        if (fi.LastWriteTime < DateTime.Now.AddHours(-24))
                        {
                            long size = fi.Length;
                            fi.Delete();
                            result.BytesFreed += size;
                            result.ItemsRemoved++;
                        }
                    }
                    catch { result.Errors++; }
                }
            }
            catch { result.Errors++; }
            return result;
        }

        private static void PrintResult(CleanResult result)
        {
            Console.Write($"{result.Category,-35}");
            if (result.ItemsRemoved > 0)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"OK ({FormatBytes(result.BytesFreed)} freed)");
            }
            else if (result.Errors > 0)
            {
                Console.ForegroundColor = ConsoleColor.Red;
                Console.WriteLine($"Failed/In Use");
            }
            else
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine("Clean/Skipped (Recent)");
            }
            Console.ResetColor();
        }

        private static string FormatBytes(long bytes)
        {
            string[] sizes = ["B", "KB", "MB", "GB", "TB"];
            var len = (double)bytes;
            var order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len /= 1024;
            }
            return $"{len:F2} {sizes[order]}";
        }

        private static void DrawHeader()
        {
            Console.ForegroundColor = ConsoleColor.Cyan;
            Console.WriteLine("=== WINDOWS CLEANER ===");
            Console.ResetColor();
        }
    }
}
