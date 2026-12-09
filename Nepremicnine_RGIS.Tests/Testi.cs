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
        private IConfiguration NovaKonfiguracija()
        {
            return new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = "vsaj-32-znakov-dolg-skrivni-kljuc-123456",
                    ["Jwt:Issuer"] = "Nepremicnine_RGIS",
                    ["Jwt:Audience"] = "Nepremicnine_RGIS"
                })
                .Build();
        }
        private ProfilController NovKontroler(BazaContext db)
        {
            var controller = new ProfilController(db, NovaKonfiguracija());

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
            var controller = NovKontroler(db);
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
            var controller = NovKontroler(db);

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
        public void Registracija_PrekratkoGeslo_DtoNiVeljaven()
        {
            var dto = new RegistracijaDTO { UporabniskoIme = "janez", Geslo = "abc" };
            var napake = new List<ValidationResult>();

            bool veljaven = Validator.TryValidateObject(
                dto, new ValidationContext(dto), napake, true);

            Assert.IsFalse(veljaven);
        }

        [TestMethod]
        public async Task Prijava_OK()
        {
            using var db = NovaBaza();
            var kontroler = NovKontroler(db);
            await kontroler.Registracija(new RegistracijaDTO { 
                UporabniskoIme = "janez", 
                Geslo = "Geslo123" 
            });

            var result = await kontroler.Prijava(new PrijavaDTO { 
                uporabniskoIme = "janez", 
                Geslo = "Geslo123" 
            });

            Assert.IsInstanceOfType<OkResult>(result);
        }

    }
}
