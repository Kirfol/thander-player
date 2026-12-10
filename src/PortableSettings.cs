using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

namespace ShadowBird.Player
{
    internal static class PortableSettings
    {
        internal static Dictionary<string, string> Read(string path)
        {
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(path)) return values;
            foreach (string raw in File.ReadLines(path))
            {
                string line = raw.Trim();
                int p = line.IndexOf('=');
                if (p <= 0 || line[0] == ';' || line[0] == '#') continue;
                string key = line.Substring(0, p).Trim();
                string value = line.Substring(p + 1).Trim();
                if (key.Equals("game_dir", StringComparison.OrdinalIgnoreCase) || key.EndsWith("_file", StringComparison.OrdinalIgnoreCase))
                    value = value.Trim('"');
                else
                    value = value.Split(';', '#')[0].Trim();
                values[key] = value;
            }
            return values;
        }

        internal static string Get(Dictionary<string, string> values, string key, string fallback)
        {
            string value;
            return values.TryGetValue(key, out value) ? value : fallback;
        }

        internal static void Set(string path, string key, string value, bool pathValue = false)
        {
            Write(path, Update(File.Exists(path) ? File.ReadAllText(path) : "", key, value, pathValue));
        }

        internal static string Update(string original, string key, string value, bool pathValue)
        {
            string field = pathValue ? @"[^\r\n]*" : @"[^;#\r\n]*?";
            string ending = pathValue ? "" : @"([ \t]*(?:[;#][^\r\n]*)?)";
            var pattern = new Regex(@"^([ \t]*" + Regex.Escape(key) + @"[ \t]*=[ \t]*)" + field + ending + @"(?=\r?$)",
                RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
            if (pattern.IsMatch(original))
                return pattern.Replace(original, m => m.Groups[1].Value + value + (pathValue ? "" : m.Groups[2].Value));
            string nl = original.Contains("\r\n") || original.Length == 0 ? "\r\n" : "\n";
            return original + (original.Length == 0 || original.EndsWith("\n") ? "" : nl) + key + " = " + value + nl;
        }

        internal static void Write(string path, string content)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            bool exists = File.Exists(path);
            byte[] marker = new byte[3];
            if (exists)
            {
                using (var stream = File.OpenRead(path)) stream.Read(marker, 0, marker.Length);
            }
            bool bom = marker[0] == 0xEF && marker[1] == 0xBB && marker[2] == 0xBF;
            try
            {
                File.WriteAllText(temporary, content, new UTF8Encoding(bom));
                if (exists) File.Replace(temporary, path, null);
                else File.Move(temporary, path);
            }
            finally
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        internal static string Resolve(string root, string path)
        {
            return string.IsNullOrWhiteSpace(path) ? "" : Path.GetFullPath(Path.Combine(root, path));
        }

        internal static string ForStorage(string root, string path)
        {
            string prefix = root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(path);
            return full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? full.Substring(prefix.Length) : full;
        }
    }
}
