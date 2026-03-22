using OSEL.BackgroundServices.Helper;
using OSEL.BackgroundServices.Models;
using OSEL.BackgroundServices.Services;
using Serilog;

var builder = WebApplication.CreateBuilder(args);
Log.Logger = new LoggerConfiguration()
            .WriteTo.File(path: $"{Path.GetPathRoot(Environment.SystemDirectory)}DesignaCSVExportLogs\\audit-log.txt",
                          rollingInterval: RollingInterval.Day)
            .CreateLogger();

builder.Host.UseSerilog();

builder.Host.ConfigureServices((context, services) =>
{
    services.AddSingleton<SqlFtpClient>(provider =>
    {
        var config = provider.GetRequiredService<IConfiguration>();
        return new SqlFtpClient(config);
    });

    services.AddSingleton<PostgreFtpClient>(provider =>
    {
        var config = provider.GetRequiredService<IConfiguration>();
        return new PostgreFtpClient(config);
    });
    services.AddHostedService<SqlDataExportBackgroundService>();    
    services.AddHostedService<PostgreDataExportBackgroundService>();
    services.AddHostedService<SqlFileUploadBackgroundService>();
    services.AddHostedService<PostgreFileUploadBackgroundService>();
    services.AddSingleton<IBaseBackgroundService, BaseBackgroundService>();
    services.Configure<SqlFtpSetting>(builder.Configuration.GetSection("SqlFtpSetting"));
    services.Configure<PostGreFtpSetting>(builder.Configuration.GetSection("PostGreFtpSetting"));
});

// Add services to the container.
builder.Services.AddHttpClient();
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();
app.Run();
