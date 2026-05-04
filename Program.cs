using System.Reflection;
using ConwayGameOfLife.Configuration;
using ConwayGameOfLife.Data;
using ConwayGameOfLife.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.Configure<BoardGameLimitsOptions>(builder.Configuration.GetSection(BoardGameLimitsOptions.SectionName));
builder.Services.AddDbContext<GameDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Boards")));
builder.Services.AddScoped<IBoardService, BoardService>();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Conway Game of Life API",
        Version = "v1",
        Description =
            "Upload boards, advance generations, and resolve still-life final states (two identical consecutive generations). "
            + "Errors use RFC 7807 Problem Details (application/problem+json)."
    });
    options.SupportNonNullableReferenceTypes();

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
        options.IncludeXmlComments(xmlPath, includeControllerXmlComments: true);
});

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<GameDbContext>();
    await db.Database.EnsureCreatedAsync();
}

// OpenAPI document + Swagger UI (Development by default; set EnableSwagger=true to expose in other environments).
var enableSwagger = app.Environment.IsDevelopment()
    || app.Configuration.GetValue("EnableSwagger", false);
if (enableSwagger)
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Conway Game of Life v1");
        c.DocumentTitle = "Conway Game of Life — Swagger";
        c.DisplayRequestDuration();
    });
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
