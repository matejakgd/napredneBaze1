namespace AutoMarket.Api;

public static class PretrageEndpoints
{
    public static void MapPretrage(this WebApplication app)
    {
        var g = app.MapGroup("/api/pretrage");

        g.MapGet("/", async (PretragaService s, string kupacId) =>
            Results.Ok(await s.ListaAsync(kupacId)));

        g.MapGet("/{id:long}", async (PretragaService s, long id, string kupacId) =>
            await s.GetAsync(id, kupacId) is { } p ? Results.Ok(p) : Results.NotFound());

        g.MapPost("/", async (PretragaService s, PretragaInput i) =>
        {
            if (string.IsNullOrWhiteSpace(i.KupacId) || string.IsNullOrWhiteSpace(i.Naziv))
                return Results.BadRequest(new { poruka = "KupacId i Naziv su obavezni." });
            var p = await s.KreirajAsync(i);
            return Results.Created($"/api/pretrage/{p.Id}?kupacId={p.KupacId}", p);
        });

        g.MapPut("/{id:long}", async (PretragaService s, long id, PretragaInput i) =>
        {
            if (string.IsNullOrWhiteSpace(i.KupacId) || string.IsNullOrWhiteSpace(i.Naziv))
                return Results.BadRequest(new { poruka = "KupacId i Naziv su obavezni." });
            return await s.IzmeniAsync(id, i) is { } p ? Results.Ok(p) : Results.NotFound();
        });

        g.MapDelete("/{id:long}", async (PretragaService s, long id, string kupacId) =>
            await s.ObrisiAsync(id, kupacId) ? Results.NoContent() : Results.NotFound());
    }
}
