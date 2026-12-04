namespace CutTheRope.Linux;

public static class PathUtils
{
    public static string? SearchInPath(string executable)
    {
        return (Environment.GetEnvironmentVariable("PATH")?.Split(":") ?? [])
            .SelectMany(pathEntry =>
            {
                try
                {
                    return Directory.EnumerateFiles(pathEntry);
                }
                catch (DirectoryNotFoundException)
                {
                    return [];
                }
            })
            .Where(entry => Path.GetFileName(entry) == executable)
            .Where(file =>
            {
                var permissions = File.GetUnixFileMode(file);
                return (permissions & UnixFileMode.OtherExecute) != 0;
            })
            .FirstOrDefault();
    }
}