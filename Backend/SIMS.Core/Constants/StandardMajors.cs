namespace SIMS.Core.Constants;

public static class StandardMajors
{
    public const string SoftwareEngineering = "Software Engineering";
    public const string SemiconductorTechnology = "Semiconductor Technology";
    public const string BusinessAdministration = "Business Administration";
    public const string Marketing = "Marketing";
    public const string GraphicDesign = "Graphic Design";

    public static readonly Dictionary<string, string> MajorPrefixes = new()
    {
        { SoftwareEngineering, "SE" },
        { SemiconductorTechnology, "SCT" },
        { BusinessAdministration, "BA" },
        { Marketing, "MKT" },
        { GraphicDesign, "GD" }
    };

    public static string GetPrefix(string major)
    {
        if (MajorPrefixes.TryGetValue(major.Trim(), out var prefix))
        {
            return prefix;
        }
        return "GEN";
    }

    public static readonly string[] All =
    [
        SoftwareEngineering,
        SemiconductorTechnology,
        BusinessAdministration,
        Marketing,
        GraphicDesign
    ];

    public static bool IsValid(string? major)
    {
        if (string.IsNullOrWhiteSpace(major)) return false;
        return All.Contains(major.Trim());
    }
}
