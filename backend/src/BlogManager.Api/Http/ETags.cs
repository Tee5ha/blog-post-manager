using BlogManager.Application.Common;

namespace BlogManager.Api.Http;

internal static class ETags
{
    public static string Format(uint version) => $"\"{version}\"";

    public static uint? ParseIfMatch(HttpRequest request)
    {
        var ifMatch = request.GetTypedHeaders().IfMatch;
        if (ifMatch.Count == 0)
        {
            return null;
        }

        var tag = ifMatch[0].Tag.ToString().Trim('"');
        return uint.TryParse(tag, out var version) ? version : throw new PreconditionFailedException();
    }
}
