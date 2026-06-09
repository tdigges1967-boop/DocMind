namespace DocMind.Web.Services;

public static class TextChunker
{
    private const int ChunkSize = 600;
    private const int ChunkOverlap = 100;

    public static IEnumerable<string> Split(string text)
    {
        var normalized = text.Replace("\r\n", "\n").Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            yield break;
        }

        if (normalized.Length <= ChunkSize)
        {
            yield return normalized;
            yield break;
        }

        var start = 0;
        while (start < normalized.Length)
        {
            var length = Math.Min(ChunkSize, normalized.Length - start);
            var chunk = normalized.Substring(start, length).Trim();
            if (!string.IsNullOrWhiteSpace(chunk))
            {
                yield return chunk;
            }

            if (start + length >= normalized.Length)
            {
                break;
            }

            start += ChunkSize - ChunkOverlap;
        }
    }
}
