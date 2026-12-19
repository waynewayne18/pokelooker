namespace Tracker.Core.Tests;

internal static class Sample
{
    public static string Path(string name) => System.IO.Path.Combine(AppContext.BaseDirectory, "Samples", name);
    public static string Read(string name) => File.ReadAllText(Path(name));
}
