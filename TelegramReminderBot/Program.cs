using Microsoft.EntityFrameworkCore;
using Telegram.Bot;
using TelegramReminderBot.Data;
using TelegramReminderBot.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllersWithViews()
    .AddNewtonsoftJson();

// Configure MySQL
var connectionString = builder.Configuration.GetConnectionString("MySql");
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, ServerVersion.AutoDetect(connectionString)));

// Register services
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddSingleton<IOllamaService, OllamaService>();
builder.Services.AddSingleton<IConversationContextService, ConversationContextService>();
builder.Services.AddSingleton<ITelegramBotClient>(provider =>
{
    var configuration = provider.GetRequiredService<IConfiguration>();
    var botToken = configuration["Telegram:BotToken"]
        ?? throw new InvalidOperationException("Telegram:BotToken not configured");
    return new TelegramBotClient(botToken);
});
builder.Services.AddSingleton<ITelegramNotificationService, TelegramNotificationService>();

// Add background services
builder.Services.AddHostedService<ReminderSchedulerService>();
builder.Services.AddHostedService<TelegramLongPollingService>();

var app = builder.Build();

// Auto-migrate database
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

app.UseRouting();
app.MapControllers();

// Root redirect to events
app.MapGet("/", () => Results.Redirect("/events"));

app.Run();
