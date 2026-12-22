using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RentACarPortal.Data;
using RentACarPortal.Services;
using System.Security.Claims;

var builder = WebApplication.CreateBuilder(args);

//every form has to carry a hidden token, so other sites can't send forms in the user's name
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login/LoginForm";
        options.AccessDeniedPath = "/Login/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = false;                       // 8h counted from login, no renewals
        options.Cookie.HttpOnly = true;                          // javascript can't read the cookie
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always; // HTTPS only
        options.Cookie.SameSite = SameSiteMode.Lax;              // other sites can't send it along with their forms

        options.Events = new CookieAuthenticationEvents
        {
            //the cookie only proves who you were at login,
            //so every request checks that the account still exists
            OnValidatePrincipal = async context =>
            {
                var idClaim = context.Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var role = context.Principal?.FindFirst(ClaimTypes.Role)?.Value;

                bool valid = false;
                if (int.TryParse(idClaim, out var id))
                {
                    var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();

                    if (role == "Company")
                        valid = await db.Companies.AnyAsync(c => c.Id == id && c.IsEmailVerified);
                    else if (role == "Client")
                        valid = await db.Clients.AnyAsync(c => c.Id == id && c.IsEmailVerified);
                }

                //deleted or unverified account, so throw the cookie away
                if (!valid)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                }
            }
        };
    });

//better to crash at startup than on the first page that needs the database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<RentACarPortal.Data.AppDbContext>(options => options.UseSqlite(connectionString));

//scoped = one per request, same as the database context they use
builder.Services.AddScoped<BookingManager>();
builder.Services.AddScoped<NotificationManager>();
builder.Services.AddScoped<FleetService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<StatisticsService>();
builder.Services.AddScoped<RecommendationService>();
builder.Services.AddScoped<IEmailSender, GmailEmailSender>();

//singleton = one for the whole app, fine here because these don't remember anything about a user
builder.Services.AddSingleton<PasswordService>();
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<LinkBuilder>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<RentACarPortal.Data.AppDbContext>();
    //brings the database up to date every time the app starts
    db.Database.Migrate();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    //tells browsers to only use https for this site, for 30 days by default
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

//order matters: first find out who it is, then check what they're allowed to do
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
