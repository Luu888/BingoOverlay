using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages.Admin
{
    public class TwitchModel : PageModel
    {
        private readonly TwitchCredentialsService _service;

        public string ClientId { get; private set; } = "";

        public bool HasSecret { get; private set; }

        [TempData]
        public bool Saved { get; set; }

        public TwitchModel(TwitchCredentialsService service)
        {
            _service = service;
        }

        public async Task OnGetAsync()
        {
            var credentials = await _service.GetAsync();

            ClientId = credentials.ClientId;
            HasSecret = !string.IsNullOrWhiteSpace(credentials.ClientSecret);
        }

        public async Task<IActionResult> OnPostAsync(string? clientId, string? clientSecret)
        {
            await _service.SaveAsync(clientId, clientSecret);
            Saved = true;

            return RedirectToPage();
        }
    }
}
