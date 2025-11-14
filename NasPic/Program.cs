using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NasPic.Data;
using NasPic.Options;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.Configure<UploadSettings>(builder.Configuration.GetSection("Upload"));
builder.Services.AddDbContext<NasPicContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("NasPic")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();
    var settings = scope.ServiceProvider.GetRequiredService<IOptions<UploadSettings>>().Value;
    var db = scope.ServiceProvider.GetRequiredService<NasPicContext>();
    db.Database.EnsureCreated();
    Directory.CreateDirectory(ResolveStorageRoot(settings.StorageRoot, env));
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapRazorPages();

app.Run();

static string ResolveStorageRoot(string configuredPath, IWebHostEnvironment env)
{
    if (string.IsNullOrWhiteSpace(configuredPath))
    {
        return Path.Combine(env.WebRootPath, "uploads");
    }

    var normalized = configuredPath.Trim();
    if (Path.IsPathRooted(normalized))
    {
        return normalized;
    }

    return Path.Combine(env.ContentRootPath, normalized);
}
