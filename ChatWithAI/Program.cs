
using ChatWithAI.Data;
using ChatWithAI.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

// EF Core - SQLite (file-based).
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=chat.db"));

// OpenAI HttpClient and concrete registrations
//builder.Services.AddHttpClient<OpenAiService>().ConfigureHttpClient(c => c.BaseAddress = new Uri("https://api.openai.com/"));
//builder.Services.AddScoped<OpenAiService>();
//builder.Services.AddScoped<SimpleEchoAiService>();

// Use fallback wrapper as the app-wide IAIService
//builder.Services.AddScoped<IAIService, OpenAIGptService>(option=>option.);
/// Get the API key
string apiKey = builder.Configuration["OpenAI:ApiKey"]
    ?? throw new InvalidOperationException("Missing OpenAI:ApiKey in user secrets");

// Register your service with dependency injection
builder.Services.AddSingleton<IAIService>(new OpenAIGptService(apiKey));
//string apiKey = configuration["OpenAI:ApiKey"] 
//    ?? throw new InvalidOperationException("Missing OpenAI:ApiKey in user secrets");

// Register your service with dependency injection
//builder.Services.AddSingleton<IAIService>(new OpenAIGptService(apiKey));
var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();