using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using VeterinaryClinic.Data;
using VeterinaryClinic.Models;
using VeterinaryClinic.ViewModels;

namespace VeterinaryClinic.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var clinic = await _context.Clinics
                .AsNoTracking()
                .FirstOrDefaultAsync();

            var model = new HomeViewModel
            {
                Clinic = clinic,

                Services = await _context.Services
                    .AsNoTracking()
                    .OrderBy(s => s.Name)
                    .ToListAsync(),

                WorkingHours = await _context.ClinicWorkingHours
                    .AsNoTracking()
                    .Where(w => clinic != null &&
                                w.ClinicId == clinic.Id)
                    .OrderBy(w => ((int)w.DayOfWeek + 6) % 7)
                    .ToListAsync()
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id
                    ?? HttpContext.TraceIdentifier
            });
        }
    }
}