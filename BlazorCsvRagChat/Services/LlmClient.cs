using System.Text.Json;

namespace BlazorCsvRagChat.Services
{
    public class LlmClient
    {
        private readonly HttpClient _http;
        private readonly string _model;
        private readonly string _baseUrl;
        private readonly IConfiguration _cfg;

        public LlmClient(IConfiguration cfg)
        {
            _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = true })
            {
                Timeout = TimeSpan.FromMinutes(10)
            };
            _cfg = cfg;
            _model = _cfg["Ollama:Model"] ?? "llama3";
            _baseUrl = _cfg["Ollama:BaseUrl"] ?? "http://localhost:11434";
        }

        public async Task<string> ChatAsync(string systemPrompt, string userPrompt)
        {
            var payload = new
            {
                model = _model,
                messages = new object[]
                {
                new { role = "system", content = systemPrompt },
                new { role = "user",   content = userPrompt }
                },
                stream = false,
                options = new { temperature = 0.1 }
            };

            using var resp = await _http.PostAsJsonAsync($"{_baseUrl}/api/chat", payload);
            resp.EnsureSuccessStatusCode();

            using var stream = await resp.Content.ReadAsStreamAsync();
            using var doc = await JsonDocument.ParseAsync(stream);
            var msg = doc.RootElement.GetProperty("message").GetProperty("content").GetString();
            return msg ?? string.Empty;
        }
    }
}
