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

        [HttpGet("uporabniki")]
        public async Task<IActionResult> Uporabniki() =>
            Ok(await _db.Uporabniki.AsNoTracking()
                .Select(u => new { u.Id, u.UporabniskoIme, u.Vloga, u.LahkoObjavlja, u.DatumUstvarjanja })
                .ToListAsync());

        [HttpGet("oglasi")]
        public async Task<IActionResult> Oglasi() =>
            Ok(await _db.Oglasi.AsNoTracking().ToListAsync());

        [HttpGet("povprasevanja")]
        public async Task<IActionResult> Povprasevanja() =>
            Ok(await _db.Povprasevanja.AsNoTracking().ToListAsync());

        [HttpGet("priljubljeni")]
        public async Task<IActionResult> Priljubljeni() =>
            Ok(await _db.Priljubljeni.AsNoTracking().ToListAsync());

        [HttpGet("shranjena-iskanja")]
        public async Task<IActionResult> ShranjenaIskanja() =>
            Ok(await _db.ShranjenaIskanja.AsNoTracking().ToListAsync());

        [HttpGet("ocene-najemodajalcev")]
        public async Task<IActionResult> OceneNajemodajalcev() =>
            Ok(await _db.OceneNajemodajalcev.AsNoTracking().ToListAsync());

        [HttpGet("ocene-oglasov")]
        public async Task<IActionResult> OceneOglasov() =>
            Ok(await _db.OceneOglasov.AsNoTracking().ToListAsync());

        [HttpGet("blokirani")]
        public async Task<IActionResult> Blokirani() =>
            Ok(await _db.BlokiraniUporabniki.AsNoTracking().ToListAsync());

        [HttpGet("prijave")]
        public async Task<IActionResult> Prijave() =>
            Ok(await _db.Prijave.AsNoTracking().ToListAsync());
    }
}
