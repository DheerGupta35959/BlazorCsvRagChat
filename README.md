# CSV → Embeddings → RAG Chat

A small but complete **Retrieval-Augmented Generation (RAG)** app built with **Blazor (.NET 8)** and **Ollama**. You drop in a CSV, it turns every row into embeddings, and then you can just... ask questions about your data in plain English. No SQL, no search bar, no syntax to learn — just a question box and an answer.

It's the kind of thing that sounds fancy until you realize the whole pipeline is only a few hundred lines of C#. That's the fun part.

---

## How it works

The flow is a classic RAG loop, minus the complexity of a real vector database:

```
CSV upload
   │
   ▼
1. Parse rows → build text chunks (~500–700 chars each, header-aware)
   │
   ▼
2. Embed each chunk with Ollama (mxbai-embed-large)
   │
   ▼
3. Store vectors in a simple on-disk JSON index
   │
   ▼
4. Ask a question → embed it too
   │
   ▼
5. Find the top-4 most similar chunks (cosine similarity)
   │
   ▼
6. Feed them as context to the LLM (llama3.1) with a "answer only from the CSV" system prompt
   │
   ▼
   Answer
```

The vector index is persisted to `App_Data/index.json`, so it survives app restarts. Upload a new CSV and it rebuilds itself — no manual steps.

## Tech stack

- **Blazor Server** (interactive server components) — .NET 8
- **Ollama** — runs both the embedding model and the chat LLM locally
- **mxbai-embed-large** — embeddings
- **llama3.1:8b-instruct** — the brain that answers your questions
- No external databases, no API keys, no cloud costs. Everything runs on your machine.

## Project layout

```
BlazorCsvRagChat/
├── Components/
│   ├── Pages/Home.razor(.cs)     # Upload + question UI
│   └── Layout/                   # Standard Blazor shell
├── Services/
│   ├── EmbeddingClient.cs        # Talks to Ollama's /api/embeddings
│   ├── LlmClient.cs              # Talks to Ollama's /api/chat
│   ├── VectorIndex.cs            # On-disk store + cosine similarity search
│   └── KnowledgeService.cs       # Orchestrates chunk → embed → retrieve → answer
└── Program.cs
```

## Getting started

### 1. Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Ollama](https://ollama.com) installed and running

### 2. Pull the models

```bash
ollama pull llama3.1:8b-instruct-q8_0
ollama pull mxbai-embed-large:latest
```

### 3. Point the app at your Ollama instance

Open `BlazorCsvRagChat/appsettings.json` and check the `Ollama` section:

```json
"Ollama": {
  "BaseUrl": "http://192.168.1.58:11434",
  "Model": "llama3.1:8b-instruct-q8_0",
  "EmbModel": "mxbai-embed-large:latest"
}
```

If Ollama runs on the same machine as the app, set `BaseUrl` to `http://localhost:11434`. The `192.168.1.58` default just happens to be the machine this was built on — Ollama on another PC on your network works too, since it exposes an HTTP API.

### 4. Run it

```bash
dotnet run --project BlazorCsvRagChat
```

Then open **http://localhost:5136**, upload a CSV, wait for the *"Index ready ✔"* message, and start asking questions.

## A few honest notes

- **CSV parsing is deliberately simple** — it splits on lines and commas. If your data contains quoted fields with commas or newlines, things may get weird. For tidy, exportable spreadsheets it's perfect.
- **The LLM answers strictly from your CSV.** If the answer isn't in the data, it's told to say it doesn't know — so no hallucinated numbers, which is exactly what you want when querying your own data.
- **First ask is slow.** Embedding every chunk takes a while on a fresh upload (the embedding call is per-chunk), so grab a coffee on the first upload. Subsequent questions are much faster.
- Temperature is set low (0.1) deliberately, to keep answers grounded and consistent rather than creative.

---

Built by [Dheer Gupta](https://dheergupta.in) — because sometimes you just want to talk to a spreadsheet.
