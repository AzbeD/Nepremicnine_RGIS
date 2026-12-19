using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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

        public async Task<(bool, string?, Uporabnik)> Prijava(PrijavaDTO dto)
        {
            var uporabnik = await db.Uporabniki.FirstOrDefaultAsync(u => u.UporabniskoIme == dto.UporabniskoIme);
            if (uporabnik == null)
            {
                return (false, "Napačno uporabniško ime ali geslo.", uporabnik!);
            }

            var hasher = new PasswordHasher<Uporabnik>();
            var rezultat = hasher.VerifyHashedPassword(uporabnik, uporabnik.GesloHash, dto.Geslo);

            if (rezultat == PasswordVerificationResult.Failed)
            {
                return (false, "Napačno uporabniško ime ali geslo.", uporabnik!);
            }

            return (true, null, uporabnik);
        }   

        public async Task<(bool, string?, Uporabnik?)> TrenutniUporabnik(int trenutniUporabnikId)
        {

            var uporabnik = await db.Uporabniki.FirstOrDefaultAsync(u => u.Id == trenutniUporabnikId);

            if (uporabnik == null)
                return (false, "Trenutno nisete prijavljeni.", null);
            return (true, null, uporabnik);
        }


        public enum BlokadaRezultat { Uspeh, NeObstaja, SamSebe, ZeBlokiran }
        public async Task<(bool, string?, BlokadaRezultat)> BlokirajUporabnika(string username, int trenutniUporabnikId)
        {
            var blokiran = await db.Uporabniki.FirstOrDefaultAsync(u => u.UporabniskoIme == username);
            if (blokiran == null)
                return (false, "Uporabnik s tem uporabniškim imenom ne obstaja", BlokadaRezultat.NeObstaja);
            if (blokiran.Id == trenutniUporabnikId)
                return (false, "Ne morete blokirati samega sebe", BlokadaRezultat.SamSebe);

            bool zeBlokiran = await db.BlokiraniUporabniki.AnyAsync(b =>
            b.BlokerId == trenutniUporabnikId && b.BlokiranId == blokiran.Id);
            if (zeBlokiran)
                return (false, "Uporabnik je že blokiran", BlokadaRezultat.ZeBlokiran);

            db.BlokiraniUporabniki.Add(new BlokiranUporabnik
            {
                BlokerId = trenutniUporabnikId,
                BlokiranId = blokiran.Id
            });
            await db.SaveChangesAsync();
            return (true, null, BlokadaRezultat.Uspeh);
        }
    }
}
