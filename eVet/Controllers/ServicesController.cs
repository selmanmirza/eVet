using eVet.Models;
using eVet.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace eVet.Controllers;

[Authorize(Roles="Admin")]  // sadece admin servisler kısmına giriş yapabilir.
public class ServicesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ServicesController(ApplicationDbContext context)
    {
        _context = context;
    }

     public async Task<IActionResult> Index()
     {
        var servisler = await _context.Servisler.ToListAsync();
        return View(servisler);
     }

     [HttpGet]
     public IActionResult Create()
     {
        return View();
     }

     [HttpPost]
     [ValidateAntiForgeryToken] // baska siteden sahte formu engeller.CSRF saldırısına önlem.
     public async Task<IActionResult> Create(Service model)
     {
        if(!ModelState.IsValid) return View(model);
        
        else
        {
            _context.Servisler.Add(model);  //ekleneck olarak isartlendi.
            await _context.SaveChangesAsync();  // burada ekleniyor.
            return RedirectToAction("Index");

        }      
     }

     [HttpGet]          // duzenleme ekranını dolu getiriyor get ile
     public async Task<IActionResult> Edit(int id)
     {
        var servis = await _context.Servisler.FindAsync(id);
        if(servis==null) return NotFound();
        return View(servis);
     }

     [HttpPost]             // guncellenen veriyi kaydediyor.
     [ValidateAntiForgeryToken] 
     public async Task <IActionResult> Edit(Service model)
     {
        if(!ModelState.IsValid) return View(model);

        else
        {
            _context.Servisler.Update(model);
            await _context.SaveChangesAsync();
            return RedirectToAction("Index");
        }
     }

     [HttpPost]
     [ValidateAntiForgeryToken]
     public async Task <IActionResult> Delete(int id)
     {
        var servis = await _context.Servisler.FindAsync(id);

        if(servis!=null)
        {
            _context.Servisler.Remove(servis);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction("Index");

     }

}