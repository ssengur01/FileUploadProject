using Microsoft.EntityFrameworkCore;
using HR.ReportWorker;
using HR.ReportWorker.Services;
using HR.FileUpload.Infrastructure.Persistence;
using HR.User.Infrastructure.Persistence;

var builder = Host.CreateApplicationBuilder(args);

// ── Veritabanı Bağlamları (DbContexts) ──────────────────────────────────────
builder.Services.AddDbContext<FileUploadDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("FileUploadConnection")));

builder.Services.AddDbContext<UserDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("UserConnection")));

// ── Uygulama Servisleri ───────────────────────────────────────────────────
builder.Services.AddScoped<IReportingService, ReportingService>();
builder.Services.AddScoped<IEmailService, EmailService>();

// ── Arka Plan Servisi (Worker) ───────────────────────────────────────────
builder.Services.AddHostedService<Worker>();

var host = builder.Build();
host.Run();
