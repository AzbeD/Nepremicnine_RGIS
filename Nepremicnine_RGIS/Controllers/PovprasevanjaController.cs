using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Nepremicnine_RGIS.Controllers
{
    [ApiController]
    [Route("api/povprasevanja")]
    public class PovprasevanjaController : PrijavljenController
    {
        public PovprasevanjaController(BazaContext db) : base(db) { }

        // steviloNeprebranih se racuna za uporabnika, ki gleda (njegova lastna sporocila se ne stejejo)
        // case so shranjeni v UTC, SpecifyKind poskrbi da jih API vrne z "Z" in jih frontend pravilno pretvori v lokalni cas
        private static IQueryable<PovprasevanjeDTO> VPovprasevanjeDTO(IQueryable<Povprasevanje> poizvedba, int uporabnikId) =>
            poizvedba.Select(p => new PovprasevanjeDTO
            {
                Id = p.Id,
                OglasId = p.OglasId,
                NaslovOglasa = p.Oglas.Naslov,
                NajemodajalecId = p.Oglas.ProdajalecId,
                KupecId = p.KupecId,
                Kupec = p.Kupec.UporabniskoIme,
                DatumOddaje = DateTime.SpecifyKind(p.DatumOddaje, DateTimeKind.Utc),
                JeZaprto = p.JeZaprto,
                SteviloNeprebranih = p.Sporocila.Count(s => s.PosiljateljId != uporabnikId && !s.JePrebrano),
                Sporocila = p.Sporocila.OrderBy(s => s.Id).Select(s => new SporociloDTO
                {
                    Id = s.Id,
                    PosiljateljId = s.PosiljateljId,
                    Posiljatelj = s.Posiljatelj.UporabniskoIme,
                    Vsebina = s.Vsebina,
                    Cas = DateTime.SpecifyKind(s.Cas, DateTimeKind.Utc),
                    JePrebrano = s.JePrebrano
                }).ToList()
            });

        private static bool JeUdelezenec(Povprasevanje p, int uporabnikId) =>
            p.KupecId == uporabnikId || p.Oglas.ProdajalecId == uporabnikId;

        // iskalec odpre pogovor z najemodajalcem, prvo sporocilo pride zraven
        [HttpPost]
        public async Task<ActionResult<PovprasevanjeDTO>> Poslji(PosljiPovprasevanjeDTO dto)
        {
            var uporabnik = await TrenutniUporabnik();
            if (uporabnik == null) return Unauthorized("Prijava je obvezna.");

            var oglas = await _db.Oglasi.FirstOrDefaultAsync(o => o.Id == dto.OglasId);
            if (oglas == null) return NotFound("Oglas ne obstaja.");
            if (oglas.ProdajalecId == uporabnik.Id) return BadRequest("Na svoj oglas ne morete poslati povprasevanja.");
            if (oglas.JeOddano) return BadRequest("Oglas je ze oddan.");

            bool zeOdprto = await _db.Povprasevanja.AnyAsync(p => p.OglasId == oglas.Id && p.KupecId == uporabnik.Id && !p.JeZaprto);
            if (zeOdprto) return Conflict("Za ta oglas ze imate odprto povprasevanje. Pisite v obstojec pogovor.");

            var povprasevanje = new Povprasevanje
            {
                OglasId = oglas.Id,
                KupecId = uporabnik.Id,
                DatumOddaje = DateTime.UtcNow
            };
            povprasevanje.Sporocila.Add(new Sporocilo
            {
                PosiljateljId = uporabnik.Id,
                Vsebina = dto.Sporocilo.Trim(),
                Cas = povprasevanje.DatumOddaje
            });

            _db.Povprasevanja.Add(povprasevanje);
            await _db.SaveChangesAsync();

            var rezultat = await VPovprasevanjeDTO(_db.Povprasevanja.Where(p => p.Id == povprasevanje.Id), uporabnik.Id).FirstAsync();
            return CreatedAtAction(nameof(Podrobnosti), new { id = povprasevanje.Id }, rezultat);
        }

        // vrne cel pogovor in oznaci sporocila druge osebe kot prebrana
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PovprasevanjeDTO>> Podrobnosti(int id)
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            var povprasevanje = await _db.Povprasevanja
                .Include(p => p.Oglas)
                .Include(p => p.Sporocila)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (povprasevanje == null) return NotFound("Povprasevanje ne obstaja.");
            if (!JeUdelezenec(povprasevanje, uporabnikId.Value)) return StatusCode(403, "Tega povprasevanja ne morete videti.");

            foreach (var s in povprasevanje.Sporocila)
            {
                if (s.PosiljateljId != uporabnikId) s.JePrebrano = true;
            }
            await _db.SaveChangesAsync();

            return await VPovprasevanjeDTO(_db.Povprasevanja.Where(p => p.Id == id), uporabnikId.Value).FirstAsync();
        }

        [HttpGet("poslana")]
        public async Task<ActionResult<List<PovprasevanjeDTO>>> Poslana()
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            return await VPovprasevanjeDTO(_db.Povprasevanja
                    .Where(p => p.KupecId == uporabnikId)
                    .OrderByDescending(p => p.DatumOddaje), uporabnikId.Value)
                .ToListAsync();
        }

        // povprasevanja, ki jih je najemodajalec dobil za svoje oglase
        [HttpGet("prejeta")]
        public async Task<ActionResult<List<PovprasevanjeDTO>>> Prejeta()
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            return await VPovprasevanjeDTO(_db.Povprasevanja
                    .Where(p => p.Oglas.ProdajalecId == uporabnikId)
                    .OrderByDescending(p => p.DatumOddaje), uporabnikId.Value)
                .ToListAsync();
        }

        // skupno stevilo neprebranih sporocil (npr. za znacko v meniju)
        [HttpGet("neprebrana")]
        public async Task<IActionResult> Neprebrana()
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            int stevilo = await _db.Sporocila.CountAsync(s =>
                (s.Povprasevanje.KupecId == uporabnikId || s.Povprasevanje.Oglas.ProdajalecId == uporabnikId)
                && s.PosiljateljId != uporabnikId
                && !s.JePrebrano);

            return Ok(new { stevilo });
        }

        [HttpPost("{id:int}/sporocila")]
        public async Task<ActionResult<SporociloDTO>> PosljiSporocilo(int id, NovoSporociloDTO dto)
        {
            var uporabnik = await TrenutniUporabnik();
            if (uporabnik == null) return Unauthorized("Prijava je obvezna.");

            var povprasevanje = await _db.Povprasevanja.Include(p => p.Oglas).FirstOrDefaultAsync(p => p.Id == id);
            if (povprasevanje == null) return NotFound("Povprasevanje ne obstaja.");
            if (!JeUdelezenec(povprasevanje, uporabnik.Id)) return StatusCode(403, "V ta pogovor ne morete pisati.");
            if (povprasevanje.JeZaprto) return BadRequest("Povprasevanje je zaprto.");

            var sporocilo = new Sporocilo
            {
                PovprasevanjeId = povprasevanje.Id,
                PosiljateljId = uporabnik.Id,
                Vsebina = dto.Vsebina.Trim(),
                Cas = DateTime.UtcNow
            };
            _db.Sporocila.Add(sporocilo);
            await _db.SaveChangesAsync();

            var rezultat = new SporociloDTO
            {
                Id = sporocilo.Id,
                PosiljateljId = uporabnik.Id,
                Posiljatelj = uporabnik.UporabniskoIme,
                Vsebina = sporocilo.Vsebina,
                Cas = sporocilo.Cas,
                JePrebrano = false
            };
            return CreatedAtAction(nameof(Podrobnosti), new { id = povprasevanje.Id }, rezultat);
        }

        [HttpPut("{id:int}/zapri")]
        public async Task<ActionResult<PovprasevanjeDTO>> Zapri(int id)
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            var povprasevanje = await _db.Povprasevanja.Include(p => p.Oglas).FirstOrDefaultAsync(p => p.Id == id);
            if (povprasevanje == null) return NotFound("Povprasevanje ne obstaja.");
            if (!JeUdelezenec(povprasevanje, uporabnikId.Value)) return StatusCode(403, "Tega povprasevanja ne morete zapreti.");

            povprasevanje.JeZaprto = true;
            await _db.SaveChangesAsync();

            return await VPovprasevanjeDTO(_db.Povprasevanja.Where(p => p.Id == id), uporabnikId.Value).FirstAsync();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Izbrisi(int id)
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            var povprasevanje = await _db.Povprasevanja.Include(p => p.Sporocila).FirstOrDefaultAsync(p => p.Id == id);
            if (povprasevanje == null) return NotFound("Povprasevanje ne obstaja.");
            if (povprasevanje.KupecId != uporabnikId) return StatusCode(403, "Izbrisete lahko samo svoja povprasevanja.");

            _db.Sporocila.RemoveRange(povprasevanje.Sporocila);
            _db.Povprasevanja.Remove(povprasevanje);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
