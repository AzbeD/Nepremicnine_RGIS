using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Nepremicnine_RGIS.Controllers
{
    public abstract class PrijavljenController : ControllerBase
    {
        protected readonly BazaContext _db;

        protected PrijavljenController(BazaContext db)
        {
            _db = db;
        }

        protected int? TrenutniUporabnikId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (int.TryParse(claim, out var id)) return id;

            if (Request.Headers.TryGetValue("X-Uporabnik-Id", out var glava) && int.TryParse(glava, out id))
                return id;

            return null;
        }

        protected async Task<Uporabnik?> TrenutniUporabnik()
        {
            var id = TrenutniUporabnikId();
            if (id == null) return null;
            return await _db.Uporabniki.FirstOrDefaultAsync(u => u.Id == id);
        }
    }
}
