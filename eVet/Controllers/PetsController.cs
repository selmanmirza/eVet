using eVet.Models;
using eVet.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace eVet.Controllers;

[Authorize]
public class PetsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public PetsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager){
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);
        var hayvanlar = await _context.Hayvanlar
                        .Where(p=> p.OwnerId == userId).ToListAsync();
        return View(hayvanlar);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Pet model)
    {
        var userId=_userManager.GetUserId(User);

        model.OwnerId=userId!;
        ModelState.Remove("OwnerId");

        if(!ModelState.IsValid) return View(model);
        _context.Hayvanlar.Add(model);
        await _context.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var userId = _userManager.GetUserId(User);

        var hayvan = await _context.Hayvanlar.FirstOrDefaultAsync(p=>p.Id == id && p.OwnerId==userId); 

        if(hayvan==null) return NotFound();
        else return View(hayvan);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Pet model)
    {
        var userId = _userManager.GetUserId(User);

        ModelState.Remove("OwnerId");

        if(!ModelState.IsValid) return View(model);

        var hayvan = await _context.Hayvanlar.FirstOrDefaultAsync(p=>p.Id == model.Id && p.OwnerId==userId); 

        if(hayvan==null) return NotFound();

        hayvan.Ad=model.Ad;
        hayvan.Tur=model.Tur;
        hayvan.Irk = model.Irk;
        hayvan.DogumTarihi=model.DogumTarihi;
        hayvan.Kilo = model.Kilo;

        await _context.SaveChangesAsync();
        return RedirectToAction("Index");         
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = _userManager.GetUserId(User);

        var hayvan = await _context.Hayvanlar.FirstOrDefaultAsync(p=>p.Id == id && p.OwnerId == userId);
        if(hayvan==null) return NotFound();
        
        _context.Hayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();
        
        return RedirectToAction("Index");
    }


}