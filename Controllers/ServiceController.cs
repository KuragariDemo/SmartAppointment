using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SmartAppointment.Data;

namespace SmartAppointment.Controllers
{
    public class ServiceController : Controller
    {
        private readonly ApplicationDbContext _db;
        public ServiceController(ApplicationDbContext db) { _db = db; }

        // GET: /Service/Index — public listing of available services
        public async Task<IActionResult> Index()
        {
            var services = await _db.Services
                .Where(s => s.IsActive)
                .OrderBy(s => s.Category)
                .ToListAsync();
            return View(services);
        }

        // GET: /Service/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var svc = await _db.Services.FindAsync(id);
            return svc == null ? NotFound() : View(svc);
        }
    }
}
