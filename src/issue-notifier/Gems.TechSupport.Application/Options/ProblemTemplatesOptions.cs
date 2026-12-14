namespace Gems.TechSupport.Application.Options;

public class ProblemTemplatesOptions
{
    public const string ConfigurationSection = "AutoCompletedOptions";
    public required List<KeySolutionParametersPair<string, string>> Templates { get; init; }
    public string UnPublicComment { get; init; } = string.Empty;
    public string TimeEntry { get; init; } = string.Empty;
}
public class KeySolutionParametersPair<TKey, TValue>
{
    public required TKey Key { get; set; }
    public required TValue SolutionParameters { get; set; }
}
