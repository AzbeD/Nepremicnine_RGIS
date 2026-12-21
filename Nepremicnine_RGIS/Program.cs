using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Nepremicnine_RGIS.Profil;
using System.Text;

var builder = WebApplication.CreateBuilder(args);


builder.Services.AddControllers();
builder.Services.AddScoped<FunkcijeProfil>();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<BazaContext>(options => options.UseSqlite(builder.Configuration.GetConnectionString("Default")));
builder.Services.AddControllers();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
        options.Events.OnRedirectToLogin = ctx =>
        {
            ctx.Response.StatusCode = 401;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = ctx =>
        {
            ctx.Response.StatusCode = 403;
            return Task.CompletedTask;
        };
    });

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<BazaContext>().Database.Migrate();

    var db = scope.ServiceProvider.GetRequiredService<BazaContext>();

    const string adminIme = "admin";
    const string adminGeslo = "GesloZaAdmina123";

    if (!db.Uporabniki.Any(u => u.UporabniskoIme == adminIme))
    {
        var admin = new Uporabnik { UporabniskoIme = adminIme, Vloga = VlogaUporabnika.Administrator };
        admin.GesloHash = new PasswordHasher<Uporabnik>().HashPassword(admin, adminGeslo);
        db.Uporabniki.Add(admin);
        db.SaveChanges();
    }
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
