using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Nepremicnine_RGIS.Controllers;
using System.ComponentModel.DataAnnotations;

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

        private ProfilController ProfilKontroler(BazaContext db)
        {
            var controller = new ProfilController(db);
            
            var authMock = new Mock<IAuthenticationService>();
            authMock.Setup(a => a.SignInAsync(
                It.IsAny<HttpContext>(),
                It.IsAny<string>(),
                It.IsAny<System.Security.Claims.ClaimsPrincipal>(),
                It.IsAny<AuthenticationProperties>()))
                .Returns(Task.CompletedTask);

            var services = new ServiceCollection().AddSingleton(authMock.Object).BuildServiceProvider();

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { RequestServices = services }
            };

            return controller;
        }
        private static string PreberiToken(OkObjectResult ok) => (string)ok.Value!.GetType().GetProperty("token")!.GetValue(ok.Value)!;

        [TestMethod]
        public async Task Test_Registracija_OK()
        {
            using var db = NovaBaza();
            var controller = ProfilKontroler(db);
            var dto = new RegistracijaDTO
            {
                UporabniskoIme = "user1",
                Geslo = "Geslo123"
            };
            var result = await controller.Registracija(dto);
            var statusResult = Assert.IsInstanceOfType<StatusCodeResult>(result);
            Assert.AreEqual(201, statusResult.StatusCode);
        }

        [TestMethod]
        public async Task Test_Registracija_ZasedenoIme()
        {
            using var db = NovaBaza();
            var controller = ProfilKontroler(db);

            var dto = new RegistracijaDTO
            {
                UporabniskoIme = "user1",
                Geslo = "Geslo123"
            };
            await controller.Registracija(dto);
            var result = await controller.Registracija(dto);
            Assert.IsInstanceOfType<ConflictObjectResult>(result);
        }

        [TestMethod]
        public async Task Test_Prijava_OK()
        {
            using var db = NovaBaza();
            var kontroler = ProfilKontroler(db);
            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "janez",
                Geslo = "Geslo123"
            });

            var result = await kontroler.Prijava(new PrijavaDTO
            {
                UporabniskoIme = "janez",
                Geslo = "Geslo123"
            });

            Assert.IsInstanceOfType<OkResult>(result);
        }

        [TestMethod]
        public async Task Test_Prijava_NapacnoGeslo()
        {
            using var db = NovaBaza();
            var kontroler = ProfilKontroler(db);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "janez",
                Geslo = "Geslo123"
            });

            var result = await kontroler.Prijava(new PrijavaDTO
            {
                UporabniskoIme = "janez",
                Geslo = "NapacnoGeslo"
            });

            Assert.IsInstanceOfType<UnauthorizedObjectResult>(result);

        }

        [TestMethod]
        public async Task Test_Prijava_Neobstojec_Uporabnik()
        {
            using var db = NovaBaza();
            var kontroler = ProfilKontroler(db);

            var result = await kontroler.Prijava(new PrijavaDTO
            {
                UporabniskoIme = "neobstaja",
                Geslo = "Geslo123"
            });

            Assert.IsInstanceOfType<UnauthorizedObjectResult>(result);
        }

        [TestMethod]
        public async Task Test_Pregled_Prijavljenega_Profila_OK()
        {
            using var db = NovaBaza();
            var kontroler = ProfilKontroler(db);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "janez",
                Geslo = "Geslo123"
            });

            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "janez");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            var result = await kontroler.TrenutniUporabnik();

            Assert.IsInstanceOfType<OkObjectResult>(result);
        }

        [TestMethod]
        public async Task Test_Odjava_Ok()
        {
            using var db = NovaBaza();
            var kontroler = ProfilKontroler(db);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "janez",
                Geslo = "Geslo123"
            });

            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "janez");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            var result = await kontroler.Odjava();

            Assert.IsInstanceOfType<OkResult>(result);
        }

        [TestMethod]
        public async Task Test_Uredi_Profil()
        {
            using var db = NovaBaza();
            var kontroler = ProfilKontroler(db);


            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "janez",
                Geslo = "Geslo123"
            });

            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "janez");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            var result = await kontroler.UrediProfil(new UrediProfilDTO { UporabniskoIme = "NovoIme" });

            Assert.AreEqual("NovoIme", uporabnik.UporabniskoIme);
        }

        [TestMethod]
        public async Task Test_Uredi_Profil_Zasedeno_Uporabnisko_Ime()
        {
            using var db = NovaBaza();
            var kontroler = ProfilKontroler(db);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "ZacetnoIme",
                Geslo = "Geslo123"
            });

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "ZasedenoIme",
                Geslo = "Geslo123"
            });

            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "ZacetnoIme");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            var result = await kontroler.UrediProfil(new UrediProfilDTO { UporabniskoIme = "ZasedenoIme" });

            Assert.IsInstanceOfType<ConflictObjectResult>(result);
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


    }
}
