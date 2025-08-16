using BlazorCsvRagChat.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;

namespace BlazorCsvRagChat.Components.Pages
{
    public partial class Home : ComponentBase
    {
        private string? _buildStatus;
        private string _question = "";
        private string _answer = "";
        private bool _busy = false;
        private bool _ready = false;

        [Inject] private KnowledgeService Knowledge { get; set; } = default!;

        private async Task OnCsvUpload(InputFileChangeEventArgs e)
        {
            _buildStatus = "Reading file...";
            _ready = false;
            StateHasChanged();

            var file = e.File;
            using var stream = file.OpenReadStream(long.MaxValue);
            using var reader = new StreamReader(stream);
            var csv = await reader.ReadToEndAsync();

            _buildStatus = "Building vector index (chunk → embed → store)...";
            StateHasChanged();

            await Knowledge.BuildIndexFromCsvAsync(csv);

            _buildStatus = "Index ready ✔";
            _ready = true;
        }

        private async Task Ask()
        {
            if (string.IsNullOrWhiteSpace(_question)) return;
            _busy = true; _answer = ""; StateHasChanged();

            _answer = await Knowledge.AskAsync(_question);

            _busy = false; StateHasChanged();
        }
    }
}
