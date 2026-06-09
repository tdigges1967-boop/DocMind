# What is RAG?

Retrieval-Augmented Generation (RAG) combines search with AI text generation.

Instead of asking an AI model to answer from memory alone, a RAG app:

1. Stores your documents in searchable chunks
2. Finds the chunks most relevant to your question
3. Sends those chunks to the AI as context
4. Returns an answer with citations

This reduces made-up answers because the model can ground its response in your source material.

# Why RAG matters for .NET teams

Enterprise apps often need answers from internal docs, policies, API references, and support articles.
RAG lets you build assistants that stay aligned with your own content without retraining a model.

Common production building blocks:

- ASP.NET Core for the web API and UI
- Embedding models to convert text into vectors
- Vector search to find similar passages
- A chat model to write the final answer

# DocMind architecture

DocMind is a RAG local proof of concept with AI and LLMs, built with Blazor and .NET.

On startup it indexes markdown and text files from the `samples` folder.
Each document is split into overlapping chunks and converted into embeddings.
When you ask a question, DocMind searches those embeddings and returns the best passages.

If Ollama is installed locally, DocMind uses a local chat model to generate a polished answer with citations.
If Ollama is not available, DocMind still demonstrates the retrieval step and shows the matched source passages.

# Chunking strategy

Documents are split into chunks of about 600 characters with 100 characters of overlap.
Overlap helps prevent important sentences from being cut in half at chunk boundaries.

Smaller chunks improve precision. Larger chunks improve context.
For production systems, teams often experiment with chunk size based on document type.

# Embedding options

DocMind supports two embedding modes:

- **Local mode:** built-in hash embeddings, no extra install required
- **Ollama mode:** semantic embeddings via `nomic-embed-text` when Ollama is running

Local mode is enough to demo the full RAG flow immediately.
Ollama mode improves retrieval quality for paraphrased questions.

# Example questions to try

- What is RAG and why does it matter?
- How does DocMind work without Ollama?
- What chunk size does DocMind use?
- What happens when Ollama is installed?

# Production upgrade path

This demo intentionally avoids Docker, Kubernetes, and external databases.
In production you would typically replace local storage with:

- Azure AI Search or Qdrant for vector search
- Azure OpenAI or OpenAI for embeddings and chat
- Blob storage for document ingestion
- A background worker for indexing pipelines

The retrieval pattern stays the same even when the infrastructure grows.
