using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinaryClinic.Data;
using VeterinaryClinic.Services;
using VeterinaryClinic.Models;

namespace VeterinaryClinic.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ClinicsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly AppointmentService _appointments;

        public ClinicsController(AppointmentService appointments, ApplicationDbContext context)
        {
            _context = context;
            _appointments = appointments;
        }

        public async Task<IActionResult> Index()
        {
            var clinic = await _context.Clinics
                .Include(c => c.WorkingHours)
                .FirstOrDefaultAsync();

            return View(clinic);
        }

        [HttpGet]
        public async Task<IActionResult> Edit()
        {
            var clinic = await _context.Clinics.FirstOrDefaultAsync();

            if (clinic == null)
            {
                return NotFound();
            }

            return View(clinic);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            [Bind("Name,Address,PhoneNumber,Email")] Clinic clinic)
        {
            var existingClinic = await _context.Clinics.FirstOrDefaultAsync();

            if (existingClinic == null)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                existingClinic.Name = clinic.Name;
                existingClinic.Address = clinic.Address;
                existingClinic.PhoneNumber = clinic.PhoneNumber;
                existingClinic.Email = clinic.Email;

                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            return View(clinic);
        }

        [HttpGet]
        public async Task<IActionResult> WorkingHours()
        {
            var hours = await _context.ClinicWorkingHours
                .OrderBy(h => ((int)h.DayOfWeek + 6) % 7)
                .ToListAsync();

            return View(hours);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> WorkingHours(
            List<ClinicWorkingHour> hours)
        {
            await using var transaction = await _context.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable);

            var existingHours = await _context.ClinicWorkingHours
                .OrderBy(h => ((int)h.DayOfWeek + 6) % 7)
                .ToListAsync();

            if (hours.Count != 7 || existingHours.Count != 7)
            {
                return BadRequest();
            }

            for (int i = 0; i < hours.Count; i++)
            {
                if (hours[i].Id != existingHours[i].Id)
                {
                    return BadRequest();
                }

                hours[i].DayOfWeek = existingHours[i].DayOfWeek;

                ModelState.Remove($"[{i}].Clinic");
                ModelState.Remove($"[{i}].ClinicId");
                ModelState.Remove($"[{i}].DayOfWeek");

                if (!hours[i].IsClosed &&
                    hours[i].OpeningTime >= hours[i].ClosingTime)
                {
                    ModelState.AddModelError(
                        $"[{i}].ClosingTime",
                        "Kapanış saati açılış saatinden sonra olmalıdır.");
                }
            }

            if (ModelState.IsValid)
            {
                var changed = hours.Where((h, i) =>
                    h.IsClosed != existingHours[i].IsClosed ||
                    h.OpeningTime != existingHours[i].OpeningTime ||
                    h.ClosingTime != existingHours[i].ClosingTime);
                var error = await _appointments.CheckClinicHoursAsync(existingHours[0].ClinicId, changed);
                if (error != null)
                {
                    ModelState.AddModelError(string.Empty, error);
                }
            }

            if (!ModelState.IsValid)
            {
                return View(hours);
            }

            for (int i = 0; i < hours.Count; i++)
            {
                existingHours[i].OpeningTime = hours[i].OpeningTime;
                existingHours[i].ClosingTime = hours[i].ClosingTime;
                existingHours[i].IsClosed = hours[i].IsClosed;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}