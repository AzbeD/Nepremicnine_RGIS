using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Nepremicnine_RGIS.Profil
{
    public class FunkcijeProfil
    {
        private readonly BazaContext db;
        public FunkcijeProfil(BazaContext db)
        {
            this.db = db;
        }

        public async Task<(bool, string?)> Registracija(RegistracijaDTO dto)
        {
            bool obstaja = await db.Uporabniki.AnyAsync(u => u.UporabniskoIme == dto.UporabniskoIme);
            if (obstaja)
            {
                return (false, "Uporabniško ime je že zasedeno");
            }

            var hasher = new PasswordHasher<Uporabnik>();

            var uporabnik = new Uporabnik
            {
                UporabniskoIme = dto.UporabniskoIme,
                Vloga = VlogaUporabnika.Uporabnik
            };
            uporabnik.GesloHash = hasher.HashPassword(uporabnik, dto.Geslo);
            db.Uporabniki.Add(uporabnik);
            await db.SaveChangesAsync();
            return (true, null);
        }

        //public async Task<(bool, string?)> Prijava(PrijavaDTO dto)
        //{
        //    var uporabnik = await db.Uporabniki.FirstOrDefaultAsync(u => u.UporabniskoIme == dto.UporabniskoIme);
        //    if (uporabnik == null)
        //    {
        //        return (false, "Napačno uporabniško ime ali geslo.");
        //    }

        //    var hasher = new PasswordHasher<Uporabnik>();
        //    var rezultat = hasher.VerifyHashedPassword(uporabnik, uporabnik.GesloHash, dto.Geslo);

        //    if (rezultat == PasswordVerificationResult.Failed)
        //    {
        //        return (false, "Napačno uporabniško ime ali geslo.");
        //    }
        //    var claims = new List<Claim>
        //    {
        //        new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
        //        new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme),
        //        new Claim(ClaimTypes.Role, uporabnik.Vloga.ToString())
        //    };
        //    var identitedta = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        //    await HttpContext.SignInAsync(
        //        CookieAuthenticationDefaults.AuthenticationScheme,
        //        new ClaimsPrincipal(identitedta));
        //    return (true, null);
        //}
    }
}
