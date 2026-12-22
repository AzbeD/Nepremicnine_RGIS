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

            if (!uspeh) 
                return Unauthorized(napaka);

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
            var (uspeh, napaka) = await profil.UrediProfil(dto, TrenutniUporabnikId);

            if (!uspeh)
                return Conflict(napaka);
            return NoContent();
        }

        [Authorize]
        [HttpDelete("izbrisi")]
        public async Task<IActionResult> IzbrisiProfil()
        {
            var (uspeh, napaka) = await profil.IzbrisiProfil(TrenutniUporabnikId);
            if (!uspeh)
                return NotFound();
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return NoContent();
        }

        [Authorize]
        [HttpPut("geslo/spremeni")]
        public async Task<IActionResult> SpremembaGesla(SpremembaGeslaDTO dto)
        {
            var (uspeh, napaka) = await profil.SpremembaGesla(dto, TrenutniUporabnikId);
            if (!uspeh)
                return Unauthorized(napaka);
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
            var (uspeh, napaka, status) = await profil.OcenjevanjeUporabnika(username, dto, TrenutniUporabnikId);

            if (!uspeh && status == FunkcijeProfil.Rezultat.NeObstaja)
                return NotFound(napaka);
            else if (!uspeh && status == FunkcijeProfil.Rezultat.SamSebe)
                return BadRequest(napaka);
            return NoContent();
        }

        [Authorize(Roles = nameof(VlogaUporabnika.Administrator))]
        [HttpPut("prepoved/{id}")]
        public async Task<IActionResult> PrepovedObjavljanja(int id)
        {
            var (uspeh, napaka) = await profil.PrepovedObjavljanja(id);
            if (!uspeh)
                return NotFound(napaka);
            return NoContent();
        }

        [Authorize]
        [HttpPost("blokiraj/{username}")]
        public async Task<IActionResult> BlokirajUporabnika(string username)
        {
            var (uspeh, napaka, status) = await profil.BlokirajUporabnika(username, TrenutniUporabnikId);
            if (!uspeh && status == FunkcijeProfil.Rezultat.NeObstaja)
                return NotFound(napaka);
            else if (!uspeh && status == FunkcijeProfil.Rezultat.SamSebe)
                return BadRequest(napaka);
            else if (!uspeh && status == FunkcijeProfil.Rezultat.ZeBlokiran)
                return Conflict(napaka);
            return NoContent();
        }

        [Authorize]
        [HttpPost("odblokiraj/{username}")]
        public async Task<IActionResult> OdblokirajUporabnika(string username)
        {
            var (uspeh, napaka, status) = await profil.OdblokirajUporabnika(username, TrenutniUporabnikId);
            if (!uspeh && status == FunkcijeProfil.Rezultat.NeObstaja)
                return NotFound(napaka);
            else if (!uspeh && status == FunkcijeProfil.Rezultat.SamSebe)
                return BadRequest(napaka);
            else if (!uspeh && status == FunkcijeProfil.Rezultat.SeNiBlokiran)
                return Conflict(napaka);
            return NoContent();
        }

    }
}