using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Data;
using VeterinaryClinic.Models;

namespace VeterinaryClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SpecialtiesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SpecialtiesController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var specialties = await _context.Specialties
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(specialties);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Description")] Specialty specialty)
        {
            if (ModelState.IsValid)
            {
                specialty.Name = specialty.Name.Trim();

                bool exists = await _context.Specialties
                    .AnyAsync(s => s.Name == specialty.Name);

                if (exists)
                {
                    ModelState.AddModelError("Name",
                        "Bu uzmanlık alanı zaten bulunmaktadır.");

                    return View(specialty);
                }

                _context.Specialties.Add(specialty);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(specialty);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var specialty = await _context.Specialties.FindAsync(id);

            if (specialty == null)
            {
                return NotFound();
            }

            return View(specialty);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id, [Bind("Id,Name,Description")] Specialty specialty)
        {
            if (id != specialty.Id)
            {
                return BadRequest();
            }

            var existingSpecialty =
                await _context.Specialties.FindAsync(id);

            if (existingSpecialty == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                specialty.Name = specialty.Name.Trim();

                bool exists = await _context.Specialties
                    .AnyAsync(s => s.Name == specialty.Name &&
                                   s.Id != id);

                if (exists)
                {
                    ModelState.AddModelError("Name",
                        "Bu uzmanlık alanı zaten bulunmaktadır.");

                    return View(specialty);
                }

                existingSpecialty.Name = specialty.Name;
                existingSpecialty.Description = specialty.Description;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(specialty);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var specialty = await _context.Specialties.FindAsync(id);

            if (specialty == null)
            {
                return NotFound();
            }

            return View(specialty);
        }

        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var specialty = await _context.Specialties.FindAsync(id);

            if (specialty == null)
            {
                return NotFound();
            }

            bool isAssigned = await _context.VeterinarianSpecialties
                .AnyAsync(vs => vs.SpecialtyId == id);

            if (isAssigned)
            {
                ModelState.AddModelError("",
                    "Bir veterinere atanmış uzmanlık alanı silinemez.");

                return View("Delete", specialty);
            }

            _context.Specialties.Remove(specialty);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}