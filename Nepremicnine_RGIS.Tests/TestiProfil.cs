using Castle.Components.DictionaryAdapter.Xml;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Nepremicnine_RGIS.Controllers;
using Nepremicnine_RGIS.Profil;
using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Text;

namespace Nepremicnine_RGIS.Tests
{
    [TestClass]
    public sealed class TestiProfil
    {
        private BazaContext NovaBaza()
        {
            var options = new DbContextOptionsBuilder<BazaContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            return new BazaContext(options);
        }
        private ProfilController ProfilKontroler(BazaContext db, FunkcijeProfil profil)
        {
            var controller = new ProfilController(db, profil);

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
            var profil = new FunkcijeProfil(db);
            var controller = ProfilKontroler(db, profil);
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
            var profil = new FunkcijeProfil(db);
            var controller = ProfilKontroler(db, profil);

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
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);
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
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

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

            Assert.IsInstanceOfType<BadRequestObjectResult>(result);

        }

        [TestMethod]
        public async Task Test_Prijava_Neobstojec_Uporabnik()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            var result = await kontroler.Prijava(new PrijavaDTO
            {
                UporabniskoIme = "neobstaja",
                Geslo = "Geslo123"
            });

            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        }

        [TestMethod]
        public async Task Test_Pregled_Prijavljenega_Profila_OK()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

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
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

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
        public async Task Test_Uredi_Profil_Ok()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);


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

            Assert.IsTrue(await db.Uporabniki.AnyAsync(u => u.UporabniskoIme == "NovoIme"));
        }

        [TestMethod]
        public async Task Test_Uredi_Profil_Zasedeno_Uporabnisko_Ime()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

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

        [TestMethod]
        public async Task Test_Izbrisi_Profil_Ok()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            var result = await kontroler.IzbrisiProfil();

            Assert.IsInstanceOfType<NoContentResult>(result);
            Assert.AreEqual(0, await db.Uporabniki.CountAsync(u => u.UporabniskoIme == "Janez"));
        }

        [TestMethod]
        public async Task Test_Sprememba_Gesla_Ok()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            var result = await kontroler.SpremembaGesla(new SpremembaGeslaDTO { StaroGeslo="Geslo123", NovoGeslo="NovoGeslo123"} );

            Assert.IsInstanceOfType<OkResult>(result);
        }
        [TestMethod]
        public async Task Test_Sprememba_Gesla_Napacno_Geslo()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            var result = await kontroler.SpremembaGesla(new SpremembaGeslaDTO { StaroGeslo = "NapacnoGeslo123", NovoGeslo = "NovoGeslo123" });

            Assert.IsInstanceOfType<UnauthorizedObjectResult>(result);
        }

        [TestMethod]
        public async Task Test_Pregled_Uporabnika_Ok()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var uporabnik = db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");

            var result = await kontroler.PregledUporabnika("Janez");

            Assert.IsInstanceOfType<OkObjectResult>(result);
        }

        [TestMethod]
        public async Task Test_Pregled_Uporabnika_Ne_Obstaja()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var uporabnik = db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");

            var result = await kontroler.PregledUporabnika("NeObstaja");

            Assert.IsInstanceOfType<NotFoundObjectResult>(result);
        }

        [TestMethod]
        public async Task Test_Oceni_Najemodajalca_Ok()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "OcenjeniUporabnik",
                Geslo = "Geslo123"
            });

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            var result = await kontroler.OcenjevanjeUporabnika("OcenjeniUporabnik", new OceniNajemodajalcaDTO { Zvezdice = 5 });

            var zvezdice = await db.OceneNajemodajalcev.Where(
                o => o.OcenjeniUporabnik.UporabniskoIme == "OcenjeniUporabnik" && o.Avtor.UporabniskoIme == "Janez")
                .Select(o => o.Zvezdice).SingleAsync();

            Assert.AreEqual(5, zvezdice);
            Assert.IsInstanceOfType<NoContentResult>(result);

        }

        [TestMethod]
        public async Task Test_Oceni_Najemodajalca_Ocena_Samega_Sebe()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            var result = await kontroler.OcenjevanjeUporabnika("Janez", new OceniNajemodajalcaDTO { Zvezdice = 5 });

            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        }

        [TestMethod]
        public async Task Test_Oceni_Najemodajalca_Profil_Ne_Obstaja()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            var result = await kontroler.OcenjevanjeUporabnika("OcenjeniUporabnik", new OceniNajemodajalcaDTO { Zvezdice = 5 });

            Assert.IsInstanceOfType<NotFoundObjectResult>(result);

        }
        [TestMethod]
        public async Task Test_Oceni_Najemodajalca_Prepis_Ocene()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "OcenjeniUporabnik",
                Geslo = "Geslo123"
            });

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            await kontroler.OcenjevanjeUporabnika("OcenjeniUporabnik", new OceniNajemodajalcaDTO { Zvezdice = 3 });

            var result = await kontroler.OcenjevanjeUporabnika("OcenjeniUporabnik", new OceniNajemodajalcaDTO { Zvezdice = 5 });

            var zvezdice = await db.OceneNajemodajalcev.Where(
                o => o.OcenjeniUporabnik.UporabniskoIme == "OcenjeniUporabnik" && o.Avtor.UporabniskoIme == "Janez")
                .Select(o => o.Zvezdice).SingleAsync();

            Assert.AreEqual(5, zvezdice);
            Assert.IsInstanceOfType<NoContentResult>(result);

        }

        [TestMethod]
        public async Task Test_Prepoved_Objavljanja_Ok()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Admin",
                Geslo = "Admin123"
            });


            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Admin");
            var blokiranUporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");


            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            var result = await kontroler.PrepovedObjavljanja(blokiranUporabnik.Id);

            Assert.IsInstanceOfType<NoContentResult>(result);
            Assert.IsFalse(blokiranUporabnik.LahkoObjavlja);
        }

        [TestMethod]
        public async Task Test_Prepoved_Objavljanja_Profil_Ne_Obstaja()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Admin",
                Geslo = "Admin123"
            });


            var uporabnik = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Admin");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, uporabnik.Id.ToString()),
                    new Claim(ClaimTypes.Name, uporabnik.UporabniskoIme)
            }, "test"));

            var result = await kontroler.PrepovedObjavljanja(0);
        }

        [TestMethod]
        public async Task Test_Blokiraj_Uporabnika_Ok()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "BlokiraniUporabnik",
                Geslo = "Geslo123"
            });

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var bloker = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");
            var blokiran = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "BlokiraniUporabnik");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, bloker.Id.ToString()),
                    new Claim(ClaimTypes.Name, bloker.UporabniskoIme)
            }, "test"));

            var result = await kontroler.BlokirajUporabnika(blokiran.UporabniskoIme);

            var blokiranUporabnikBaza = db.BlokiraniUporabniki.FirstAsync(b => b.BlokerId == bloker.Id && b.BlokiranId == blokiran.Id);

            Assert.IsNotNull(blokiranUporabnikBaza);
            Assert.IsInstanceOfType<NoContentResult>(result);
        }

        [TestMethod]
        public async Task Test_Blokiraj_Uporabnika_Sam_Sebe()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "BlokiraniUporabnik",
                Geslo = "Geslo123"
            });

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var bloker = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, bloker.Id.ToString()),
                    new Claim(ClaimTypes.Name, bloker.UporabniskoIme)
            }, "test"));

            var result = await kontroler.BlokirajUporabnika(bloker.UporabniskoIme);

            Assert.IsInstanceOfType<BadRequestObjectResult>(result);
        }

        [TestMethod]
        public async Task Test_Blokiraj_Uporabnika_NeObstaja()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var bloker = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, bloker.Id.ToString()),
                    new Claim(ClaimTypes.Name, bloker.UporabniskoIme)
            }, "test"));

            var result = await kontroler.BlokirajUporabnika("NeobstojecUporabnik");

            Assert.IsInstanceOfType<NotFoundObjectResult>(result);
        }

        [TestMethod]
        public async Task Test_Blokiraj_Uporabnika_Ze_Blokiran()
        {
            using var db = NovaBaza();
            var profil = new FunkcijeProfil(db);
            var kontroler = ProfilKontroler(db, profil);

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "BlokiraniUporabnik",
                Geslo = "Geslo123"
            });

            await kontroler.Registracija(new RegistracijaDTO
            {
                UporabniskoIme = "Janez",
                Geslo = "Geslo123"
            });

            var bloker = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "Janez");
            var blokiran = await db.Uporabniki.FirstAsync(u => u.UporabniskoIme == "BlokiraniUporabnik");

            kontroler.ControllerContext.HttpContext.User = new ClaimsPrincipal(
            new ClaimsIdentity(new[]
            {
                    new Claim(ClaimTypes.NameIdentifier, bloker.Id.ToString()),
                    new Claim(ClaimTypes.Name, bloker.UporabniskoIme)
            }, "test"));

            await kontroler.BlokirajUporabnika(blokiran.UporabniskoIme);
            var result = await kontroler.BlokirajUporabnika(blokiran.UporabniskoIme);

            Assert.IsInstanceOfType<ConflictObjectResult>(result);
        }
    }
}
