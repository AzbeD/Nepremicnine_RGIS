using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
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
    internal class TestiProfil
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

            Assert.IsInstanceOfType<UnauthorizedObjectResult>(result);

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

            Assert.IsInstanceOfType<UnauthorizedObjectResult>(result);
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
        public async Task Test_Uredi_Profil()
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

            Assert.AreEqual("NovoIme", uporabnik.UporabniskoIme);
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
    }
}
