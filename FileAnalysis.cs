using System.Security.Cryptography;
using System.Text;

namespace Digiwise;

internal static class FileAnalysis
{
    internal static string Run(string root, bool duplicates)
    {
        var ignored = 0;
        if (File.GetAttributes(root).HasFlag(FileAttributes.ReparsePoint))
            throw new IOException("Seleciona uma pasta que não seja uma ligação simbólica.");

        var files = new List<FileInfo>();
        var sizes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        var pending = new Stack<string>();
        pending.Push(root);
        var rootPrefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        while (pending.Count > 0)
        {
            var folder = pending.Pop();
            try
            {
                foreach (var entry in new DirectoryInfo(folder).EnumerateFileSystemInfos())
                {
                    try
                    {
                        if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
                        if (entry is DirectoryInfo)
                        {
                            pending.Push(entry.FullName);
                            continue;
                        }
                        if (entry is not FileInfo file) continue;
                        var length = file.Length;
                        if (duplicates)
                        {
                            if (length > 0) files.Add(file);
                            continue;
                        }
                        var relative = file.FullName.Substring(rootPrefix.Length);
                        var slash = relative.IndexOf(Path.DirectorySeparatorChar);
                        var group = slash < 0 ? "Ficheiros na raiz" : relative.Substring(0, slash) + Path.DirectorySeparatorChar;
                        sizes.TryGetValue(group, out var previous);
                        sizes[group] = previous + length;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { ignored++; }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { ignored++; }
        }

        var output = new StringBuilder().AppendLine(root).AppendLine();
        if (duplicates)
        {
            var groups = 0;
            using var hasher = SHA256.Create();
            foreach (var sameSize in files.GroupBy(f => f.Length).Where(g => g.Count() > 1))
            {
                var hashes = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                foreach (var file in sameSize)
                {
                    try
                    {
                        using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read);
                        if (stream.Length != sameSize.Key) { ignored++; continue; }
                        var hash = BitConverter.ToString(hasher.ComputeHash(stream));
                        if (!hashes.TryGetValue(hash, out var paths)) hashes[hash] = paths = [];
                        paths.Add(file.FullName);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { ignored++; }
                }
                foreach (var matches in hashes.Values.Where(paths => paths.Count > 1))
                {
                    output.AppendLine($"Grupo {++groups} · {sameSize.Key:N0} bytes por ficheiro");
                    foreach (var path in matches) output.AppendLine("  " + path);
                    output.AppendLine();
                }
            }
            if (groups == 0) output.AppendLine("Nenhum grupo de duplicados encontrado.");
        }
        else
        {
            foreach (var pair in sizes.OrderByDescending(pair => pair.Value))
                output.AppendLine($"{pair.Value / 1048576d,14:N2} MB   {pair.Key}");
            output.AppendLine($"Total: {sizes.Values.Sum() / 1048576d:N2} MB");
        }
        if (ignored > 0) output.AppendLine($"Entradas que não puderam ser lidas: {ignored}");
        return output.ToString();
    }
}
