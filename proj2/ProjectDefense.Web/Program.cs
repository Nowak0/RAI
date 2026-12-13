using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using ProjectDefense.Core.Entities;
using ProjectDefense.Core.DTOs;
using ProjectDefense.Core.Services;
using ProjectDefense.Web;
using ProjectDefense.Web.Data;
using ProjectDefense.Web.Services;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("No connection string configured.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = true;
    options.Password.RequiredLength = 8;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireLecturerRole", policy => policy.RequireRole("Lecturer"));
    options.AddPolicy("RequireStudentRole", policy => policy.RequireRole("Student"));
    options.FallbackPolicy = options.DefaultPolicy;
});

builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Lecturer", "RequireLecturerRole");
    options.Conventions.AuthorizeFolder("/Student", "RequireStudentRole");
})
.AddViewLocalization()
.AddDataAnnotationsLocalization(options =>
{
    options.DataAnnotationLocalizerProvider = (type, factory) =>
        factory.Create(typeof(SharedResource));
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddScoped<IReservationService, ReservationService>();

if (!string.IsNullOrWhiteSpace(builder.Configuration["SendGrid:ApiKey"]))
{
    builder.Services.AddTransient<IEmailSender, SendGridEmailSender>();
}
else
{
    builder.Services.AddTransient<IEmailSender, SmtpEmailSender>();
}

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

var supportedCultures = new[]
{
    new CultureInfo("pl-PL"),
    new CultureInfo("en-US")
};

var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture("pl-PL"),
    SupportedCultures = supportedCultures,
    SupportedUICultures = supportedCultures
};

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRequestLocalization(localizationOptions);

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapRazorPages();

app.MapGet("/set-language", (string culture, string? returnUrl, HttpContext context) =>
{
    if (supportedCultures.Any(c => c.Name == culture))
    {
        context.Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true });
    }

    return Results.LocalRedirect(string.IsNullOrEmpty(returnUrl) || !returnUrl.StartsWith('/') ? "/" : returnUrl);
})
.AllowAnonymous()
.ExcludeFromDescription();

await DbSeeder.SeedAsync(app.Services);

var api = app.MapGroup("/api").AllowAnonymous();

api.MapGet("/rooms", async (IReservationService service) =>
{
    var rooms = await service.GetAllRoomsAsync();
    return TypedResults.Ok(rooms);
})
.WithName("GetRooms")
.WithOpenApi();

api.MapGet("/slots/available", async (int? roomId, IReservationService service) =>
{
    var slots = await service.GetAvailableSlotsAsync(roomId);
    return TypedResults.Ok(slots);
})
.WithName("GetAvailableSlots")
.WithOpenApi();

api.MapPost("/slots/{id:int}/book", async (int id, BookSlotRequestDto request, IReservationService service) =>
{
    if (id != request.SlotId)
    {
        return Results.BadRequest(new { error = "Niezgodność identyfikatora slotu w adresie URL i treści żądania." });
    }

    if (string.IsNullOrWhiteSpace(request.StudentEmail))
    {
        return Results.BadRequest(new { error = "Adres e-mail studenta jest wymagany." });
    }

    var result = await service.BookSlotAsync(id, request.StudentEmail);
    if (!result.IsSuccess)
    {
        return Results.Conflict(new { error = result.ErrorMessage });
    }

    return Results.Ok(new { message = "Termin został pomyślnie zarezerwowany." });
})
.WithName("BookSlot")
.WithOpenApi();

await DbSeeder.SeedAsync(app.Services);

app.Run();

public partial class Program {}