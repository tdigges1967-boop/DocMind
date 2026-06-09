# DocMind

**RAG Local Proof of Concept with AI and LLMs** — built with **ASP.NET Core** and **Blazor Server**.

Ask questions about bundled sample documents, inspect the retrieved source passages, and optionally enable full AI-generated answers with **Ollama**.

## Why this repo exists

DocMind demonstrates a complete RAG flow without Docker, Kubernetes, or a database install:

1. Documents are split into chunks
2. Chunks are converted into embeddings
3. Your question retrieves the most relevant passages
4. An answer is generated with citations when Ollama is available

That makes it easy to clone, run locally, and walk through in an interview.

## Quick start

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Run

```bash
git clone https://github.com/tdigges1967-boop/DocMind.git
cd DocMind
dotnet run --project src/DocMind.Web
```

Open the URL shown in the terminal (usually `https://localhost:7xxx`).

On first launch, DocMind indexes the sample markdown files in `src/DocMind.Web/samples`.

## Optional: enable full AI answers with Ollama

DocMind works immediately in **retrieval mode** without Ollama.

For generated answers with citations, install Ollama and pull a small chat model:

1. Install Ollama from [https://ollama.com](https://ollama.com)
2. Run:

```bash
ollama pull llama3.2:3b
ollama pull nomic-embed-text
```

3. Restart DocMind

When Ollama is running, DocMind switches to AI answer mode automatically.

## Try these questions

- What is RAG and why does it matter?
- How does DocMind work without Ollama?
- What are the key features of ASP.NET Core?
- How would Semantic Kernel fit into this project?

## Architecture

```text
Sample docs (.md/.txt)
        |
        v
   Text chunker
        |
        v
  Embedding service
  (local hash or Ollama)
        |
        v
 JSON vector index (App_Data/index.json)
        |
        v
 Question -> retrieve top chunks -> optional Ollama chat
        |
        v
 Answer + cited sources in the UI
```

## Project layout

```text
DocMind/
├── DocMind.slnx
├── src/
│   └── DocMind.Web/
│       ├── Components/        # Blazor UI
│       ├── Services/          # RAG pipeline
│       ├── samples/           # Bundled demo documents
│       └── App_Data/          # Generated index (created at runtime)
└── README.md
```

## Production upgrade path

This demo intentionally keeps setup simple. In production you would typically swap:

- JSON file storage -> Azure AI Search or Qdrant
- Local hash / Ollama embeddings -> Azure OpenAI embeddings
- Ollama chat -> Azure OpenAI or OpenAI
- File-based samples -> blob storage + background indexing workers

The RAG pattern stays the same.

## License

MIT
