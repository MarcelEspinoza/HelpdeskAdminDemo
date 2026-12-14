using System.Text;

namespace HelpdeskAdmin.Api.Infrastructure.Querying;

public static class LikePattern
{
    public const string EscapeCharacter = "\\";

    public static string Contains(string term) => $"%{Escape(term)}%";

    private static string Escape(string term)
    {
        var builder = new StringBuilder(term.Length);
        foreach (var character in term)
        {
            if (character is '\\' or '%' or '_' or '[')
            {
                builder.Append(EscapeCharacter);
            }

            builder.Append(character);
        }

        return builder.ToString();
    }
}
