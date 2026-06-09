namespace DocMind.Web.Services;

public static class LocalEmbedder
{
    public const string MethodName = "local-hash";
    private const int Dimensions = 384;

    public static float[] Embed(string text)
    {
        var vector = new float[Dimensions];
        foreach (var token in Tokenize(text))
        {
            var hash = Math.Abs(HashCode.Combine(token)) % Dimensions;
            vector[hash] += 1.0f;
        }

        Normalize(vector);
        return vector;
    }

    public static float CosineSimilarity(IReadOnlyList<float> left, IReadOnlyList<float> right)
    {
        var length = Math.Min(left.Count, right.Count);
        var dot = 0.0f;
        var leftMagnitude = 0.0f;
        var rightMagnitude = 0.0f;

        for (var i = 0; i < length; i++)
        {
            dot += left[i] * right[i];
            leftMagnitude += left[i] * left[i];
            rightMagnitude += right[i] * right[i];
        }

        if (leftMagnitude == 0 || rightMagnitude == 0)
        {
            return 0;
        }

        return dot / (MathF.Sqrt(leftMagnitude) * MathF.Sqrt(rightMagnitude));
    }

    private static IEnumerable<string> Tokenize(string text)
    {
        var current = new List<char>();
        foreach (var character in text.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(character))
            {
                current.Add(character);
                continue;
            }

            if (current.Count > 0)
            {
                yield return new string(current.ToArray());
                current.Clear();
            }
        }

        if (current.Count > 0)
        {
            yield return new string(current.ToArray());
        }
    }

    private static void Normalize(float[] vector)
    {
        var magnitude = 0.0f;
        for (var i = 0; i < vector.Length; i++)
        {
            magnitude += vector[i] * vector[i];
        }

        if (magnitude == 0)
        {
            return;
        }

        magnitude = MathF.Sqrt(magnitude);
        for (var i = 0; i < vector.Length; i++)
        {
            vector[i] /= magnitude;
        }
    }
}
