using Ganss.Xss;


namespace Gems.TechSupport.Infrastructure.Services.Messengers.Telegram;

internal static class TelegramHtmlConfiguration
{
    private static readonly HtmlSanitizer _sanitizer;

    private static readonly HashSet<string> _allowedTags = new()
    {
        "b", "strong", "i", "em", "u", "ins", "s", "strike", "del", "code", "pre", "a", "blockquote"
    };

    private static readonly HashSet<string> _allowedAttributes = new()
    {
        "href", "class"
    };
    static TelegramHtmlConfiguration()
    {
        var options = new HtmlSanitizerOptions
        {
            AllowedTags = _allowedTags.ToHashSet(),
            AllowedAttributes = _allowedAttributes.ToHashSet()
        };
        _sanitizer = new HtmlSanitizer(options);
        _sanitizer.KeepChildNodes = true;
    }

    public static string Sanitize(string html)
    {
        if (string.IsNullOrWhiteSpace(html)) return html;

        string sanitized = _sanitizer.Sanitize(html);
        return sanitized.Replace("&nbsp;", " ");
    }
}