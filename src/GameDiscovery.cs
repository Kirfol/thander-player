using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Xml;

namespace ShadowBird.Player
{
    internal static class GameDiscovery
    {
        internal const string Executable = "game_scarlett_master.exe";
        internal const string TitleId = "7952987A";

        static readonly HashSet<string> Skip = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "$Recycle.Bin", "System Volume Information", "Windows", "Windows.old", "node_modules", ".git"
        };

        internal static bool HasSupportedManifest(string exe)
        {
            if (!string.Equals(Path.GetFileName(exe), Executable, StringComparison.OrdinalIgnoreCase)) return false;
            try
            {
                var path = Path.Combine(Path.GetDirectoryName(exe), "MicrosoftGame.config");
                using (var stream = File.OpenRead(path))
                using (var reader = XmlReader.Create(stream, new XmlReaderSettings {
                    DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 262144
                }))
                {
                    while (reader.Read())
                        if (reader.NodeType == XmlNodeType.Element && reader.Depth == 1 && reader.LocalName == "TitleId")
                            return string.Equals(reader.ReadElementContentAsString().Trim(), TitleId, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (XmlException) { }
            return false;
        }

        static bool IsX64Executable(string path)
        {
            try
            {
                using (var file = File.OpenRead(path))
                using (var reader = new BinaryReader(file))
                {
                    if (file.Length < 64 || reader.ReadUInt16() != 0x5A4D) return false;
                    file.Position = 60;
                    int header = reader.ReadInt32();
                    if (header < 64 || header > file.Length - 6) return false;
                    file.Position = header;
                    return reader.ReadUInt32() == 0x00004550 && reader.ReadUInt16() == 0x8664;
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return false;
        }

        internal static IEnumerable<string> LocalDrives()
        {
            foreach (var drive in DriveInfo.GetDrives())
                if ((drive.DriveType == DriveType.Fixed || drive.DriveType == DriveType.Removable) && drive.IsReady)
                    yield return drive.RootDirectory.FullName;
        }

        internal static IEnumerable<string> PriorityRoots(string package, IEnumerable<string> disks)
        {
            yield return package;
            foreach (var disk in disks)
                foreach (var folder in new[] { "Games", "XboxGames", "SteamLibrary", "Rockstar Games" })
                    yield return Path.Combine(disk, folder);
            yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            if (desktop.Length != 0) yield return desktop;
            yield return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Rockstar Games");
        }

        // Quick pass over common locations, then inspect other local folders.
        // Reparse points are skipped to avoid junction loops and network redirects.
        internal static void Scan(
            IEnumerable<string> preferred, IEnumerable<string> disks, CancellationToken cancel, Func<string, bool> onMatch)
        {
            var matched = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool Found(string path) { return !matched.Add(path) || onMatch(path); }
            if (Walk(preferred, 4, cancel, Found)) Walk(disks, int.MaxValue, cancel, Found);
        }

        static bool Walk(IEnumerable<string> startingPoints, int depth, CancellationToken cancel, Func<string, bool> onMatch)
        {
            var pending = new Stack<Tuple<string, int>>(startingPoints.Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(path => !path.StartsWith(@"\\", StringComparison.Ordinal)).Reverse().Select(path => Tuple.Create(path, 0)));
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            while (pending.Count != 0)
            {
                cancel.ThrowIfCancellationRequested();
                var next = pending.Pop();
                var folder = next.Item1;
                if (!visited.Add(folder)) continue;
                try
                {
                    if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) != 0) continue;
                    string exe = Path.Combine(folder, Executable);
                    if (File.Exists(exe) && HasSupportedManifest(exe) && IsX64Executable(exe) && !onMatch(exe))
                        return false;
                    if (next.Item2 >= depth) continue;
                    foreach (var subfolder in Directory.EnumerateDirectories(folder))
                    {
                        cancel.ThrowIfCancellationRequested();
                        if (!Skip.Contains(Path.GetFileName(subfolder))) pending.Push(Tuple.Create(subfolder, next.Item2 + 1));
                    }
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            return true;
        }
    }
}
