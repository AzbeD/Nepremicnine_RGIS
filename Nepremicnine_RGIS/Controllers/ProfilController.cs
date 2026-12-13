using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion.Internal;
using Microsoft.IdentityModel.Tokens;
using System.Data.Common;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using Moq;

namespace Nepremicnine_RGIS.Controllers
{
    [ApiController]
    [Route("api/auth/")]
    public class ProfilController : ControllerBase
    {
        private readonly BazaContext _db;        
        public ProfilController(BazaContext db)
        {
            _db = db;
        }
        private int TrenutniUporabnikid => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

        [HttpPost("registracija")]
        public async Task<IActionResult> Registracija(RegistracijaDTO dto)
        {
            bool obstaja = await _db.Uporabniki.AnyAsync(u => u.UporabniskoIme == dto.UporabniskoIme);
            if (obstaja)
            {
                return Conflict("Uporabniško ime je že zasedeno");
            }

            var hasher = new PasswordHasher<Uporabnik>();

            var uporabnik = new Uporabnik
            {
                UporabniskoIme = dto.UporabniskoIme,
            };
            uporabnik.GesloHash = hasher.HashPassword(uporabnik, dto.Geslo);

            _db.Uporabniki.Add(uporabnik);
            await _db.SaveChangesAsync();

            return StatusCode(201, $"Ustvarjen: {uporabnik.UporabniskoIme}, ID: {uporabnik.Id}");
        }

        [HttpPost("prijava")]
        public async Task<IActionResult> Prijava(PrijavaDTO dto)
        {
            var uporabnik = await _db.Uporabniki.FirstOrDefaultAsync(u => u.UporabniskoIme == dto.UporabniskoIme);
            if(uporabnik == null)
            {
                return Unauthorized("Napačno uporabniško ime ali geslo.");
            }

            var hasher =  new PasswordHasher<Uporabnik>();
            var rezultat = hasher.VerifyHashedPassword(uporabnik, uporabnik.GesloHash, dto.Geslo);

            if(rezultat == PasswordVerificationResult.Failed)
            {
                return Unauthorized("Napačno uporabniško ime ali geslo.");
            }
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
        [HttpPost("odjava")]
        public async Task<IActionResult> Odjava()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Ok();
        }

        [Authorize]
        [HttpPut("uporabnik/uredi")]
        public async Task<IActionResult> UrediProfil(UrediProfilDTO dto)
        {
            var uporabnik = await _db.Uporabniki.FindAsync(TrenutniUporabnikid);
            if (uporabnik == null)
                return NotFound();
            bool zasedeno = await _db.Uporabniki.AnyAsync(u => u.UporabniskoIme == dto.UporabniskoIme && u.Id == uporabnik.Id);
            if (zasedeno)
                return Conflict("Uporabniško ime je že zasedeno");

            uporabnik.UporabniskoIme = dto.UporabniskoIme;

            await _db.SaveChangesAsync();
            return NoContent();
            
        }
    }
}