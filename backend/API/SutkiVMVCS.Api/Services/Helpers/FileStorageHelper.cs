namespace SutkiVMVCS.Services.Helpers;

public static class FileStorageHelper
{
    public static void TryDeleteByUrlPrefix(string? urlPath, string uploadRoot, string urlPrefix)
    {
        if (string.IsNullOrEmpty(urlPath) || !urlPath.StartsWith(urlPrefix, StringComparison.Ordinal))
            return;

        var root = Path.GetFullPath(uploadRoot) + Path.DirectorySeparatorChar;
        var relativePath = urlPath[urlPrefix.Length..];
        var diskPath = Path.GetFullPath(Path.Combine(uploadRoot, relativePath));

        if (diskPath.StartsWith(root, StringComparison.Ordinal) && File.Exists(diskPath))
            File.Delete(diskPath);
    }
}