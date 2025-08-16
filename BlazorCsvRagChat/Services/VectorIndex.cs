using System.Text;
using System.Text.Json;

namespace BlazorCsvRagChat.Services
{
    public class VectorIndex
    {
        private readonly List<Chunk> _chunks = new();
        private readonly string _path;

        public VectorIndex()
        {
            // Persist on disk so it survives app restarts
            _path = Path.Combine(AppContext.BaseDirectory, "App_Data", "index.json");
            Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
            TryLoad();
        }

        public void Clear()
        {
            _chunks.Clear();
            Save();
        }

        public void AddRange(IEnumerable<Chunk> chunks)
        {
            _chunks.AddRange(chunks);
            Save();
        }

        public IReadOnlyList<Chunk> All() => _chunks;

        public List<Chunk> TopK(float[] queryEmbedding, int k = 4)
        {
            return _chunks
                .Select(c => (c, score: CosineSimilarity(queryEmbedding, c.Embedding)))
                .OrderByDescending(t => t.score)
                .Take(k)
                .Select(t => t.c)
                .ToList();
        }

        private static float CosineSimilarity(float[] a, float[] b)
        {
            double dot = 0, na = 0, nb = 0;
            int n = Math.Min(a.Length, b.Length);
            for (int i = 0; i < n; i++)
            {
                dot += a[i] * b[i];
                na += a[i] * a[i];
                nb += b[i] * b[i];
            }
            if (na == 0 || nb == 0) return 0f;
            return (float)(dot / (Math.Sqrt(na) * Math.Sqrt(nb)));
        }

        private void Save()
        {
            var json = JsonSerializer.Serialize(_chunks);
            File.WriteAllText(_path, json, Encoding.UTF8);
        }

        private void TryLoad()
        {
            if (!File.Exists(_path)) return;
            var json = File.ReadAllText(_path, Encoding.UTF8);
            var loaded = JsonSerializer.Deserialize<List<Chunk>>(json) ?? new();
            _chunks.Clear();
            _chunks.AddRange(loaded);
        }
    }
}
