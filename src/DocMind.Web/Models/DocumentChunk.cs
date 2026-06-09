namespace DocMind.Web.Models;

public sealed record DocumentChunk(
    string Id,
    string SourceFile,
    int ChunkIndex,
    string Text,
    float[] Embedding);

public sealed record IndexedDocument(
    string FileName,
    int ChunkCount,
    DateTime IndexedAt);

public sealed record VectorIndex(
    List<DocumentChunk> Chunks,
    List<IndexedDocument> Documents,
    string EmbeddingMethod,
    DateTime UpdatedAt);
