using LirikaClinic.Components;
using LirikaClinic.Components.Account;
using LirikaClinic.Data;
using LirikaClinic.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorization();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Строка подключения 'DefaultConnection' не найдена.");

builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddScoped<ApplicationDbContext>(sp =>
    sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 6;
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddScoped<IUserClaimsPrincipalFactory<ApplicationUser>, AdditionalUserClaimsPrincipalFactory>();
builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

builder.Services.AddScoped<BookingService>();
builder.Services.AddScoped<ReportService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();
    await DbSeeder.SeedAsync(scope.ServiceProvider);
}

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapAdditionalIdentityEndpoints();

app.MapGet("/reports/workload.docx", async (DateOnly? from, DateOnly? to, ReportService reports) =>
{
    var f = from ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(-1));
    var t = to ?? DateOnly.FromDateTime(DateTime.Today);
    var bytes = await reports.BuildWorkloadReportAsync(f, t);
    return Results.File(bytes,
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        $"workload_{f:yyyyMMdd}_{t:yyyyMMdd}.docx");
}).RequireAuthorization(p => p.RequireRole(Roles.Admin));

app.MapGet("/reports/finance.docx", async (DateOnly? from, DateOnly? to, ReportService reports) =>
{
    var f = from ?? DateOnly.FromDateTime(DateTime.Today.AddMonths(-1));
    var t = to ?? DateOnly.FromDateTime(DateTime.Today);
    var bytes = await reports.BuildFinanceReportAsync(f, t);
    return Results.File(bytes,
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        $"finance_{f:yyyyMMdd}_{t:yyyyMMdd}.docx");
}).RequireAuthorization(p => p.RequireRole(Roles.Admin));

app.Run();
