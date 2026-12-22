using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Nepremicnine_RGIS.Controllers;
using System.ComponentModel.DataAnnotations;
using Nepremicnine_RGIS.Profil;

namespace Nepremicnine_RGIS.Tests
{
    [TestClass]
    public sealed class Testi
    {
        private BazaContext NovaBaza()
        {
            var options = new DbContextOptionsBuilder<BazaContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            return new BazaContext(options);
        }

        private static OglasiController OglasiKontroler(BazaContext db, int? uporabnikId)
        {
            var identiteta = uporabnikId == null
                ? new ClaimsIdentity()
                : new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, uporabnikId.Value.ToString()) }, "Test");

            return new OglasiController(db)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identiteta) }
                }
            };
        }


        private static IskanjeController IskanjeKontroler(BazaContext db, int? uporabnikId) // prejmemo testno bazo, id uporabnika
        {
            var identiteta = uporabnikId == null ? new ClaimsIdentity(): new ClaimsIdentity(new[] {new Claim(ClaimTypes.NameIdentifier, uporabnikId.Value.ToString())}, "Test"); // prevermo al obstaja al ne
            return new IskanjeController(db)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext
                    {
                        User = new ClaimsPrincipal(identiteta) // ustvarmo uporabnika
                    }
                }
            };
        }


        private static Uporabnik DodajUporabnika(BazaContext db, string ime, VlogaUporabnika vloga = VlogaUporabnika.Uporabnik, bool lahkoObjavlja = true)
        {
            var u = new Uporabnik { UporabniskoIme = ime, GesloHash = "x", Vloga = vloga, LahkoObjavlja = lahkoObjavlja };
            db.Uporabniki.Add(u);
            db.SaveChanges();
            return u;
        }

        private static Oglas DodajOglas(BazaContext db, int prodajalecId, decimal cena = 100000)
        {
            var o = new Oglas
            {
                ProdajalecId = prodajalecId,
                Naslov = "Testni oglas",
                Opis = "Opis",
                Cena = cena,
                Lokacija = "Maribor",
                Kvadratura = 50,
                Tip = TipNepremicnine.Stanovanje
            };
            db.Oglasi.Add(o);
            db.SaveChanges();
            return o;
        }

        private static UstvariOglasDTO NovOglasDTO() => new UstvariOglasDTO
        {
            Naslov = "Stanovanje v centru",
            Opis = "Svetlo stanovanje",
            Cena = 150000,
            Lokacija = "Maribor",
            Kvadratura = 55,
            SteviloSob = 2,
            Tip = TipNepremicnine.Stanovanje
        };

        [TestMethod]
        public async Task TestUstvariOglasOK()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");

            var result = await OglasiKontroler(db, prodajalec.Id).Ustvari(NovOglasDTO());

            var created = Assert.IsInstanceOfType<CreatedAtActionResult>(result.Result);
            var oglas = Assert.IsInstanceOfType<OglasDTO>(created.Value);
            Assert.AreEqual("Stanovanje v centru", oglas.Naslov);
            Assert.AreEqual(2, oglas.SteviloSob);
            Assert.AreEqual(prodajalec.Id, oglas.ProdajalecId);
            Assert.AreEqual(1, await db.Oglasi.CountAsync());
        }

        [TestMethod]
        public async Task TestUstvariOglasBrezPrijave()
        {
            var db = NovaBaza();

            var result = await OglasiKontroler(db, null).Ustvari(NovOglasDTO());

            Assert.IsInstanceOfType<UnauthorizedObjectResult>(result.Result);
            Assert.AreEqual(0, await db.Oglasi.CountAsync());
        }

        [TestMethod]
        public async Task TestUstvariOglasBrezPravice()
        {
            var db = NovaBaza();
            var u = DodajUporabnika(db, "blokiran", lahkoObjavlja: false);

            var result = await OglasiKontroler(db, u.Id).Ustvari(NovOglasDTO());

            var status = Assert.IsInstanceOfType<ObjectResult>(result.Result);
            Assert.AreEqual(403, status.StatusCode);
        }

        [TestMethod]
        public async Task TestPodrobnostiPovecaOglede()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var oglas = DodajOglas(db, prodajalec.Id);

            await OglasiKontroler(db, kupec.Id).Podrobnosti(oglas.Id);
            var result = await OglasiKontroler(db, null).Podrobnosti(oglas.Id);

            Assert.AreEqual(2, result.Value!.SteviloOgledov);
        }

        [TestMethod]
        public async Task TestPodrobnostiLastnikNePovecaOgledov()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var oglas = DodajOglas(db, prodajalec.Id);

            var result = await OglasiKontroler(db, prodajalec.Id).Podrobnosti(oglas.Id);

            Assert.AreEqual(0, result.Value!.SteviloOgledov);
        }

        [TestMethod]
        public async Task TestPodrobnostiNeobstojecOglas()
        {
            var result = await OglasiKontroler(NovaBaza(), null).Podrobnosti(999);

            Assert.IsInstanceOfType<NotFoundObjectResult>(result.Result);
        }

        [TestMethod]
        public async Task TestUrediLastnik()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var oglas = DodajOglas(db, prodajalec.Id);

            var result = await OglasiKontroler(db, prodajalec.Id).Uredi(oglas.Id, new UrediOglasDTO { Cena = 90000 });

            Assert.AreEqual(90000, result.Value!.Cena);
            Assert.AreEqual("Testni oglas", result.Value.Naslov);
        }

        [TestMethod]
        public async Task TestUrediTujOglas()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var drug = DodajUporabnika(db, "drug");
            var oglas = DodajOglas(db, prodajalec.Id);

            var result = await OglasiKontroler(db, drug.Id).Uredi(oglas.Id, new UrediOglasDTO { Cena = 1 });

            var status = Assert.IsInstanceOfType<ObjectResult>(result.Result);
            Assert.AreEqual(403, status.StatusCode);
            Assert.AreEqual(100000, (await db.Oglasi.FindAsync(oglas.Id))!.Cena);
        }

        [TestMethod]
        public async Task TestIzbrisiLastnik()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var oglas = DodajOglas(db, prodajalec.Id);

            var result = await OglasiKontroler(db, prodajalec.Id).Izbrisi(oglas.Id);

            Assert.IsInstanceOfType<NoContentResult>(result);
            Assert.AreEqual(0, await db.Oglasi.CountAsync());
        }

        [TestMethod]
        public async Task TestIzbrisiAdministrator()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var admin = DodajUporabnika(db, "admin", VlogaUporabnika.Administrator);
            var oglas = DodajOglas(db, prodajalec.Id);

            var result = await OglasiKontroler(db, admin.Id).Izbrisi(oglas.Id);

            Assert.IsInstanceOfType<NoContentResult>(result);
            Assert.AreEqual(0, await db.Oglasi.CountAsync());
        }

        [TestMethod]
        public async Task TestIzbrisiTujOglas()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var drug = DodajUporabnika(db, "drug");
            var oglas = DodajOglas(db, prodajalec.Id);

            var result = await OglasiKontroler(db, drug.Id).Izbrisi(oglas.Id);

            var status = Assert.IsInstanceOfType<ObjectResult>(result);
            Assert.AreEqual(403, status.StatusCode);
            Assert.AreEqual(1, await db.Oglasi.CountAsync());
        }

        [TestMethod]
        public async Task TestOznaciOddano()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var oglas = DodajOglas(db, prodajalec.Id);

            var result = await OglasiKontroler(db, prodajalec.Id).OznaciOddano(oglas.Id, new OddanoDTO { JeOddano = true });

            Assert.IsInstanceOfType<NoContentResult>(result);
            Assert.IsTrue((await db.Oglasi.FindAsync(oglas.Id))!.JeOddano);
        }

        [TestMethod]
        public async Task TestMojiOglasiSamoSvoji()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var drug = DodajUporabnika(db, "drug");
            DodajOglas(db, prodajalec.Id);
            DodajOglas(db, prodajalec.Id);
            DodajOglas(db, drug.Id);

            var result = await OglasiKontroler(db, prodajalec.Id).MojiOglasi();

            Assert.AreEqual(2, result.Value!.Count);
            Assert.IsTrue(result.Value.All(o => o.ProdajalecId == prodajalec.Id));
        }

        [TestMethod]
        public async Task TestPriljubljeniDodajInSeznam()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var oglas = DodajOglas(db, prodajalec.Id);
            var kontroler = OglasiKontroler(db, kupec.Id);

            var dodaj = await kontroler.DodajMedPriljubljene(oglas.Id);
            await kontroler.DodajMedPriljubljene(oglas.Id);
            var seznam = await kontroler.MojiPriljubljeni();

            var status = Assert.IsInstanceOfType<StatusCodeResult>(dodaj);
            Assert.AreEqual(201, status.StatusCode);
            Assert.AreEqual(1, seznam.Value!.Count);
            Assert.AreEqual(1, seznam.Value[0].SteviloPriljubljenih);
        }

        [TestMethod]
        public async Task TestPriljubljeniOdstrani()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var oglas = DodajOglas(db, prodajalec.Id);
            var kontroler = OglasiKontroler(db, kupec.Id);
            await kontroler.DodajMedPriljubljene(oglas.Id);

            var result = await kontroler.OdstraniIzPriljubljenih(oglas.Id);

            Assert.IsInstanceOfType<NoContentResult>(result);
            Assert.AreEqual(0, await db.Priljubljeni.CountAsync());
        }

        [TestMethod]
        public async Task TestPrijavaOglasaDvakrat()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var oglas = DodajOglas(db, prodajalec.Id);
            var kontroler = OglasiKontroler(db, kupec.Id);
            var dto = new PrijavaOglasaDTO { Razlog = "Lazen oglas" };

            var prva = await kontroler.PrijaviOglas(oglas.Id, dto);
            var druga = await kontroler.PrijaviOglas(oglas.Id, dto);

            Assert.AreEqual(201, Assert.IsInstanceOfType<StatusCodeResult>(prva).StatusCode);
            Assert.IsInstanceOfType<ConflictObjectResult>(druga);
            Assert.AreEqual(1, await db.Prijave.CountAsync());
        }

        [TestMethod]
        public async Task TestPrijaveSamoAdministrator()
        {
            var db = NovaBaza();
            var kupec = DodajUporabnika(db, "kupec");
            var admin = DodajUporabnika(db, "admin", VlogaUporabnika.Administrator);

            var kupecResult = await OglasiKontroler(db, kupec.Id).SeznamPrijav();
            var adminResult = await OglasiKontroler(db, admin.Id).SeznamPrijav();

            Assert.AreEqual(403, Assert.IsInstanceOfType<ObjectResult>(kupecResult.Result).StatusCode);
            Assert.IsNotNull(adminResult.Value);
        }

        [TestMethod]
        public async Task TestOcenaPrepiseStaro()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var oglas = DodajOglas(db, prodajalec.Id);
            var kontroler = OglasiKontroler(db, kupec.Id);

            await kontroler.OceniOglas(oglas.Id, new OcenaOglasaDTO { Zvezdice = 2 });
            await kontroler.OceniOglas(oglas.Id, new OcenaOglasaDTO { Zvezdice = 5 });
            var podrobnosti = await OglasiKontroler(db, prodajalec.Id).Podrobnosti(oglas.Id);

            Assert.AreEqual(1, podrobnosti.Value!.SteviloOcen);
            Assert.AreEqual(5, podrobnosti.Value.PovprecnaOcena);
        }

        [TestMethod]
        public async Task TestOcenaSvojegaOglasa()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var oglas = DodajOglas(db, prodajalec.Id);

            var result = await OglasiKontroler(db, prodajalec.Id).OceniOglas(oglas.Id, new OcenaOglasaDTO { Zvezdice = 5 });

            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
            Assert.AreEqual(0, await db.OceneOglasov.CountAsync());
        }

        [TestMethod]
        public void Registracija_PrekratkoGeslo_DtoNiVeljaven()
        {
            var dto = new RegistracijaDTO { UporabniskoIme = "janez", Geslo = "abc" };
            var napake = new List<ValidationResult>();

            bool veljaven = Validator.TryValidateObject(
                dto, new ValidationContext(dto), napake, true);

            Assert.IsFalse(veljaven);
        }


        [TestMethod]
        public async Task TestIskanjePoLokaciji() // Tuki prevermo ce nnajdve pravilno oglase glede na lokacijo
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");

            var oglas1 = DodajOglas(db, prodajalec.Id);
            oglas1.Lokacija = "Maribor";

            var oglas2 = DodajOglas(db, prodajalec.Id);
            oglas2.Lokacija = "Ljubljana";

            await db.SaveChangesAsync();
            var kriterij = new IskanjeDTO
            {
                Lokacija = "Maribor"
            };
            
            var result = await IskanjeKontroler(db, null).Isci(kriterij);
            Assert.AreEqual(1, result.Value!.Count); // prevermo ce dobimo sam 1 oglas
            Assert.AreEqual("Maribor", result.Value[0].Lokacija); // prevermo ce je Maribor
        }


        [TestMethod]
        public async Task TestIskanjePoKriterijih() // za filtrwe
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");

            var oglas1 = DodajOglas(db, prodajalec.Id, 150000);
            oglas1.Kvadratura = 75;
            oglas1.SteviloSob = 3;
            oglas1.Tip = TipNepremicnine.Stanovanje;

            var oglas2 = DodajOglas(db, prodajalec.Id, 250000);
            oglas2.Kvadratura = 120;
            oglas2.SteviloSob = 4;
            oglas2.Tip = TipNepremicnine.Stanovanje;

            await db.SaveChangesAsync();
            var kriterij = new IskanjeDTO
            {
                MinCena = 100000,
                MaxCena = 200000,
                MinKvadratura = 50,
                MaxKvadratura = 100,
                SteviloSob = 3,
                Tip = TipNepremicnine.Stanovanje
            };

            var result = await IskanjeKontroler(db, null).Isci(kriterij);
            Assert.AreEqual(1, result.Value!.Count);
            Assert.AreEqual(150000, result.Value[0].Cena);
            Assert.AreEqual(75, result.Value[0].Kvadratura);
            Assert.AreEqual(3, result.Value[0].SteviloSob);
            Assert.AreEqual(TipNepremicnine.Stanovanje, result.Value[0].Tip);
        }


        [TestMethod]
        public async Task TestIskanjeShraniZgodovino() // za zgodovino iskanja
        {
            var db = NovaBaza();
            var uporabnik = DodajUporabnika(db, "janez");
            var kriterij = new IskanjeDTO
            {
                Lokacija = "Maribor",
                MinCena = 100000,
                MaxCena = 200000,
                MinKvadratura = 50,
                MaxKvadratura = 100,
                SteviloSob = 3,
                Tip = TipNepremicnine.Stanovanje
            };

            var result = await IskanjeKontroler(db, uporabnik.Id).Isci(kriterij);
            var zgodovina = await db.ZgodovinaIskanj.FirstAsync();
            Assert.IsNotNull(result.Value);
            Assert.AreEqual(1, await db.ZgodovinaIskanj.CountAsync());
            Assert.AreEqual(uporabnik.Id, zgodovina.UporabnikId);
            Assert.AreEqual("Maribor", zgodovina.Lokacija);
            Assert.AreEqual(100000, zgodovina.MinCena);
            Assert.AreEqual(200000, zgodovina.MaxCena);
            Assert.AreEqual(3, zgodovina.SteviloSob);
            Assert.AreEqual(TipNepremicnine.Stanovanje, zgodovina.Tip);
        }

        // Test za prikaz zgodovine iskanj!!
        [TestMethod] 
        public async Task TestPridobivanjeZgodovineIskanj()
        {
            using var db = NovaBaza();
            var uporabnik1 = DodajUporabnika(db, "prvi");
            var uporabnik2 = DodajUporabnika(db, "drugi");

            // Tuki nafilamo notr podatke za iskanje
            db.ZgodovinaIskanj.Add(new ZgodovinaIskanja
            {
                UporabnikId = uporabnik1.Id,
                Lokacija = "Maribor",
                MinCena = 100000,
                MaxCena = 200000,
                MinKvadratura = 50,
                MaxKvadratura = 100,
                SteviloSob = 3,
                Tip = TipNepremicnine.Stanovanje,
                DatumIskanja = DateTime.UtcNow.AddDays(-2)
            });
            db.ZgodovinaIskanj.Add(new ZgodovinaIskanja
            {
                UporabnikId = uporabnik1.Id,
                Lokacija = "Ljubljana",
                MinCena = 150000,
                MaxCena = 300000,
                SteviloSob = 4,
                Tip = TipNepremicnine.Stanovanje,
                DatumIskanja = DateTime.UtcNow.AddDays(-1)
            });
            db.ZgodovinaIskanj.Add(new ZgodovinaIskanja
            {
                UporabnikId = uporabnik2.Id,
                Lokacija = "Celje",
                MinCena = 80000,
                DatumIskanja = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            var kontroler = IskanjeKontroler(db, uporabnik1.Id);

            // tuki dobim zgodobino za 1 
            var odgovor = await kontroler.ZgodovinaIskanj();
            var rezultat = odgovor.Result as OkObjectResult;
            Assert.IsNotNull(rezultat);
            var seznam = rezultat.Value as List<ZgodovinaIskanjaDTO>; // tuki dobim seznam zgodovine

            Assert.IsNotNull(seznam);
            Assert.AreEqual(2, seznam.Count);
            Assert.AreEqual("Ljubljana", seznam[0].Lokacija);
            Assert.AreEqual("Maribor", seznam[1].Lokacija);
            Assert.AreEqual(150000, seznam[0].MinCena);
            Assert.AreEqual(300000, seznam[0].MaxCena);
            Assert.AreEqual(4, seznam[0].SteviloSob);
            Assert.AreEqual(TipNepremicnine.Stanovanje, seznam[0].Tip);
        }



        [TestMethod] // Shranjevanje iskanja
        public async Task TestShranjevanjeIskanja()
        {
            using var db = NovaBaza();
            var uporabnik = DodajUporabnika(db, "testni");

            var kriteriji = new IskanjeDTO
            {
                Lokacija = "  Maribor  ",
                MinCena = 100000,
                MaxCena = 200000,
                MinKvadratura = 50,
                MaxKvadratura = 100,
                SteviloSob = 3,
                Tip = TipNepremicnine.Stanovanje
            };

            var kontroler = IskanjeKontroler(db, uporabnik.Id);

            // za shrnajevanje iskanja
            var odgovor = await kontroler.ShranjevanjeIskanja(kriteriji);
            var rezultat = odgovor.Result as ObjectResult;
            Assert.IsNotNull(rezultat);
            Assert.AreEqual(201, rezultat.StatusCode);

            // Prevermo ce je shranjen v bazo
            var shranjeno = await db.ShranjenaIskanja.FirstOrDefaultAsync();
            Assert.IsNotNull(shranjeno);
            Assert.AreEqual(uporabnik.Id, shranjeno.UporabnikId);
            Assert.AreEqual("Maribor", shranjeno.Iskalniniz);
            Assert.AreEqual(100000, shranjeno.MinCena);
            Assert.AreEqual(200000, shranjeno.MaxCena);
            Assert.AreEqual(50, shranjeno.MinKvadratura);
            Assert.AreEqual(100, shranjeno.MaxKvadratura);
            Assert.AreEqual(3, shranjeno.SteviloSob);
            Assert.AreEqual(TipNepremicnine.Stanovanje, shranjeno.Tip);
        }


        [TestMethod] // Pridobiavnje shrnajenih iskanj
        public async Task TestPridobivanjeShranjeniIskanj()
        {
            using var db = NovaBaza();
            var uporabnik1 = DodajUporabnika(db, "prvi");
            var uporabnik2 = DodajUporabnika(db, "drugi");

            // Shranmo dve iskanji
            db.ShranjenaIskanja.Add(new ShranjenoIskanje
            {
                UporabnikId = uporabnik1.Id,
                Iskalniniz = "Maribor",
                MinCena = 100000,
                DatumShranjevanja = DateTime.UtcNow.AddDays(-2)
            });
            db.ShranjenaIskanja.Add(new ShranjenoIskanje
            {
                UporabnikId = uporabnik1.Id,
                Iskalniniz = "Ljubljana",
                MinCena = 150000,
                DatumShranjevanja = DateTime.UtcNow.AddDays(-1)
            });

            // isto sam za druzga
            db.ShranjenaIskanja.Add(new ShranjenoIskanje
            {
                UporabnikId = uporabnik2.Id,
                Iskalniniz = "Celje",
                MinCena = 80000,
                DatumShranjevanja = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            var kontroler = IskanjeKontroler(db, uporabnik1.Id);
            var odgovor = await kontroler.ShranjenaIskanja();
            var seznam = odgovor.Value;

            Assert.IsNotNull(seznam);

            // prvi more dobit 2 iskanji
            Assert.AreEqual(2, seznam.Count);
            Assert.AreEqual("Ljubljana", seznam[0].Lokacija);
            Assert.AreEqual("Maribor", seznam[1].Lokacija);
        }

        [TestMethod] // ponovna uporaba
        public async Task TestPonovnaUporabaShranjengaIskanja()
        {
            using var db = NovaBaza();
            var uporabnik = DodajUporabnika(db, "testni");
            var oglas = DodajOglas(db, uporabnik.Id, 150000);

            oglas.Lokacija = "Maribor";
            oglas.Kvadratura = 75;
            oglas.SteviloSob = 3;
            oglas.Tip = TipNepremicnine.Stanovanje;

            await db.SaveChangesAsync();

            // Ustvarmo shranjeno iskanje
            var shranjenoIskanje = new ShranjenoIskanje
            {
                UporabnikId = uporabnik.Id,
                Iskalniniz = "Maribor",
                MinCena = 100000,
                MaxCena = 200000,
                MinKvadratura = 50,
                MaxKvadratura = 100,
                SteviloSob = 3,
                Tip = TipNepremicnine.Stanovanje,
                DatumShranjevanja = DateTime.UtcNow
            };

            db.ShranjenaIskanja.Add(shranjenoIskanje);
            await db.SaveChangesAsync();
            var kontroler = IskanjeKontroler(db, uporabnik.Id);
            var odgovor = await kontroler.PonovnaUporabaShranjenegaIskanja(shranjenoIskanje.Id);
            var rezultati = odgovor.Value;

            Assert.IsNotNull(rezultati);
            Assert.AreEqual(1, rezultati.Count);

            // Pogledamo ce so pravi oglasi
            Assert.AreEqual(oglas.Id, rezultati[0].Id);
            Assert.AreEqual("Maribor", rezultati[0].Lokacija);
            Assert.AreEqual(150000, rezultati[0].Cena);
            Assert.AreEqual(75, rezultati[0].Kvadratura);
            Assert.AreEqual(3, rezultati[0].SteviloSob);
            Assert.AreEqual(TipNepremicnine.Stanovanje, rezultati[0].Tip);
        }

        // za urejanje shranjenih iskanj. Tetstiramo ce se ok spremenijo podatki npr. cena pa ce je vse ok v pb
        [TestMethod]
        public async Task TestUrediShranjenoIskanje()
        {
            using var db = NovaBaza();
            var uporabnik = DodajUporabnika(db, "brin_test");
            var shranjeno = new ShranjenoIskanje
            {
                UporabnikId = uporabnik.Id,
                Iskalniniz = "Maribor",
                MinCena = 100000,
                MaxCena = 200000,
                MinKvadratura = 50,
                MaxKvadratura = 100,
                SteviloSob = 3,
                Tip = TipNepremicnine.Stanovanje,
                ObvestilaVklopljena = true
            };
            db.ShranjenaIskanja.Add(shranjeno);
            await db.SaveChangesAsync();

            var id = shranjeno.Id;
            var datumShranjevanja = shranjeno.DatumShranjevanja;
            var kontroler = IskanjeKontroler(db, uporabnik.Id);
            var kriterij = new IskanjeDTO
            {
                Lokacija = "Ljubljana",
                MinCena = 150000,
                MaxCena = 300000,
                MinKvadratura = 60,
                MaxKvadratura = 120,
                SteviloSob = 4,
                Tip = TipNepremicnine.Stanovanje
            };

            var odgovor = await kontroler.UrediShranjenoIskanje(id, kriterij);
            var rezultat = odgovor.Result as OkObjectResult;
            Assert.IsNotNull(rezultat);

            var dto = rezultat.Value as ShranjenoIskanjeDTO;
            Assert.IsNotNull(dto);
            Assert.AreEqual(id, dto.Id);
            Assert.AreEqual("Ljubljana", dto.Lokacija);
            Assert.AreEqual(150000, dto.MinCena);
            Assert.AreEqual(300000, dto.MaxCena);
            Assert.AreEqual(60, dto.MinKvadratura);
            Assert.AreEqual(120, dto.MaxKvadratura);
            Assert.AreEqual(4, dto.SteviloSob);
            Assert.AreEqual(TipNepremicnine.Stanovanje, dto.Tip);
            Assert.AreEqual(datumShranjevanja, dto.DatumShranjevanja);

            var posodobljeno = await db.ShranjenaIskanja.FindAsync(id);
            Assert.IsNotNull(posodobljeno);
            Assert.AreEqual("Ljubljana", posodobljeno.Iskalniniz);
            Assert.AreEqual(150000, posodobljeno.MinCena);
            Assert.AreEqual(300000, posodobljeno.MaxCena);
            Assert.IsTrue(posodobljeno.ObvestilaVklopljena);
        }



        // Za razvrscanje rezultatu iskanj
        [TestMethod]
        public async Task TestRazvrscanjeRezultatov()
        {
            using var db = NovaBaza();
            var uporabnik = DodajUporabnika(db, "TestniUporabnik");

            db.Oglasi.AddRange(
                new Oglas
                {
                    ProdajalecId = uporabnik.Id,
                    Naslov = "Oglas A",
                    Opis = "Testni oglas A",
                    Cena = 200000,
                    Lokacija = "Maribor",
                    Kvadratura = 80,
                    SteviloSob = 3,
                    Tip = TipNepremicnine.Stanovanje,
                    DatumObjave = DateTime.UtcNow.AddDays(-3)
                },
                new Oglas
                {
                    ProdajalecId = uporabnik.Id,
                    Naslov = "Oglas B",
                    Opis = "Testni oglas B",
                    Cena = 100000,
                    Lokacija = "Maribor",
                    Kvadratura = 60,
                    SteviloSob = 2,
                    Tip = TipNepremicnine.Stanovanje,
                    DatumObjave = DateTime.UtcNow.AddDays(-1)
                },
                new Oglas
                {
                    ProdajalecId = uporabnik.Id,
                    Naslov = "Oglas C",
                    Opis = "Testni oglas C",
                    Cena = 150000,
                    Lokacija = "Maribor",
                    Kvadratura = 70,
                    SteviloSob = 3,
                    Tip = TipNepremicnine.Stanovanje,
                    DatumObjave = DateTime.UtcNow.AddDays(-2)
                }
            );

            await db.SaveChangesAsync();
            var kontroler = IskanjeKontroler(db, null);

            // Tuki dobimo glede na ceno narascajoce
            var kriterijCenaAsc = new IskanjeDTO
            {
                RazvrstiPo = "cena",
                Smer = "asc"
            };
            var rezultatCenaAsc = await kontroler.Isci(kriterijCenaAsc);
            var oglasiCenaAsc = rezultatCenaAsc.Value;
            Assert.IsNotNull(oglasiCenaAsc);
            Assert.AreEqual(100000, oglasiCenaAsc[0].Cena);
            Assert.AreEqual(150000, oglasiCenaAsc[1].Cena);
            Assert.AreEqual(200000, oglasiCenaAsc[2].Cena);

            // Tuki pa isto ampak padajoce
            var kriterijCenaDesc = new IskanjeDTO
            {
                RazvrstiPo = "cena",
                Smer = "desc"
            };
            var rezultatCenaDesc = await kontroler.Isci(kriterijCenaDesc);
            var oglasiCenaDesc = rezultatCenaDesc.Value;
            Assert.IsNotNull(oglasiCenaDesc);
            Assert.AreEqual(200000, oglasiCenaDesc[0].Cena);
            Assert.AreEqual(150000, oglasiCenaDesc[1].Cena);
            Assert.AreEqual(100000, oglasiCenaDesc[2].Cena);

            // Tuki po datumi najstrajesi najprej
            var kriterijDatumAsc = new IskanjeDTO
            {
                RazvrstiPo = "datum",
                Smer = "asc"
            };
            var rezultatDatumAsc = await kontroler.Isci(kriterijDatumAsc);
            var oglasiDatumAsc = rezultatDatumAsc.Value;
            Assert.IsNotNull(oglasiDatumAsc);
            Assert.AreEqual("Oglas A", oglasiDatumAsc[0].Naslov);
            Assert.AreEqual("Oglas C", oglasiDatumAsc[1].Naslov);
            Assert.AreEqual("Oglas B", oglasiDatumAsc[2].Naslov);

            // Po datumi najnovejsi 
            var kriterijDatumDesc = new IskanjeDTO
            {
                RazvrstiPo = "datum",
                Smer = "desc"
            };
            var rezultatDatumDesc = await kontroler.Isci(kriterijDatumDesc);
            var oglasiDatumDesc = rezultatDatumDesc.Value;
            Assert.IsNotNull(oglasiDatumDesc);
            Assert.AreEqual("Oglas B", oglasiDatumDesc[0].Naslov);
            Assert.AreEqual("Oglas C", oglasiDatumDesc[1].Naslov);
            Assert.AreEqual("Oglas A", oglasiDatumDesc[2].Naslov);

            // Tuki pa je privzeto ce nc ne damo
            var kriterijPrivzeto = new IskanjeDTO();
            var rezultatPrivzeto = await kontroler.Isci(kriterijPrivzeto);
            var oglasiPrivzeto = rezultatPrivzeto.Value;
            Assert.IsNotNull(oglasiPrivzeto);
            Assert.AreEqual("Oglas B", oglasiPrivzeto[0].Naslov);
            Assert.AreEqual("Oglas C", oglasiPrivzeto[1].Naslov);
            Assert.AreEqual("Oglas A", oglasiPrivzeto[2].Naslov);
        }


        [TestMethod] // za brisanje shranjenega iskanja
        public async Task TestIzbrisiShranjenoIskanje()
        {
            using var db = NovaBaza();
            var uporabnik = DodajUporabnika(db, "testni");
            var iskanje = new ShranjenoIskanje
            {
                UporabnikId = uporabnik.Id,
                Iskalniniz = "Maribor",
                MinCena = 100000,
                MaxCena = 200000,
                DatumShranjevanja = DateTime.UtcNow
            };
            db.ShranjenaIskanja.Add(iskanje);
            await db.SaveChangesAsync();
            var kontroler = IskanjeKontroler(db, uporabnik.Id);

            // Izbrisemo shranjeno iskanje
            var odgovor = await kontroler.IzbrisiShranjenoIskanje(iskanje.Id);

            // Prevermo ce je praznio
            Assert.IsInstanceOfType<NoContentResult>(odgovor);

            // Prevermo ce je izbrisano iz baze
            var izbrisan = await db.ShranjenaIskanja.FirstOrDefaultAsync(s => s.Id == iskanje.Id);
            Assert.IsNull(izbrisan);
        }

        // ---- povprasevanja (komunikacija iskalec - najemodajalec) ----

        private static PovprasevanjaController PovprasevanjaKontroler(BazaContext db, int? uporabnikId)
        {
            var identiteta = uporabnikId == null
                ? new ClaimsIdentity()
                : new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, uporabnikId.Value.ToString()) }, "Test");

            return new PovprasevanjaController(db)
            {
                ControllerContext = new ControllerContext
                {
                    HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identiteta) }
                }
            };
        }

        private static Povprasevanje DodajPovprasevanje(BazaContext db, int oglasId, int kupecId, bool jeZaprto = false)
        {
            var p = new Povprasevanje { OglasId = oglasId, KupecId = kupecId, JeZaprto = jeZaprto };
            p.Sporocila.Add(new Sporocilo { PosiljateljId = kupecId, Vsebina = "Ali je stanovanje se prosto?" });
            db.Povprasevanja.Add(p);
            db.SaveChanges();
            return p;
        }

        [TestMethod]
        public async Task TestPosljiPovprasevanjeOK()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var oglas = DodajOglas(db, prodajalec.Id);
            var dto = new PosljiPovprasevanjeDTO { OglasId = oglas.Id, Sporocilo = "Ali je ogled mozen jutri?" };

            var result = await PovprasevanjaKontroler(db, kupec.Id).Poslji(dto);

            var created = Assert.IsInstanceOfType<CreatedAtActionResult>(result.Result);
            var povprasevanje = Assert.IsInstanceOfType<PovprasevanjeDTO>(created.Value);
            Assert.AreEqual(1, povprasevanje.Sporocila.Count);
            Assert.AreEqual("Ali je ogled mozen jutri?", povprasevanje.Sporocila[0].Vsebina);
            Assert.AreEqual(kupec.Id, povprasevanje.Sporocila[0].PosiljateljId);
            Assert.IsFalse(povprasevanje.JeZaprto);
        }

        [TestMethod]
        public async Task TestPosljiPovprasevanjeBrezPrijave()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var oglas = DodajOglas(db, prodajalec.Id);
            var dto = new PosljiPovprasevanjeDTO { OglasId = oglas.Id, Sporocilo = "Pozdravljeni" };

            var result = await PovprasevanjaKontroler(db, null).Poslji(dto);

            Assert.IsInstanceOfType<UnauthorizedObjectResult>(result.Result);
            Assert.AreEqual(0, await db.Povprasevanja.CountAsync());
        }

        [TestMethod]
        public async Task TestPosljiPovprasevanjeNaSvojOglas()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var oglas = DodajOglas(db, prodajalec.Id);
            var dto = new PosljiPovprasevanjeDTO { OglasId = oglas.Id, Sporocilo = "Pozdravljeni" };

            var result = await PovprasevanjaKontroler(db, prodajalec.Id).Poslji(dto);

            Assert.IsInstanceOfType<BadRequestObjectResult>(result.Result);
        }

        [TestMethod]
        public async Task TestPosljiPovprasevanjePodvojeno()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var oglas = DodajOglas(db, prodajalec.Id);
            DodajPovprasevanje(db, oglas.Id, kupec.Id);
            var dto = new PosljiPovprasevanjeDTO { OglasId = oglas.Id, Sporocilo = "Se eno vprasanje" };

            var result = await PovprasevanjaKontroler(db, kupec.Id).Poslji(dto);

            Assert.IsInstanceOfType<ConflictObjectResult>(result.Result);
            Assert.AreEqual(1, await db.Povprasevanja.CountAsync());
        }

        [TestMethod]
        public async Task TestPosljiPovprasevanjePoZaprtju()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var oglas = DodajOglas(db, prodajalec.Id);
            DodajPovprasevanje(db, oglas.Id, kupec.Id, jeZaprto: true);
            var dto = new PosljiPovprasevanjeDTO { OglasId = oglas.Id, Sporocilo = "Novo vprasanje" };

            var result = await PovprasevanjaKontroler(db, kupec.Id).Poslji(dto);

            Assert.IsInstanceOfType<CreatedAtActionResult>(result.Result);
            Assert.AreEqual(2, await db.Povprasevanja.CountAsync());
        }

        [TestMethod]
        public async Task TestPogovorVecSporocil()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var p = DodajPovprasevanje(db, DodajOglas(db, prodajalec.Id).Id, kupec.Id);

            await PovprasevanjaKontroler(db, prodajalec.Id).PosljiSporocilo(p.Id, new NovoSporociloDTO { Vsebina = "Da, je prosto." });
            await PovprasevanjaKontroler(db, kupec.Id).PosljiSporocilo(p.Id, new NovoSporociloDTO { Vsebina = "Super, hvala!" });
            var result = await PovprasevanjaKontroler(db, kupec.Id).Podrobnosti(p.Id);

            var sporocila = result.Value!.Sporocila;
            Assert.AreEqual(3, sporocila.Count);
            Assert.AreEqual(prodajalec.Id, sporocila[1].PosiljateljId);
            Assert.AreEqual("Super, hvala!", sporocila[2].Vsebina);
        }

        [TestMethod]
        public async Task TestSporociloTujec()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var tretji = DodajUporabnika(db, "tretji");
            var p = DodajPovprasevanje(db, DodajOglas(db, prodajalec.Id).Id, kupec.Id);

            var result = await PovprasevanjaKontroler(db, tretji.Id).PosljiSporocilo(p.Id, new NovoSporociloDTO { Vsebina = "Zivjo" });

            Assert.AreEqual(403, Assert.IsInstanceOfType<ObjectResult>(result.Result).StatusCode);
        }

        [TestMethod]
        public async Task TestNeprebranaSporocila()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var p = DodajPovprasevanje(db, DodajOglas(db, prodajalec.Id).Id, kupec.Id);
            var kontroler = PovprasevanjaKontroler(db, prodajalec.Id);

            var prej = await kontroler.Prejeta();
            await kontroler.Podrobnosti(p.Id);
            var potem = await kontroler.Prejeta();

            Assert.AreEqual(1, prej.Value![0].SteviloNeprebranih);
            Assert.AreEqual(0, potem.Value![0].SteviloNeprebranih);
            // kupec svojega sporocila ne vidi kot neprebranega
            var kupcevaPoslana = await PovprasevanjaKontroler(db, kupec.Id).Poslana();
            Assert.AreEqual(0, kupcevaPoslana.Value![0].SteviloNeprebranih);
        }

        [TestMethod]
        public async Task TestZapriInPisiVZaprto()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var p = DodajPovprasevanje(db, DodajOglas(db, prodajalec.Id).Id, kupec.Id);

            var zaprto = await PovprasevanjaKontroler(db, prodajalec.Id).Zapri(p.Id);
            var result = await PovprasevanjaKontroler(db, kupec.Id).PosljiSporocilo(p.Id, new NovoSporociloDTO { Vsebina = "Se kaj?" });

            Assert.IsTrue(zaprto.Value!.JeZaprto);
            Assert.IsInstanceOfType<BadRequestObjectResult>(result.Result);
        }

        [TestMethod]
        public async Task TestIzbrisiPovprasevanje()
        {
            var db = NovaBaza();
            var prodajalec = DodajUporabnika(db, "prodajalec");
            var kupec = DodajUporabnika(db, "kupec");
            var p = DodajPovprasevanje(db, DodajOglas(db, prodajalec.Id).Id, kupec.Id);

            var tuj = await PovprasevanjaKontroler(db, prodajalec.Id).Izbrisi(p.Id);
            var svoj = await PovprasevanjaKontroler(db, kupec.Id).Izbrisi(p.Id);

            Assert.AreEqual(403, Assert.IsInstanceOfType<ObjectResult>(tuj).StatusCode);
            Assert.IsInstanceOfType<NoContentResult>(svoj);
            Assert.AreEqual(0, await db.Povprasevanja.CountAsync());
            Assert.AreEqual(0, await db.Sporocila.CountAsync());
        }
    }
}
