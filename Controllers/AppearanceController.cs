using Microsoft.AspNetCore.Mvc;

namespace BingoOverlay.Controllers;

// Wygląd bingo jest zakładką panelu; stary adres zostaje dla zapisanych linków.
public class AppearanceController : Controller
{
    [HttpGet]
    public IActionResult Index() => Redirect("/Admin?tab=look");
}
