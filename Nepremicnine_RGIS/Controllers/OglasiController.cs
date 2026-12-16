using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Nepremicnine_RGIS.Controllers
{
    [ApiController]
    [Route("api/oglasi")]
    public class OglasiController : PrijavljenController
    {
        public OglasiController(BazaContext db) : base(db) { }

        private IQueryable<OglasDTO> VOglasDTO(IQueryable<Oglas> poizvedba) =>
            poizvedba.Select(o => new OglasDTO
            {
                Id = o.Id,
                ProdajalecId = o.ProdajalecId,
                Prodajalec = o.Prodajalec.UporabniskoIme,
                Naslov = o.Naslov,
                Opis = o.Opis,
                Cena = o.Cena,
                Lokacija = o.Lokacija,
                Kvadratura = o.Kvadratura,
                SteviloSob = o.SteviloSob,
                Tip = o.Tip,
                DatumVselitve = o.DatumVselitve,
                JeOddano = o.JeOddano,
                SteviloOgledov = o.SteviloOgledov,
                DatumObjave = o.DatumObjave,
                SteviloPriljubljenih = o.Priljubljeni.Count,
                PovprecnaOcena = _db.OceneOglasov.Where(oc => oc.OglasId == o.Id).Average(oc => (double?)oc.Zvezdice),
                SteviloOcen = _db.OceneOglasov.Count(oc => oc.OglasId == o.Id)
            });

        [HttpPost]
        public async Task<ActionResult<OglasDTO>> Ustvari(UstvariOglasDTO dto)
        {
            var uporabnik = await TrenutniUporabnik();
            if (uporabnik == null) return Unauthorized("Za objavo oglasa se morate prijaviti.");
            if (!uporabnik.LahkoObjavlja) return StatusCode(403, "Objavljanje oglasov vam je onemogoceno.");

            var oglas = new Oglas
            {
                ProdajalecId = uporabnik.Id,
                Naslov = dto.Naslov.Trim(),
                Opis = dto.Opis.Trim(),
                Cena = dto.Cena,
                Lokacija = dto.Lokacija.Trim(),
                Kvadratura = dto.Kvadratura,
                SteviloSob = dto.SteviloSob,
                Tip = dto.Tip,
                DatumVselitve = dto.DatumVselitve,
                DatumObjave = DateTime.UtcNow
            };

            _db.Oglasi.Add(oglas);
            await _db.SaveChangesAsync();

            var rezultat = await VOglasDTO(_db.Oglasi.Where(o => o.Id == oglas.Id)).FirstAsync();
            return CreatedAtAction(nameof(Podrobnosti), new { id = oglas.Id }, rezultat);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<OglasDTO>> Podrobnosti(int id)
        {
            var oglas = await _db.Oglasi.FirstOrDefaultAsync(o => o.Id == id);
            if (oglas == null) return NotFound("Oglas ne obstaja.");

            if (TrenutniUporabnikId() != oglas.ProdajalecId)
            {
                oglas.SteviloOgledov++;
                await _db.SaveChangesAsync();
            }

            return await VOglasDTO(_db.Oglasi.Where(o => o.Id == id)).FirstAsync();
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<OglasDTO>> Uredi(int id, UrediOglasDTO dto)
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            var oglas = await _db.Oglasi.FirstOrDefaultAsync(o => o.Id == id);
            if (oglas == null) return NotFound("Oglas ne obstaja.");
            if (oglas.ProdajalecId != uporabnikId) return StatusCode(403, "Urejate lahko samo svoje oglase.");

            if (dto.Naslov != null) oglas.Naslov = dto.Naslov.Trim();
            if (dto.Opis != null) oglas.Opis = dto.Opis.Trim();
            if (dto.Cena != null) oglas.Cena = dto.Cena.Value;
            if (dto.Lokacija != null) oglas.Lokacija = dto.Lokacija.Trim();
            if (dto.Kvadratura != null) oglas.Kvadratura = dto.Kvadratura.Value;
            if (dto.SteviloSob != null) oglas.SteviloSob = dto.SteviloSob.Value;
            if (dto.Tip != null) oglas.Tip = dto.Tip.Value;
            if (dto.DatumVselitve != null) oglas.DatumVselitve = dto.DatumVselitve;

            await _db.SaveChangesAsync();
            return await VOglasDTO(_db.Oglasi.Where(o => o.Id == id)).FirstAsync();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Izbrisi(int id)
        {
            var uporabnik = await TrenutniUporabnik();
            if (uporabnik == null) return Unauthorized("Prijava je obvezna.");

            var oglas = await _db.Oglasi.FirstOrDefaultAsync(o => o.Id == id);
            if (oglas == null) return NotFound("Oglas ne obstaja.");
            if (oglas.ProdajalecId != uporabnik.Id && uporabnik.Vloga != VlogaUporabnika.Administrator)
                return StatusCode(403, "Brisete lahko samo svoje oglase.");

            _db.OceneOglasov.RemoveRange(_db.OceneOglasov.Where(oc => oc.OglasId == id));
            _db.Prijave.RemoveRange(_db.Prijave.Where(p => p.OglasId == id));
            _db.Oglasi.Remove(oglas);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpPatch("{id:int}/oddano")]
        public async Task<IActionResult> OznaciOddano(int id, OddanoDTO dto)
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            var oglas = await _db.Oglasi.FirstOrDefaultAsync(o => o.Id == id);
            if (oglas == null) return NotFound("Oglas ne obstaja.");
            if (oglas.ProdajalecId != uporabnikId) return StatusCode(403, "Spreminjate lahko samo svoje oglase.");

            oglas.JeOddano = dto.JeOddano;
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("moji")]
        public async Task<ActionResult<List<OglasDTO>>> MojiOglasi()
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            return await VOglasDTO(_db.Oglasi
                    .Where(o => o.ProdajalecId == uporabnikId)
                    .OrderByDescending(o => o.DatumObjave))
                .ToListAsync();
        }

        [HttpPost("{id:int}/prijava")]
        public async Task<IActionResult> PrijaviOglas(int id, PrijavaOglasaDTO dto)
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            var oglas = await _db.Oglasi.FirstOrDefaultAsync(o => o.Id == id);
            if (oglas == null) return NotFound("Oglas ne obstaja.");
            if (oglas.ProdajalecId == uporabnikId) return BadRequest("Svojega oglasa ne morete prijaviti.");

            bool zePrijavljeno = await _db.Prijave.AnyAsync(p => p.OglasId == id && p.PrijaviteljId == uporabnikId);
            if (zePrijavljeno) return Conflict("Ta oglas ste ze prijavili.");

            _db.Prijave.Add(new Prijava
            {
                OglasId = id,
                PrijaviteljId = uporabnikId.Value,
                Razlog = dto.Razlog.Trim(),
                DatumPrijave = DateTime.UtcNow
            });
            await _db.SaveChangesAsync();
            return StatusCode(201);
        }

        [HttpGet("prijave")]
        public async Task<ActionResult<List<PrijavaOglasaIzpisDTO>>> SeznamPrijav()
        {
            var uporabnik = await TrenutniUporabnik();
            if (uporabnik == null) return Unauthorized("Prijava je obvezna.");
            if (uporabnik.Vloga != VlogaUporabnika.Administrator) return StatusCode(403, "Samo za administratorje.");

            return await _db.Prijave
                .OrderByDescending(p => p.DatumPrijave)
                .Select(p => new PrijavaOglasaIzpisDTO
                {
                    Id = p.Id,
                    OglasId = p.OglasId,
                    NaslovOglasa = p.Oglas.Naslov,
                    PrijaviteljId = p.PrijaviteljId,
                    Prijavitelj = p.Prijavitelj.UporabniskoIme,
                    Razlog = p.Razlog,
                    DatumPrijave = p.DatumPrijave
                })
                .ToListAsync();
        }

        [HttpPut("{id:int}/ocena")]
        public async Task<IActionResult> OceniOglas(int id, OcenaOglasaDTO dto)
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            var oglas = await _db.Oglasi.FirstOrDefaultAsync(o => o.Id == id);
            if (oglas == null) return NotFound("Oglas ne obstaja.");
            if (oglas.ProdajalecId == uporabnikId) return BadRequest("Svojega oglasa ne morete oceniti.");

            var ocena = await _db.OceneOglasov.FirstOrDefaultAsync(o => o.OglasId == id && o.AvtorId == uporabnikId);
            if (ocena == null)
            {
                _db.OceneOglasov.Add(new OcenaOglasa { OglasId = id, AvtorId = uporabnikId.Value, Zvezdice = dto.Zvezdice });
            }
            else
            {
                ocena.Zvezdice = dto.Zvezdice;
                ocena.DatumOcene = DateTime.UtcNow;
            }
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:int}/ocena")]
        public async Task<IActionResult> OdstraniOceno(int id)
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            var ocena = await _db.OceneOglasov.FirstOrDefaultAsync(o => o.OglasId == id && o.AvtorId == uporabnikId);
            if (ocena == null) return NotFound("Tega oglasa niste ocenili.");

            _db.OceneOglasov.Remove(ocena);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpPost("{id:int}/priljubljen")]
        public async Task<IActionResult> DodajMedPriljubljene(int id)
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");
            if (!await _db.Oglasi.AnyAsync(o => o.Id == id)) return NotFound("Oglas ne obstaja.");

            bool ze = await _db.Priljubljeni.AnyAsync(p => p.OglasId == id && p.UporabnikId == uporabnikId);
            if (ze) return NoContent();

            _db.Priljubljeni.Add(new Priljubljen { OglasId = id, UporabnikId = uporabnikId.Value });
            await _db.SaveChangesAsync();
            return StatusCode(201);
        }

        [HttpDelete("{id:int}/priljubljen")]
        public async Task<IActionResult> OdstraniIzPriljubljenih(int id)
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            var p = await _db.Priljubljeni.FirstOrDefaultAsync(p => p.OglasId == id && p.UporabnikId == uporabnikId);
            if (p == null) return NotFound("Oglas ni med priljubljenimi.");

            _db.Priljubljeni.Remove(p);
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpGet("priljubljeni")]
        public async Task<ActionResult<List<OglasDTO>>> MojiPriljubljeni()
        {
            var uporabnikId = TrenutniUporabnikId();
            if (uporabnikId == null) return Unauthorized("Prijava je obvezna.");

            return await VOglasDTO(_db.Priljubljeni
                    .Where(p => p.UporabnikId == uporabnikId)
                    .Select(p => p.Oglas)
                    .OrderByDescending(o => o.DatumObjave))
                .ToListAsync();
        }
    }
}
