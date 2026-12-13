using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VetKlinik.Controllers;

// Rapor sayfası boş gelir; veriyi tarayıcıda jQuery AJAX ile /api/raporlar/hizmet-ozeti adresinden çeker
[Authorize(Roles = "Admin")]
public class RaporlarController : Controller
{
    public IActionResult Index() => View();
}
