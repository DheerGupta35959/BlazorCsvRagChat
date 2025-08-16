using System.Text;
using System.Text.RegularExpressions;

namespace BlazorCsvRagChat.Services
{
    public record Chunk(int Id, string Text, float[] Embedding);

    public class KnowledgeService
    {
        private readonly EmbeddingClient _embeddings;
        private readonly LlmClient _llm;
        private readonly VectorIndex _index;

        public KnowledgeService(EmbeddingClient embeddings, LlmClient llm, VectorIndex index)
        {
            _embeddings = embeddings;
            _llm = llm;
            _index = index;
        }

        public async Task BuildIndexFromCsvAsync(string csv)
        {
            // 1) Parse CSV into rows (skip empty)
            var lines = csv.Replace("\r\n", "\n").Split('\n', StringSplitOptions.RemoveEmptyEntries).ToList();
            if (lines.Count == 0) { _index.Clear(); return; }

            // 2) Make simple text chunks (header-aware). 500-700 chars per chunk.
            var header = lines[0];
            var rows = lines.Skip(1).ToList();
            var chunks = ChunkRows(header, rows, maxChars: 700);

            // 3) Embed each chunk via Ollama
            var texts = chunks.Select(c => c.Text);
            var vectors = await _embeddings.EmbedBatchAsync(texts);

            // 4) Store in on-disk vector index
            _index.Clear();
            int i = 0;
            var items = chunks.Select(c => new Chunk(i++, c.Text, vectors[i - 1]));
            _index.AddRange(items);
        }

        public async Task<string> AskAsync(string question)
        {
            // 1) Embed the question
            var qVec = await _embeddings.EmbedAsync(question);

            // 2) Retrieve top-K chunks
            var top = _index.TopK(qVec, k: 4);

            // 3) Build system + user prompts (RAG)
            var sb = new StringBuilder();
            foreach (var c in top)
            {
                sb.AppendLine(c.Text);
                sb.AppendLine();
            }

            var system = "You are a helpful assistant. Answer strictly from the provided CSV context. If the answer is not in the context, say you don't know.";
            var user = $"Question:\n{question}\n\nContext (from CSV):\n{sb}";

            // 4) Ask LLM
            return await _llm.ChatAsync(system, user);
        }

        private static List<(int Id, string Text)> ChunkRows(string header, List<string> rows, int maxChars)
        {
            var chunks = new List<(int, string)>();
            var b = new StringBuilder();
            int id = 0;

            foreach (var row in rows)
            {
                var line = header + "\n" + row + "\n";
                if (b.Length + line.Length > maxChars && b.Length > 0)
                {
                    chunks.Add((id++, b.ToString()));
                    b.Clear();
                }
                b.Append(line);
            }
            if (b.Length > 0)
                chunks.Add((id++, b.ToString()));

            // Clean any excessive whitespace
            for (int i = 0; i < chunks.Count; i++)
            {
                var t = Regex.Replace(chunks[i].Item2, @"[ \t]+\|", " |").Trim();
                chunks[i] = (chunks[i].Item1, t);
            }
            return chunks;
        }
    }
}
