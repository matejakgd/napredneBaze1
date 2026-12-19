using AutoMarket.Api;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://localhost:5080");

var redisConn = builder.Configuration["Redis"] ?? "localhost:6379";
builder.Services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConn));
builder.Services.AddSingleton<OglasService>();
builder.Services.AddSingleton<PretragaService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
app.MapPretrage();

app.UseSwagger();
app.UseSwaggerUI();

var api = app.MapGroup("/api/oglasi");


api.MapGet("/", (OglasService s, string? sort, string? order, string? marka) =>
    s.ListaAsync(sort ?? "datum", (order ?? "desc") == "desc", marka));

api.MapGet("/{id:long}", async (OglasService s, long id) =>
    await s.GetAsync(id) is { } o ? Results.Ok(o) : Results.NotFound());

api.MapPost("/", async (OglasService s, OglasInput i) =>
{
    var o = await s.KreirajAsync(i);
    return Results.Created($"/api/oglasi/{o.Id}", o);
});

api.MapPut("/{id:long}", async (OglasService s, long id, OglasInput i) =>
    await s.IzmeniAsync(id, i) is { } o ? Results.Ok(o) : Results.NotFound());

api.MapDelete("/{id:long}", async (OglasService s, long id) =>
    await s.ObrisiAsync(id) ? Results.NoContent() : Results.NotFound());

api.MapPost("/{id:long}/rezervacija", async (OglasService s, long id, RezervacijaInput r) =>
{
    var (ok, poruka) = await s.RezervisiAsync(id, r.KupacId);
    return ok ? Results.Ok(new { trajeMinuta = OglasService.RezervacijaTtl.TotalMinutes })
              : Results.Conflict(new { poruka });
});

api.MapGet("/{id:long}/rezervacija", async (OglasService s, long id) =>
    await s.StatusRezervacijeAsync(id) is { } st
        ? Results.Ok(new { st.kupacId, preostaloSekundi = st.sekunde })
        : Results.NotFound());

api.MapDelete("/{id:long}/rezervacija/{kupacId}", async (OglasService s, long id, string kupacId) =>
    await s.OtkaziRezervacijuAsync(id, kupacId) ? Results.NoContent() : Results.Forbid());

app.Run();
