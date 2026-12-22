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
        public enum Rezultat { Uspeh, NeObstaja, SamSebe, ZeBlokiran, SeNiBlokiran }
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

        public async Task<(bool, string?, Uporabnik?)> Prijava(PrijavaDTO dto)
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
                return (false, "Trenutno niste prijavljeni.", null);
            return (true, null, uporabnik);
        }

        public async Task<(bool, string?)> UrediProfil(UrediProfilDTO dto, int trenutniUporabnikId)
        {
            var uporabnik = await db.Uporabniki.FindAsync(trenutniUporabnikId);
            if (uporabnik == null)
                return (false, "Trenutno nisete prijavljeni.");
            bool zasedeno = await db.Uporabniki.AnyAsync(u => u.UporabniskoIme == dto.UporabniskoIme && u.Id != uporabnik.Id);
            if (zasedeno)
                return (false, "Uporabniško ime je že zasedeno");

            uporabnik.UporabniskoIme = dto.UporabniskoIme;

            await db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool, string?)> IzbrisiProfil(int trenutniUporabnikId)
        {
            var uporabnik = await db.Uporabniki.FindAsync(trenutniUporabnikId);
            if (uporabnik == null)
                return (false, "Trenutno nisete prijavljeni");
            db.Uporabniki.Remove(uporabnik);
            await db.SaveChangesAsync();
            return (true, null);
        }

        public async Task<(bool, string?)> SpremembaGesla(SpremembaGeslaDTO dto, int trenutniUporabnikId)
        {
            var uporabnik = await db.Uporabniki.FindAsync(trenutniUporabnikId);
            if (uporabnik == null)
                return (false, "Trenutno nisete prijavljeni");
            var hasher = new PasswordHasher<Uporabnik>();
            var rezultat = hasher.VerifyHashedPassword(uporabnik, uporabnik.GesloHash, dto.StaroGeslo);

            if (rezultat == PasswordVerificationResult.Failed)
            {
                return (false, "Napačno geslo");
            }

            uporabnik.GesloHash = hasher.HashPassword(uporabnik, dto.NovoGeslo);
            await db.SaveChangesAsync();
            return (true, null);
        }

        public enum OcenaRezultat { Uspeh, NeObstaja, SamSebe }
        public async Task<(bool, string?, Rezultat)> OcenjevanjeUporabnika(string username, OceniNajemodajalcaDTO dto, int trenutniUporabnikId)
        {
            var ocenjenProfil = await db.Uporabniki.FirstOrDefaultAsync(u => u.UporabniskoIme == username);

            if (ocenjenProfil == null)
                return (false, "Uporabnik ne obstaja", Rezultat.NeObstaja);

            if (ocenjenProfil.Id == trenutniUporabnikId)
                return (false, "Ne morete oceniti samega sebe", Rezultat.SamSebe);

            var ocena = await db.OceneNajemodajalcev.FirstOrDefaultAsync(o => o.AvtorId == trenutniUporabnikId && o.OcenjeniUporabnikId == ocenjenProfil.Id);

            if (ocena == null)
            {
                db.OceneNajemodajalcev.Add(new OcenaNajemodajalca
                {
                    AvtorId = trenutniUporabnikId,
                    OcenjeniUporabnikId = ocenjenProfil.Id,
                    Zvezdice = dto.Zvezdice
                });
            }
            else
                ocena.Zvezdice = dto.Zvezdice;

            await db.SaveChangesAsync();
            return (true, null, Rezultat.Uspeh);
        }

        public async Task<(bool, string?)> PrepovedObjavljanja(int id)
        {
            var iskanProfil = await db.Uporabniki.FirstOrDefaultAsync(u => u.Id == id);
            if (iskanProfil == null)
                return (false, "Uporabnik s tem id ne obstaja");
            iskanProfil.LahkoObjavlja = false;
            await db.SaveChangesAsync();
            return (true, null);
        }


        public async Task<(bool, string?, Rezultat)> BlokirajUporabnika(string username, int trenutniUporabnikId)
        {
            var blokiran = await db.Uporabniki.FirstOrDefaultAsync(u => u.UporabniskoIme == username);
            if (blokiran == null)
                return (false, "Uporabnik s tem uporabniškim imenom ne obstaja", Rezultat.NeObstaja);
            if (blokiran.Id == trenutniUporabnikId)
                return (false, "Ne morete blokirati samega sebe", Rezultat.SamSebe);

            bool zeBlokiran = await db.BlokiraniUporabniki.AnyAsync(b =>
            b.BlokerId == trenutniUporabnikId && b.BlokiranId == blokiran.Id);
            if (zeBlokiran)
                return (false, "Uporabnik je že blokiran", Rezultat.ZeBlokiran);

            db.BlokiraniUporabniki.Add(new BlokiranUporabnik
            {
                BlokerId = trenutniUporabnikId,
                BlokiranId = blokiran.Id
            });
            await db.SaveChangesAsync();
            return (true, null, Rezultat.Uspeh);
        }
        public async Task<(bool, string?, Rezultat)> OdblokirajUporabnika(string username, int trenutniUporabnikId)
        {
            var blokiran = await db.Uporabniki.FirstOrDefaultAsync(u => u.UporabniskoIme == username);
            if (blokiran == null)
                return (false, "Uporabnik s tem uporabniškim imenom ne obstaja", Rezultat.NeObstaja);
            if (blokiran.Id == trenutniUporabnikId)
                return (false, "Ne morete blokirati samega sebe", Rezultat.SamSebe);

            var blokada = await db.BlokiraniUporabniki.FirstOrDefaultAsync(b =>
            b.BlokerId == trenutniUporabnikId && b.BlokiranId == blokiran.Id);
            if (blokada == null)
                return (false, "Uporabnik še ni blokiran", Rezultat.SeNiBlokiran);

            db.BlokiraniUporabniki.Remove(blokada);
            await db.SaveChangesAsync();
            return (true, null, Rezultat.Uspeh);
        }
    }
}
