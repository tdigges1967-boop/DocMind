# ASP.NET Core overview

ASP.NET Core is Microsoft's cross-platform framework for building web apps and APIs.
It is designed for performance, security, and cloud deployment.

# Key features

- Cross-platform support for Windows, Linux, and macOS
- Built-in dependency injection
- Middleware pipeline for request processing
- First-class support for minimal APIs, MVC, and Blazor
- Strong integration with OpenID Connect, JWT, and enterprise auth

# Blazor

Blazor lets developers build interactive web UIs using C# instead of JavaScript.
DocMind uses Blazor Server, which runs UI logic on the server and streams UI updates to the browser over SignalR.

Blazor Server is a strong choice for internal tools and demos because it keeps AI and retrieval logic in one .NET project.

# Minimal APIs

Minimal APIs provide a lightweight way to expose HTTP endpoints with very little ceremony.
They are useful for microservices, prototypes, and AI endpoints that accept chat requests.

# Why ASP.NET Core for AI apps

ASP.NET Core gives you:

- Typed services for retrieval, indexing, and chat orchestration
- Easy configuration through `appsettings.json`
- Background services for document indexing
- A mature hosting model for local development and Azure deployment

# Hosting locally

Local development usually looks like this:

1. Install the .NET SDK
2. Run `dotnet run`
3. Open the local HTTPS URL from the terminal

No database install is required for simple demos that store indexes on disk.

# Deployment options

Common deployment targets include:

- Azure App Service
- Azure Container Apps
- IIS on Windows Server
- Linux VMs with Kestrel behind nginx

For AI workloads, teams often keep model calls in a backend service so API keys and retrieval logic stay off the client.
