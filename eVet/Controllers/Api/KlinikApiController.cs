using eVet.DTOs;
using eVet.Models;
using eVet.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace eVet.Controllers.Api;

[ApiController]
[Route("api")]
public class KlinikApiController : ControllerBase
{
    private readonly IKlinikService _klinikService;
    private readonly UserManager<ApplicationUser> _userManager;

    public KlinikApiController(IKlinikService klinikService, UserManager<ApplicationUser> userManager)
    {
        _klinikService = klinikService;
        _userManager = userManager;
    }

    [HttpGet("veterinerler")]
    public async Task<IActionResult> Veterinerler([FromQuery] string? uzmanlik)
    {
        var liste = await _klinikService.VeterinerleriGetirAsync(uzmanlik);
        return Ok(liste);
    }

    [HttpGet("randevular/uygun-saatler")]
    public async Task<IActionResult> UygunSaatler([FromQuery] int hizmetId, [FromQuery] DateOnly tarih)
    {
        if (hizmetId <= 0 || tarih == default)
            return BadRequest(new { mesaj = "Geçerli bir hizmetId ve tarih (YYYY-AA-GG) giriniz." });

        var sonuc = await _klinikService.UygunSaatleriGetirAsync(hizmetId, tarih);

        if (!sonuc.Basarili)
        {
            return sonuc.Bulunamadi
                ? NotFound(new { mesaj = sonuc.HataMesaji })
                : BadRequest(new { mesaj = sonuc.HataMesaji });
        }

        return Ok(sonuc.Veri);
    }

    [HttpPost("randevular")]
    [Authorize(Roles = "Kisi,Admin")]
    public async Task<IActionResult> RandevuOlustur([FromBody] RandevuOlusturIstekDto istek)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var sonuc = await _klinikService.RandevuOlusturAsync(istek, userId, User.IsInRole("Admin"));

        if (!sonuc.Basarili)
        {
            return sonuc.Bulunamadi
                ? NotFound(new { mesaj = sonuc.HataMesaji })
                : BadRequest(new { mesaj = sonuc.HataMesaji });
        }

        return Created($"/api/randevular/{sonuc.Veri!.Id}", sonuc.Veri);
    }

    [HttpGet("asilar")]
    [Authorize]
    public async Task<IActionResult> Asilar([FromQuery] string? hayvanAdi)
    {
        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var yetkiliMi = User.IsInRole("Admin") || User.IsInRole("Veteriner");
        var asilar = await _klinikService.AsiTakvimiGetirAsync(hayvanAdi, userId, yetkiliMi);
        return Ok(asilar);
    }

    [HttpGet("rapor/ciro")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CiroRaporu()
    {
        var rapor = await _klinikService.HizmetCiroRaporuGetirAsync();
        return Ok(rapor);
    }
}