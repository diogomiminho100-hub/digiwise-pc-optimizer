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
        while (pending.TryPop(out var folder))
        {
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
                        var relative = Path.GetRelativePath(root, file.FullName);
                        var slash = relative.IndexOf(Path.DirectorySeparatorChar);
                        var group = slash < 0 ? "Ficheiros na raiz" : relative[..slash] + Path.DirectorySeparatorChar;
                        sizes[group] = sizes.GetValueOrDefault(group) + length;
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
            foreach (var sameSize in files.GroupBy(f => f.Length).Where(g => g.Count() > 1))
            {
                var hashes = new Dictionary<string, List<string>>(StringComparer.Ordinal);
                foreach (var file in sameSize)
                {
                    try
                    {
                        using var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read);
                        if (stream.Length != sameSize.Key) { ignored++; continue; }
                        var hash = Convert.ToHexString(SHA256.HashData(stream));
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
            foreach (var (name, length) in sizes.OrderByDescending(pair => pair.Value))
                output.AppendLine($"{length / 1048576d,14:N2} MB   {name}");
            output.AppendLine($"Total: {sizes.Values.Sum() / 1048576d:N2} MB");
        }
        if (ignored > 0) output.AppendLine($"Entradas que não puderam ser lidas: {ignored}");
        return output.ToString();
    }
}
