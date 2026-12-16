using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Nepremicnine_RGIS.Controllers
{
    [ApiController]
    [Route("api/iskanje")]
    public class IskanjeController : ControllerBase
    {
        private readonly BazaContext _db;

        public IskanjeController(BazaContext db)  // konektamo z bazo
        {
            _db = db;
        }
    
        [HttpGet("nepremicnine")] // get 
        public async Task<ActionResult<List<Oglas>>> IsciPoLokaciji([FromQuery] string? lokacija)
        {
            // Prevermo ali je uporabnik vnesel lokacijo
            if (string.IsNullOrWhiteSpace(lokacija))
            {
                return BadRequest("Vnesite lokacijo za iskanje.");
            }

            // Odstranimo odvečne presledke in pretvorimo v male črke
            string NasaLokacija = lokacija.Trim().ToLowerInvariant();

            // Poiščemo ustrezne nepremičnine
            var rezultati_vseh_nepremicnin_na_lokaciji = await _db.Oglasi
                .AsNoTracking()
                .Where(o => !o.JeOddano && o.Lokacija.ToLower().Contains(NasaLokacija)) // tuki filtriramo glede na Lokacijo pa če je oddan ali ne. Ker to ne sme bit
                .OrderByDescending(o => o.DatumObjave)
                .Select(o => new Oglas
                {
                    Id = o.Id,
                    ProdajalecId = o.ProdajalecId,
                    Naslov = o.Naslov,
                    Opis = o.Opis,
                    Cena = o.Cena,
                    Lokacija = o.Lokacija,
                    Kvadratura = o.Kvadratura,
                    SteviloSob  = o.SteviloSob,
                    Tip = o.Tip,
                    DatumVselitve = o.DatumVselitve,
                    JeOddano = o.JeOddano,
                    SteviloOgledov = o.SteviloOgledov,
                    DatumObjave = o.DatumObjave,
             
                })
                .ToListAsync();
            return Ok(rezultati_vseh_nepremicnin_na_lokaciji);
        }
    }
}

