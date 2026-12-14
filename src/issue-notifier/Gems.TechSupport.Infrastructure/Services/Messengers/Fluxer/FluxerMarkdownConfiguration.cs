using Ganss.Xss;
using ReverseMarkdown;

namespace Gems.TechSupport.Infrastructure.Services.Messengers.Fluxer;

internal static class FluxerMarkdownConfiguration
{
    private static readonly HtmlSanitizer _sanitizer;
    private static readonly Converter _converter;

    private static readonly HashSet<string> _allowedTags = new()
    {
        "b", "strong", "i", "em", "u", "ins", "s", "strike", "del", "code", "pre", "a", "blockquote"
    };

    private static readonly HashSet<string> _allowedAttributes = new()
    {
        "href", "class"
    };
    private static Dictionary<string, string> _customReplaces = new()
    {
        ["u"] = "__",
        ["ins"] = "__"
    };


    static FluxerMarkdownConfiguration()
    {
        var options = new HtmlSanitizerOptions
        {
            AllowedTags = _allowedTags.ToHashSet(),
            AllowedAttributes = _allowedAttributes.ToHashSet()
        };
        _sanitizer = new HtmlSanitizer(options);
        _sanitizer.KeepChildNodes = true;


        var config = new Config();

        foreach (var kv in _customReplaces)
            config.Tags.Replacer[kv.Key] = kv.Value;

        _converter = new Converter(config);
    }

    public static string Sanitize(string html)
    {
        if (string.IsNullOrWhiteSpace(html))
            return html;

        string withoutNbsp = html.Replace("&nbsp", " ");
        var htmlSanitized = _sanitizer.Sanitize(withoutNbsp);
        return _converter.Convert(htmlSanitized);
    }
}
