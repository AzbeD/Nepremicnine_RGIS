using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Nepremicnine_RGIS.Profil;
using System.Security.Claims;

namespace Nepremicnine_RGIS.Controllers
{
    [ApiController]
    [Route("api/profil/")] 
    public class ProfilController : ControllerBase
    {
        private readonly BazaContext db;
        private readonly FunkcijeProfil profil;

        public ProfilController(BazaContext db, FunkcijeProfil profil)
        {
            this.db = db;
            this.profil = profil;
        }
        private int TrenutniUporabnikId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpPost("registracija")]
        public async Task<IActionResult> Registracija(RegistracijaDTO dto)
        {
            var (uspeh, napaka) = await profil.Registracija(dto);
            if(!uspeh)
                return Conflict(napaka);
            return StatusCode(201);
        }

        [HttpPost("prijava")]
        public async Task<IActionResult> Prijava(PrijavaDTO dto)
        {
            var (uspeh, napaka, uporabnik) = await profil.Prijava(dto);
            if (!uspeh)
                return BadRequest("Napačno uporabniško ime ali geslo");

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme),
                new Claim(ClaimTypes.Role, uporabnik.Vloga.ToString())
            };
            var identitedta = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identitedta));
            return Ok();
        }

        [Authorize]
        [HttpGet("trenutni")]
        public async Task<IActionResult> TrenutniUporabnik()
        {
            var (uspeh, napaka, uporabnik) = await profil.TrenutniUporabnik(TrenutniUporabnikId);

            var uporabnikVracanje = await db.Uporabniki.Where(u => u.Id == TrenutniUporabnikId).Select(u => new
            {
            u.Id,
                u.UporabniskoIme,
                u.DatumUstvarjanja,
                u.Priljubljeni,
                u.Oglasi,
                u.Povprasevanja,
                u.ShranjenaIskanja,
            }).FirstOrDefaultAsync();

            return Ok(uporabnikVracanje);
        }

        [Authorize]
        [HttpPost("odjava")]
        public async Task<IActionResult> Odjava()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok();
        }

        [Authorize]
        [HttpPut("uredi")]
        public async Task<IActionResult> UrediProfil(UrediProfilDTO dto)
        {
            var uporabnik = await db.Uporabniki.FindAsync(TrenutniUporabnikId);
            if (uporabnik == null)
                return NotFound();
            bool zasedeno = await db.Uporabniki.AnyAsync(u => u.UporabniskoIme == dto.UporabniskoIme && u.Id != uporabnik.Id);
            if (zasedeno)
                return Conflict("Uporabniško ime je že zasedeno");

            uporabnik.UporabniskoIme = dto.UporabniskoIme;

            await db.SaveChangesAsync();
            return NoContent();
            
        }

        [Authorize]
        [HttpDelete("izbrisi")]
        public async Task<IActionResult> IzbrisiProfil()
        {
            var uporabnik = await db.Uporabniki.FindAsync(TrenutniUporabnikId);
            if (uporabnik == null)
                return NotFound();
            db.Remove(uporabnik);
            await db.SaveChangesAsync();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return NoContent();
        }

        [Authorize]
        [HttpPut("geslo/spremeni")]
        public async Task<IActionResult> SpremembaGesla(SpremembaGeslaDTO dto)
        {
            var uporabnik = await db.Uporabniki.FindAsync(TrenutniUporabnikId);
            if(uporabnik == null)
                return NotFound();
            var hasher = new PasswordHasher<Uporabnik>();
            var rezultat = hasher.VerifyHashedPassword(uporabnik, uporabnik.GesloHash, dto.StaroGeslo);

            if(rezultat == PasswordVerificationResult.Failed)
            {
                return (Unauthorized("Napačno geslo!"));
            }
            uporabnik.GesloHash = hasher.HashPassword(uporabnik, dto.NovoGeslo);
            await db.SaveChangesAsync();
            return Ok();
        }

        [HttpGet("{username}")]
        public async Task<IActionResult> PregledUporabnika(string username)
        {
            var profil = await db.Uporabniki.Where(u => u.UporabniskoIme == username).Select
                (u => new
                {
                    u.Id,
                    u.UporabniskoIme,
                    PovprecnaOcena = db.OceneNajemodajalcev.Where(o => o.OcenjeniUporabnikId == u.Id).Average(o => (double?)o.Zvezdice),
                    SteviloOcen = db.OceneNajemodajalcev.Where(o => o.OcenjeniUporabnikId == u.Id).Count(),
                    u.DatumUstvarjanja,
                    Oglasi = u.Oglasi.Select(o => new { o.Id, o.Naslov })
                }).FirstOrDefaultAsync();
            if (profil == null)
                return NotFound("Uporabnik ne obstaja");
            return Ok(profil);
        }

        [Authorize]
        [HttpPost("oceni/{username}")]
        public async Task<IActionResult> OcenjevanjeUporabnika(string username, OceniNajemodajalcaDTO dto)
        {
            var prijavljenProfil = await db.Uporabniki.FirstOrDefaultAsync(u => u.Id == TrenutniUporabnikId);

            var ocenjenProfil = await db.Uporabniki.FirstOrDefaultAsync(u => u.UporabniskoIme == username);

            if (ocenjenProfil.Id == TrenutniUporabnikId)
                return BadRequest("Ne morete oceniti samega sebe");

            if (ocenjenProfil == null)
                return NotFound("Uporabnik ne obstaja");

            var ocena = await db.OceneNajemodajalcev.FirstOrDefaultAsync(o => o.AvtorId == TrenutniUporabnikId && o.OcenjeniUporabnikId == prijavljenProfil.Id);

            if(ocena == null)
            {
                db.OceneNajemodajalcev.Add(new OcenaNajemodajalca
                {
                    AvtorId = TrenutniUporabnikId,
                    OcenjeniUporabnikId = ocenjenProfil.Id,
                    Zvezdice = dto.Zvezdice
                });
            }
            else
            {
                ocena.Zvezdice = dto.Zvezdice;
            }

            await db.SaveChangesAsync();
            return NoContent();
        }

        [Authorize(Roles = nameof(VlogaUporabnika.Administrator))]
        [HttpPut("prepoved/{id}")]
        public async Task<IActionResult> PrepovedObjavljanja(int id)
        {
            var iskanProfil = await db.Uporabniki.FirstOrDefaultAsync(u => u.Id == id);
            if (iskanProfil == null)
                return NotFound("Uporabnik s tem id ne obstaja");
            iskanProfil.LahkoObjavlja = false;
            await db.SaveChangesAsync();
            return NoContent();
        }

        [Authorize]
        [HttpPost("blokiraj/{username}")]
        public async Task<IActionResult> BlokirajUporabnika(string username)
        {
            var (uspeh, napaka, status) = await profil.BlokirajUporabnika(username, TrenutniUporabnikId);
            if (!uspeh && status == FunkcijeProfil.BlokadaRezultat.NeObstaja)
                return NotFound(napaka);
            else if (!uspeh && status == FunkcijeProfil.BlokadaRezultat.SamSebe)
                return BadRequest(napaka);
            else if (!uspeh && status == FunkcijeProfil.BlokadaRezultat.ZeBlokiran)
                return Conflict(napaka);
            return NoContent();
        }
    }
}