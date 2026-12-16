using Microsoft.AspNetCore.Mvc; // za spletni API
using Microsoft.EntityFrameworkCore; // za bazo 

namespace Nepremicnine_RGIS.Controllers
{
    [ApiController]
    [Route("api/iskanje")] // url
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

            return await poizvedba
                .OrderByDescending(o => o.DatumObjave) // razvrstimo po datumi objave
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
    }
}