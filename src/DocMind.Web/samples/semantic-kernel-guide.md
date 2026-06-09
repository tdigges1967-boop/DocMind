# Semantic Kernel in .NET

Semantic Kernel is Microsoft's open-source SDK for integrating AI into .NET applications.
It helps you orchestrate prompts, plugins, memory, and agents.

# Core concepts

## Plugins

Plugins expose functions the AI can call.
A plugin might query a database, call an external API, or search a knowledge base.

## Memory

Memory stores information the app can retrieve later.
In RAG scenarios, memory often means vector stores backed by embeddings.

## Planners and agents

Higher-level orchestration can decide which tools or data sources to use for a task.
This is useful when an app needs both document search and live system data.

# RAG with Semantic Kernel

A typical Semantic Kernel RAG pipeline:

1. Import documents into a vector store
2. Generate embeddings for each chunk
3. Search the vector store at question time
4. Inject retrieved context into the prompt
5. Return the model response

# Why teams adopt it

Semantic Kernel provides abstractions that make it easier to swap model providers.
You can start locally with one model and move to Azure OpenAI in production without rewriting your app logic.

# DocMind comparison

DocMind is intentionally simpler than a full Semantic Kernel deployment.
It shows the same RAG pattern with plain C# services:

- chunking service
- embedding service
- vector store persisted to JSON
- chat service through Ollama

That makes the project easy to read in a public GitHub repo and easy to run with one command.

# Interview talking points

When presenting DocMind, emphasize:

- You understand retrieval and generation as separate steps
- You can explain trade-offs between local demos and cloud production systems
- You know where Semantic Kernel would fit if the app grows

# Useful learning path

1. Build a local RAG demo like DocMind
2. Add Semantic Kernel abstractions
3. Swap local storage for Azure AI Search
4. Add auth, upload pipelines, and evaluation metrics
