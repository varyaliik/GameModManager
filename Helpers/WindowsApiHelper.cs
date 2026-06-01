using System.Runtime.InteropServices;
using System.Text;

namespace GameModManager.Helpers
{
    public static class WindowsApiHelper
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern int GetShortPathName(string longPath, StringBuilder shortPath, int bufferSize);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern int GetLongPathName(string shortPath, StringBuilder longPath, int bufferSize);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern int GetOEMCP();

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern int GetACP();

        public static string GetShortPath(string path)
        {
            var sb = new StringBuilder(255);
            int result = GetShortPathName(path, sb, sb.Capacity);
            return result > 0 ? sb.ToString() : path;
        }

        public static string GetLongPath(string path)
        {
            var sb = new StringBuilder(255);
            int result = GetLongPathName(path, sb, sb.Capacity);
            return result > 0 ? sb.ToString() : path;
        }

        public static int SystemOEMCP => GetOEMCP();
        public static int SystemACP => GetACP();
    }
}
