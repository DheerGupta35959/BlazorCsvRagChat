using System.Text.Json;

namespace BlazorCsvRagChat.Services
{
    public class EmbeddingClient
    {
        private readonly HttpClient _http;
        private readonly string _model;
        private readonly string _baseUrl;
        private readonly IConfiguration _cfg;

        public EmbeddingClient(IConfiguration cfg)
        {
            _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true })
            {
                Timeout = TimeSpan.FromMinutes(10)
            };
            _cfg = cfg;
            _model = _cfg["Ollama:EmbModel"] ?? "llama3";
            _baseUrl = _cfg["Ollama:BaseUrl"] ?? "http://localhost:11434";
        }

        public async Task<float[]> EmbedAsync(string text)
        {
            var payload = new { model = _model, input = text };
            using var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/embeddings", payload);
            resp.EnsureSuccessStatusCode();

            using var stream = await resp.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);
            var vec = doc.RootElement.GetProperty("embedding").EnumerateArray().Select(e => (float)e.GetDouble()).ToArray();
            return vec;
        }

        public async Task<float[][]> EmbedBatchAsync(IEnumerable<string> texts)
        {
            // Ollama supports single input per call; batch client loops.
            var list = new List<float[]>();
            foreach (var t in texts)
                list.Add(await EmbedAsync(t));
            return list.ToArray();
        }
    }
}
