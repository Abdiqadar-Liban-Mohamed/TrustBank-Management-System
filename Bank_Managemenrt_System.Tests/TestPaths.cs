using System;
using System.IO;
using System.Reflection;

namespace Bank_Managemenrt_System.Tests
{
    internal static class TestPaths
    {
        public static string RepoRoot
        {
            get
            {
                var cwd = Directory.GetCurrentDirectory();
                if (IsRepoRoot(cwd))
                    return cwd;

                foreach (var start in new[]
                {
                    AppDomain.CurrentDomain.BaseDirectory,
                    Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location)
                })
                {
                    var dir = start;
                    while (!string.IsNullOrEmpty(dir))
                    {
                        if (IsRepoRoot(dir))
                            return dir;
                        dir = Directory.GetParent(dir)?.FullName;
                    }
                }

                throw new InvalidOperationException("Could not locate Bank_Managemenrt_System.sln from test output directory.");
            }
        }

        private static bool IsRepoRoot(string dir) =>
            File.Exists(Path.Combine(dir, "Bank_Managemenrt_System.sln")) &&
            Directory.Exists(Path.Combine(dir, "website"));
    }
}
