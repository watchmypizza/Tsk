using System.Text;

namespace TskLib
{
    internal static class TskEscape
    {
        public static string EscapeString(string value)
        {
            return value
                .Replace("\\", "\\\\")
                .Replace("\"\"\"", "\\\"\"\"");
        }

        public static string UnescapeString(string value)
        {
            return value
                .Replace("\\\"\"\"", "\"\"\"")
                .Replace("\\\\", "\\");
        }
    }
}
