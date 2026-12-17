using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Data;
using VeterinaryClinic.Models;

namespace VeterinaryClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ServicesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ServicesController(ApplicationDbContext context)
        {
            _context = context;
        }

        private void ValidatePrice()
        {
            // tr-TR bağlayıcısı noktayı binlik ayırıcı saymadan önceki ham girdiyi denetle.
            if (ModelState.TryGetValue(nameof(Service.Price), out var entry) &&
                entry.AttemptedValue is string value &&
                !System.Text.RegularExpressions.Regex.IsMatch(value, Service.PricePattern))
            {
                ModelState.AddModelError(nameof(Service.Price), Service.PriceError);
            }
        }

        public async Task<IActionResult> Index()
        {
            var services = await _context.Services
                .OrderBy(s => s.Name)
                .ToListAsync();

            return View(services);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("Name,Description,DurationInMinutes,Price")] Service service)
        {
            ValidatePrice();
            if (ModelState.IsValid)
            {
                _context.Services.Add(service);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(service);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var service = await _context.Services.FindAsync(id);

            if (service == null)
            {
                return NotFound();
            }

            return View(service);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id,
            [Bind("Id,Name,Description,DurationInMinutes,Price")] Service service)
        {
            if (id != service.Id)
            {
                return BadRequest();
            }

            var existingService = await _context.Services.FindAsync(id);

            if (existingService == null)
            {
                return NotFound();
            }

            ValidatePrice();
            if (ModelState.IsValid)
            {
                existingService.Name = service.Name;
                existingService.Description = service.Description;
                existingService.DurationInMinutes = service.DurationInMinutes;
                existingService.Price = service.Price;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(service);
        }

        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var service = await _context.Services.FindAsync(id);

            if (service == null)
            {
                return NotFound();
            }

            return View(service);
        }

        [HttpPost]
        [ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var service = await _context.Services.FindAsync(id);

            if (service == null)
            {
                return NotFound();
            }

            bool hasAppointments = await _context.Appointments
                .AnyAsync(a => a.ServiceId == id);

            if (hasAppointments)
            {
                ModelState.AddModelError(string.Empty,
                    "Bu hizmete ait randevular bulunduğu için hizmet silinemez.");

                return View("Delete", service);
            }

            _context.Services.Remove(service);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(string.Empty,
                    "Hizmet silinemedi. İlişkili kayıtları kontrol ediniz.");

                return View("Delete", service);
            }

            return RedirectToAction(nameof(Index));
        }
    }
}