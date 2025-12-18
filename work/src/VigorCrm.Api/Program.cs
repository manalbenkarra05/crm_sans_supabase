using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using Microsoft.IdentityModel.Tokens;
using Npgsql.EntityFrameworkCore.PostgreSQL;
using Serilog;
using System.Text;

using VigorCrm.Api.RealTime;            // ChatHub
using VigorCrm.Api.Swagger;
using VigorCrm.Infrastructure.Security;

// Application services
using VigorCrm.Application.Services;     // IAuthService, AuthService
using VigorCrm.Application.Users;        // IUsersService, UsersService
using VigorCrm.Application.Groups;       // IGroupsService, GroupsService
using VigorCrm.Application.Interactions; // IInteractionsService, InteractionsService
using VigorCrm.Application.Messages;     // IMessagesService, MessagesService
using VigorCrm.Application.Notes;
using VigorCrm.Application.Reminders;
using VigorCrm.Application.Activity;
using VigorCrm.Application.Products;
using VigorCrm.Application.Deals;

using VigorCrm.Application.Orders;
using VigorCrm.Application.Feedbacks;
using VigorCrm.Application.Chat;
using VigorCrm.Application.Admin;
using VigorCrm.Application.Employee;
using VigorCrm.Application.Objectives;
using VigorCrm.Application.Profile;

// Contacts & External flows
using VigorCrm.Application.Contacts;
using VigorCrm.Application.External;

// Infrastructure (DbContext + DI)
using VigorCrm.Infrastructure;
using VigorCrm.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? new[] { "http://localhost:5173" };

// Serilog
builder.Host.UseSerilog((ctx, lc) =>
    lc.ReadFrom.Configuration(ctx.Configuration)
      .WriteTo.Console());

// MVC + Swagger
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "VigorCRM API", Version = "v1" });
    c.OperationFilter<SwaggerFileUploadFilter>();
    c.CustomSchemaIds(type => type.FullName);
});

// EF Core PostgreSQL
builder.Services.AddInfrastructure(builder.Configuration);

// SignalR (temps réel)
builder.Services.AddSignalR();

// Application services
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUsersService, UsersService>();
builder.Services.AddScoped<IGroupsService, GroupsService>();
builder.Services.AddScoped<IInteractionsService, InteractionsService>();
builder.Services.AddScoped<IMessagesService, MessagesService>();
builder.Services.AddScoped<INotesService, NotesService>();
builder.Services.AddScoped<IRemindersService, RemindersService>();
builder.Services.AddScoped<IActivityService, ActivityService>();
builder.Services.AddScoped<IProductsService, ProductsService>();
builder.Services.AddScoped<IDealsService, DealsService>();
builder.Services.AddSingleton<JwtTokenFactory>();
builder.Services.AddScoped<VigorCrm.Application.Contacts.IContactsService, VigorCrm.Application.Contacts.ContactsService>();

builder.Services.AddScoped<IOrdersService, OrdersService>();
builder.Services.AddScoped<IFeedbackService, FeedbackService>();
builder.Services.AddScoped<IChatService, ChatService>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
builder.Services.AddScoped<IAdminNotificationsService, AdminNotificationsService>();
builder.Services.AddScoped<IAdminModerationService, AdminModerationService>();
builder.Services.AddScoped<IAdminKpiService, AdminKpiService>();
builder.Services.AddScoped<IEmployeeInteractionsService, EmployeeInteractionsService>();
builder.Services.AddScoped<VigorCrm.Application.Dashboard.IDashboardService, VigorCrm.Application.Dashboard.DashboardService>();
builder.Services.AddScoped<VigorCrm.Application.Recognition.IRecognitionService, VigorCrm.Application.Recognition.RecognitionService>();
builder.Services.AddScoped<VigorCrm.Application.Settings.ISettingsService, VigorCrm.Application.Settings.SettingsService>();
builder.Services.AddScoped<IObjectivesService, ObjectivesService>();
builder.Services.AddScoped<IProfileService, ProfileService>();

// Contacts
builder.Services.AddScoped<IContactsService, ContactsService>();
builder.Services.AddScoped<VigorCrm.Application.Contacts.IContactUserService, VigorCrm.Application.Contacts.ContactUserService>();
builder.Services.AddScoped<IValidator<ContactCreateRequest>, ContactCreateValidator>();
builder.Services.AddScoped<IValidator<ContactUpdateRequest>, ContactUpdateValidator>();

// External flow (public API)
builder.Services.AddScoped<IExternalOrdersService, ExternalOrdersService>();
builder.Services.AddScoped<IExternalChatService,   ExternalChatService>();
builder.Services.AddScoped<IExternalFeedbackService, ExternalFeedbackService>();

// Bot
builder.Services.AddSingleton<IBotService, SimpleBotService>();

// Validators (external)
builder.Services.AddScoped<IValidator<VigorCrm.Application.External.CreateOrderRequest>, VigorCrm.Application.External.CreateOrderRequestValidator>();
builder.Services.AddScoped<IValidator<FeedbackCreateRequest>, FeedbackCreateRequestValidator>();

// FluentValidation auto
builder.Services.AddFluentValidationAutoValidation();

// Auth/JWT
var jwtKey    = builder.Configuration["Jwt:Key"]    ?? throw new InvalidOperationException("Jwt:Key manquant dans la configuration.");
var jwtIssuer = builder.Configuration["Jwt:Issuer"] ?? throw new InvalidOperationException("Jwt:Issuer manquant dans la configuration.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtIssuer,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true
        };
    });

builder.Services.AddAuthorization();

// CORS pour le front (Vite par défaut sur 5173) + SignalR
builder.Services.AddCors(opt =>
{
    opt.AddPolicy("Front", p => p
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials() // utile pour SignalR cross-origin
        .WithOrigins(allowedOrigins));
});

var app = builder.Build();

// Migration + seed au démarrage
// DÉSACTIVÉ : Le DbInitializer réécrivait les hashs de mot de passe à chaque démarrage
// using (var scope = app.Services.CreateScope())
// {
//     var db = scope.ServiceProvider.GetRequiredService<CrmDbContext>();
//     await DbInitializer.InitializeAsync(db);
// }

app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("Front");
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

// Endpoints SignalR
app.MapHub<ChatHub>("/hubs/chat");

// Controllers
app.MapControllers();

app.Run();
