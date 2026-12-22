using Microsoft.AspNetCore.Mvc; // za spletni API
using Microsoft.EntityFrameworkCore; // za bazo 

namespace Nepremicnine_RGIS.Controllers
{
    [ApiController]
    [Route("api/iskanje")] // url iskanje oglasov
    public class IskanjeController : PrijavljenController 
    {
        public IskanjeController(BazaContext db) : base(db) {} // konstruktor za dotop do baze

        private async Task<List<OglasDTO>> PoisciOglase(IskanjeDTO kriterij) // Tuki prejmemo iskalne kriterije pac od uporabnika (Maribor, 10, 9999999, 100, 200, 4, Stanovanje)
        {
            var poizvedba = _db.Oglasi.AsQueryable();

            if(!string.IsNullOrWhiteSpace(kriterij.Lokacija)) // tuki prevermo ce splkh je lokacija notr
            {
                // lokacija je en niz (mesto, ulica, postna st.), zato iscemo ali jo vsebuje
                var lokacija = kriterij.Lokacija.Trim().ToLower(); // odstranmo presledke pa damo na male crke
                poizvedba = poizvedba.Where(o => o.Lokacija.ToLower().Contains(lokacija)); // pogledamo ce je lokacija oglasa ista kokr lokacija za iskanje
            }
            if(kriterij.MinCena != null) // pregledamo ce je slucajn prazn znotri pa gledamo ustrezne kriterije
                poizvedba = poizvedba.Where(o => o.Cena >= kriterij.MinCena);
            if(kriterij.MaxCena != null) 
                poizvedba = poizvedba.Where(o => o.Cena <= kriterij.MaxCena);
            if(kriterij.MinKvadratura != null) 
                poizvedba = poizvedba.Where(o => o.Kvadratura >= kriterij.MinKvadratura);
            if(kriterij.MaxKvadratura != null) 
                poizvedba = poizvedba.Where(o => o.Kvadratura <= kriterij.MaxKvadratura);
            if(kriterij.SteviloSob != null) 
                poizvedba = poizvedba.Where(o => o.SteviloSob == kriterij.SteviloSob);
            if(kriterij.Tip != null) 
                poizvedba = poizvedba.Where(o => o.Tip == kriterij.Tip);

            // za razvrscanje
            if(kriterij.RazvrstiPo?.ToLower() == "cena")
            {
                poizvedba = kriterij.Smer?.ToLower() == "asc" ? poizvedba.OrderBy(o => o.Cena) : poizvedba.OrderByDescending(o => o.Cena);
            }
            else if(kriterij.RazvrstiPo?.ToLower() == "datum")
            {
                poizvedba = kriterij.Smer?.ToLower() == "asc" ? poizvedba.OrderBy(o => o.DatumObjave) : poizvedba.OrderByDescending(o => o.DatumObjave);
            }
            else
            {
                // to je za ce nic ne damo - najnovejs najprej
                poizvedba = poizvedba.OrderByDescending(o => o.DatumObjave);
            }
            return await poizvedba
                .Select(o => new OglasDTO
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
                })
                .ToListAsync(); // pretvormo v seznam
        }

        // Iskanje po lokaciji pa filtriranje - ubistvi je to tud filtriranj
        [HttpGet] // za pridobivanje podatkov
        public async Task<ActionResult<List<OglasDTO>>> Isci([FromQuery] IskanjeDTO vsi_kriteriji) // vzamemo iz urlja
        {
            var rezultati = await PoisciOglase(vsi_kriteriji); // dobimo seznam oglasov iz zgornje metode glede na podane kriterije

            // TUKI SHRANIMO V ZGODOVINO ISKANJ !!!!
            var uporabnikId = TrenutniUporabnikId(); // dobimo id uporabnika
            if(uporabnikId != null && await _db.Uporabniki.AnyAsync(u => u.Id == uporabnikId)) // pogledamo ce sploh obstaja
            {
                _db.ZgodovinaIskanj.Add(new ZgodovinaIskanja // dodamo v zgodovino iskanja!!!
                {
                    UporabnikId = uporabnikId.Value,
                    Lokacija = vsi_kriteriji.Lokacija?.Trim(),
                    MinCena = vsi_kriteriji.MinCena,
                    MaxCena = vsi_kriteriji.MaxCena,
                    MinKvadratura = vsi_kriteriji.MinKvadratura,
                    MaxKvadratura = vsi_kriteriji.MaxKvadratura,
                    SteviloSob = vsi_kriteriji.SteviloSob,
                    Tip = vsi_kriteriji.Tip,
                    DatumIskanja = DateTime.UtcNow // to je za datum pa cas 
                });
                await _db.SaveChangesAsync(); // shranmo v bazo
            }

            return rezultati; // vrnemo rezultat (seznam ustreznih oglasov)
        }

        // Za prikaz zgodovine!!! Tuki sm mal spremenu glede na kartico ker sem raj nardiu shranjevanje iskanj pa bi pol blo dobesedn skor istzo. Pa un je blo prej narjen ampak mejka sense da je v kodi prej
        [HttpGet("zgodovina")]
        public async Task<ActionResult<List<ZgodovinaIskanjaDTO>>> ZgodovinaIskanj()
        {
            var uporabnikId = TrenutniUporabnikId();
            if(uporabnikId == null)
                return Unauthorized("rabis se prjavt");

            var zgodovina = await _db.ZgodovinaIskanj
                .Where(zgo => zgo.UporabnikId == uporabnikId)
                .OrderByDescending(zgo => zgo.DatumIskanja) // tuki razvrstim po datumi pac od najstarejsa do najnovejsga
                .Select(zgo => new ZgodovinaIskanjaDTO
                {
                    Id = zgo.Id,
                    Lokacija = zgo.Lokacija,
                    MinCena = zgo.MinCena,
                    MaxCena = zgo.MaxCena,
                    MinKvadratura = zgo.MinKvadratura,
                    MaxKvadratura = zgo.MaxKvadratura,
                    SteviloSob = zgo.SteviloSob,
                    Tip = zgo.Tip,
                    DatumIskanja = zgo.DatumIskanja
                })
                .ToListAsync();
            return Ok(zgodovina); // seznam zgodovine
        }

        // SHRANJENAVNJE ISKANJA
        [HttpPost("shranjevanje")] // post api/iskanje/shranjevanje
        public async Task<ActionResult<ShranjenoIskanjeDTO>> ShranjevanjeIskanja(IskanjeDTO kriterij_iskanja)
        {
            var uporabnikId = TrenutniUporabnikId(); // dobimo id od prjavlenga uporabnika
            if(uporabnikId == null) 
                return Unauthorized("Prijava je obvezna."); // 401

            var iskanje = new ShranjenoIskanje // to pol shranmo v bazo
            {
                UporabnikId = uporabnikId.Value,
                Iskalniniz = kriterij_iskanja.Lokacija?.Trim(),
                MinCena = kriterij_iskanja.MinCena,
                MaxCena = kriterij_iskanja.MaxCena,
                MinKvadratura = kriterij_iskanja.MinKvadratura,
                MaxKvadratura = kriterij_iskanja.MaxKvadratura,
                SteviloSob = kriterij_iskanja.SteviloSob,
                Tip = kriterij_iskanja.Tip,
                DatumShranjevanja = DateTime.UtcNow
            };

            _db.ShranjenaIskanja.Add(iskanje); 
            await _db.SaveChangesAsync(); // shranmo v bazo
            return StatusCode(201, VShranjenoDTO(iskanje)); // ce je ok vrne 201
        }

        // PRIKAZ SHRANJENIH ISKAJNJ
        [HttpGet("shranjevanje")]
        public async Task<ActionResult<List<ShranjenoIskanjeDTO>>> ShranjenaIskanja()
        {
            var uporabnikId = TrenutniUporabnikId();
            if(uporabnikId == null) 
                return Unauthorized("Prijava je obvezna.");

            var iskanja = await _db.ShranjenaIskanja
                .Where(s => s.UporabnikId == uporabnikId) // filtriamo skoz shranjena iskanja
                .OrderByDescending(s => s.DatumShranjevanja)
                .ToListAsync();

            var seznam = new List<ShranjenoIskanjeDTO>(); // tuki bomo shranl vsa shranjena iskanja
            foreach (var s in iskanja)
            {
                seznam.Add(VShranjenoDTO(s));
            }
            return seznam; // dobimo seznam vseh shranjenih iskanj od uporabnika
        }

        // UPORABA SHRNAJENEGA ISKANJA
        [HttpGet("shranjevanje/{id:int}/rezultati")] // id rabmo od uporabnika
        public async Task<ActionResult<List<OglasDTO>>> PonovnaUporabaShranjenegaIskanja(int id)
        {
            var uporabnikId = TrenutniUporabnikId();
            if(uporabnikId == null) 
                return Unauthorized("Prijava je obvezna.");

            var s = await _db.ShranjenaIskanja.FirstOrDefaultAsync(s => s.Id == id); // iscemo shranjeno iskanje ko a id enak kot id iz parametru metode
            if(s == null) 
                return NotFound("Ne obstaja.");
            if(s.UporabnikId != uporabnikId) 
                return StatusCode(403, "Neki ni ok");

            var kriteriji = new IskanjeDTO // sestavmo iskalne kriterije kokr jih je uporabnik shranu
            {
                Lokacija = s.Iskalniniz,
                MinCena = s.MinCena,
                MaxCena = s.MaxCena,
                MinKvadratura = s.MinKvadratura,
                MaxKvadratura = s.MaxKvadratura,
                SteviloSob = s.SteviloSob,
                Tip = s.Tip
            };
            return await PoisciOglase(kriteriji); // poisce oglas
        }


        // Urejanje shranjenega iskanja!
        [HttpPut("shranjevanje/{id:int}")]
        public async Task<ActionResult<ShranjenoIskanjeDTO>> UrediShranjenoIskanje(int id, [FromBody] IskanjeDTO kriterij)
        {
            var uporabnikId = TrenutniUporabnikId();
            if(uporabnikId == null)
                return Unauthorized("Mors se prijavit");

            var shranjenoIskanje = await _db.ShranjenaIskanja
                .FirstOrDefaultAsync(shranjen => shranjen.Id == id && shranjen.UporabnikId == uporabnikId);

            if(shranjenoIskanje == null)
                return NotFound("Nic ni shranjeno");

            // Tuki posodobimo oz. pac zamenjamo vrednosti 
            shranjenoIskanje.Iskalniniz = kriterij.Lokacija?.Trim();
            shranjenoIskanje.MinCena = kriterij.MinCena;
            shranjenoIskanje.MaxCena = kriterij.MaxCena;
            shranjenoIskanje.MinKvadratura = kriterij.MinKvadratura;
            shranjenoIskanje.MaxKvadratura = kriterij.MaxKvadratura;
            shranjenoIskanje.SteviloSob = kriterij.SteviloSob;
            shranjenoIskanje.Tip = kriterij.Tip;

            await _db.SaveChangesAsync();
            return Ok(new ShranjenoIskanjeDTO // shranmo v bazo
            {
                Id = shranjenoIskanje.Id,
                Lokacija = shranjenoIskanje.Iskalniniz,
                MinCena = shranjenoIskanje.MinCena,
                MaxCena = shranjenoIskanje.MaxCena,
                MinKvadratura = shranjenoIskanje.MinKvadratura,
                MaxKvadratura = shranjenoIskanje.MaxKvadratura,
                SteviloSob = shranjenoIskanje.SteviloSob,
                Tip = shranjenoIskanje.Tip,
                DatumShranjevanja = shranjenoIskanje.DatumShranjevanja
            });
        }


        private ShranjenoIskanjeDTO VShranjenoDTO(ShranjenoIskanje s)
        {
            return new ShranjenoIskanjeDTO
            {
                Id = s.Id,
                Lokacija = s.Iskalniniz,
                MinCena = s.MinCena,
                MaxCena = s.MaxCena,
                MinKvadratura = s.MinKvadratura,
                MaxKvadratura = s.MaxKvadratura,
                SteviloSob = s.SteviloSob,
                Tip = s.Tip,
                DatumShranjevanja = s.DatumShranjevanja
            };
        }

        // Brisanje shranjenga iskanja
        [HttpDelete("shranjena/{id:int}")]
        public async Task<IActionResult> IzbrisiShranjenoIskanje(int id)
        {
            var uporabnikId = TrenutniUporabnikId();
            if(uporabnikId == null) 
                return Unauthorized("Prijava je obvezna.");

            var shranjeno_iskanje = await _db.ShranjenaIskanja.FirstOrDefaultAsync(s => s.Id == id);
            if(shranjeno_iskanje == null) 
                return NotFound("Ni ga");
            if(shranjeno_iskanje.UporabnikId != uporabnikId)
                return StatusCode(403, "Napaka idja");
            _db.ShranjenaIskanja.Remove(shranjeno_iskanje);
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}