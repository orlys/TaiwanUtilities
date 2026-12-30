namespace Site.Builder;

internal static class Program
{
    private const string Usage = "用法：Site.Builder <repo 根目錄> <輸出目錄>（輸出目錄必須在 repo 根目錄底下）";

    private static int Main(string[] arguments)
    {
        if (arguments.Length is not 2)
        {
            Console.Error.WriteLine(Usage);

            return 2;
        }

        var root = Path.TrimEndingDirectorySeparator(Path.GetFullPath(arguments[0]));
        var output = Path.TrimEndingDirectorySeparator(Path.GetFullPath(arguments[1]));

        // 輸出目錄會被清空，所以必須嚴格在 repo 根目錄底下
        if (output.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal) is false)
        {
            Console.Error.WriteLine(Usage);

            return 2;
        }

        return SiteBuild.Run(root, output, Console.Out, TimeProvider.System);
    }
}
