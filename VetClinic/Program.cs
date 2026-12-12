using System.Threading.RateLimiting;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinic.Api;
using VetClinic.Data;
using VetClinic.Mcp;
using VetClinic.Models;
using VetClinic.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// Identity with our own user class and role support (Admin, Veteriner, Uye).
// Email confirmation is off: the app has no email sender.
builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;

        // The assignment's admin password is "sau", so the default rules
        // (6+ characters, digit, uppercase, symbol) are relaxed.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Second way to log in, for the REST API and MCP: "Authorization: Bearer <token>".
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, TokenAuthenticationHandler>(TokenAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(ApiAuth.McpPolicy, policy => policy
        .AddAuthenticationSchemes(TokenAuthenticationHandler.SchemeName)
        .RequireAuthenticatedUser());

// The website sends people to the login page; API and MCP clients get 401/403 instead.
builder.Services.ConfigureApplicationCookie(options =>
{
    static bool IsApi(HttpRequest request) =>
        request.Path.StartsWithSegments("/api") || request.Path.StartsWithSegments("/mcp");

    options.Events.OnRedirectToLogin = context =>
    {
        if (IsApi(context.Request)) context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (IsApi(context.Request)) context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});
builder.Services.AddControllersWithViews(options =>
{
    // Short versions of the built-in model binding messages (e.g. text typed into a number field).
    var messages = options.ModelBindingMessageProvider;
    messages.SetValueMustBeANumberAccessor(field => $"Enter a valid number for {field}.");
    messages.SetAttemptedValueIsInvalidAccessor((value, field) => $"'{value}' is not valid for {field}.");
    messages.SetValueMustNotBeNullAccessor(field => $"{field} is required.");
    messages.SetMissingBindRequiredValueAccessor(field => $"{field} is required.");
})
// API JSON shows enums as text ("Pending") instead of numbers.
.AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

// Service layer: business rules shared by MVC pages, the REST API and MCP tools.
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IVeterinarianService, VeterinarianService>();
builder.Services.AddScoped<IClinicSettingsService, ClinicSettingsService>();
builder.Services.AddScoped<IPetService, PetService>();
builder.Services.AddSingleton<IPhotoStorage, PhotoStorage>();
builder.Services.AddScoped<IVaccinationService, VaccinationService>();
builder.Services.AddScoped<IAppointmentService, AppointmentService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IApiTokenService, ApiTokenService>();
builder.Services.AddSingleton<VetPhotoStorage>(); // vet profile photos (wwwroot/uploads/vets)
builder.Services.AddSingleton<SitePhotos>(); // service and vet photos by name
builder.Services.AddHostedService<AppointmentExpiryService>(); // marks old pending requests as Expired

// Rate limiting: stops scripts from guessing passwords or flooding the API.
// Each IP address (or each token, for the API) has its own counter.
builder.Services.AddRateLimiter(options =>
{
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
    {
        var path = context.Request.Path;
        var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        // Login and register: 10 tries per minute.
        if (HttpMethods.IsPost(context.Request.Method)
            && (path.StartsWithSegments("/Identity/Account/Login") || path.StartsWithSegments("/Identity/Account/Register")))
            return RateLimitPartition.GetFixedWindowLimiter("login:" + ip,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) });

        // REST API and MCP: 100 requests per minute.
        if (path.StartsWithSegments("/api") || path.StartsWithSegments("/mcp"))
        {
            string key = context.Request.Headers.Authorization.ToString() is { Length: > 0 } auth ? "token:" + auth : "ip:" + ip;
            return RateLimitPartition.GetFixedWindowLimiter(key,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 100, Window = TimeSpan.FromMinutes(1) });
        }

        return RateLimitPartition.GetNoLimiter("none"); // normal pages: no limit
    });

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.Headers.RetryAfter = "60";
        await context.HttpContext.Response.WriteAsync("Too many requests. Please wait a minute and try again.", token);
    };
});

// MCP server: lets AI assistants call the tools in Mcp/ClinicTools.cs over HTTP.
builder.Services.AddHttpContextAccessor();
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<ClinicTools>();

var app = builder.Build();

// Create/upgrade the database and add roles, the admin account and sample data.
await SeedData.InitializeAsync(app.Services);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Fixed culture so decimals are always read and shown with a dot (750.00),
// whatever the Windows language of the computer running the app is.
app.UseRequestLocalization("en-US");

app.UseRouting();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Area route first, e.g. /Admin/Services/Edit/3
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

// MCP endpoint, only with an access token.
app.MapMcp("/mcp").RequireAuthorization(ApiAuth.McpPolicy);

app.Run();
