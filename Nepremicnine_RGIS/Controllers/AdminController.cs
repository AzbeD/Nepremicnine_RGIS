using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Nepremicnine_RGIS.Controllers
{
    [ApiController]
    [Route("api/baza")]
    public class AdminController : ControllerBase
    {
        private readonly BazaContext _db;
        public AdminController(BazaContext db) => _db = db;

        [Authorize(Roles = nameof(VlogaUporabnika.Administrator))]
        [HttpGet("uporabniki")]
        public async Task<IActionResult> Uporabniki() =>
            Ok(await _db.Uporabniki.AsNoTracking().ToListAsync());

        [Authorize(Roles = nameof(VlogaUporabnika.Administrator))]
        [HttpGet("oglasi")]
        public async Task<IActionResult> Oglasi() =>
            Ok(await _db.Oglasi.AsNoTracking().ToListAsync());

        [Authorize(Roles = nameof(VlogaUporabnika.Administrator))]
        [HttpGet("povprasevanja")]
        public async Task<IActionResult> Povprasevanja() =>
            Ok(await _db.Povprasevanja.AsNoTracking().ToListAsync());

        [Authorize(Roles = nameof(VlogaUporabnika.Administrator))]
        [HttpGet("priljubljeni")]
        public async Task<IActionResult> Priljubljeni() =>
            Ok(await _db.Priljubljeni.AsNoTracking().ToListAsync());

        [Authorize(Roles = nameof(VlogaUporabnika.Administrator))]
        [HttpGet("shranjena-iskanja")]
        public async Task<IActionResult> ShranjenaIskanja() =>
            Ok(await _db.ShranjenaIskanja.AsNoTracking().ToListAsync());

        [Authorize(Roles = nameof(VlogaUporabnika.Administrator))]
        [HttpGet("ocene-najemodajalcev")]
        public async Task<IActionResult> OceneNajemodajalcev() =>
            Ok(await _db.OceneNajemodajalcev.AsNoTracking().ToListAsync());

        [Authorize(Roles = nameof(VlogaUporabnika.Administrator))]
        [HttpGet("ocene-oglasov")]
        public async Task<IActionResult> OceneOglasov() =>
            Ok(await _db.OceneOglasov.AsNoTracking().ToListAsync());

        [Authorize(Roles = nameof(VlogaUporabnika.Administrator))]
        [HttpGet("blokirani")]
        public async Task<IActionResult> Blokirani() =>
            Ok(await _db.BlokiraniUporabniki.AsNoTracking().ToListAsync());

        [Authorize(Roles = nameof(VlogaUporabnika.Administrator))]
        [HttpGet("prijave")]
        public async Task<IActionResult> Prijave() =>
            Ok(await _db.Prijave.AsNoTracking().ToListAsync());
    }
}
