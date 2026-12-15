using System.ComponentModel;

namespace build;

public enum DotNetVersion
{
    [Description("net10.0")]
    Net10,

    [Description("net11.0")]
    Net11,
}

public static class DotNetVersionExtensions
{
    public static string DotnetVersionName(this DotNetVersion version) => $"{version.ToString().ToLower()}.0";
}
