using System.Globalization;
using StackExchange.Redis;

namespace AutoMarket.Api;

public class PretragaService(IConnectionMultiplexer mux)
{
    private readonly IDatabase _db = mux.GetDatabase();

    static string Key(long id) => $"pretraga:{id}";
    static string KupacKey(string kupacId) => $"pretrage:kupac:{kupacId}";

    static List<HashEntry> Polja(PretragaInput i, long datum)
    {
        var p = new List<HashEntry>
        {
            new("kupacId", i.KupacId),
            new("naziv", i.Naziv.Trim()),
            new("datum", datum)
        };
        if (!string.IsNullOrWhiteSpace(i.Marka)) p.Add(new("marka", i.Marka.Trim()));
        if (i.CenaDo.HasValue) p.Add(new("cenaDo", i.CenaDo.Value.ToString(CultureInfo.InvariantCulture)));
        if (i.GodisteOd.HasValue) p.Add(new("godisteOd", i.GodisteOd.Value));
        if (!string.IsNullOrWhiteSpace(i.Gorivo)) p.Add(new("gorivo", i.Gorivo.Trim()));
        return p;
    }

    public async Task<Pretraga> KreirajAsync(PretragaInput i)
    {
        var id = await _db.StringIncrementAsync("pretraga:seq");
        var datum = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var tran = _db.CreateTransaction();
        var t1 = tran.HashSetAsync(Key(id), Polja(i, datum).ToArray());
        var t2 = tran.SetAddAsync(KupacKey(i.KupacId), id);
        await tran.ExecuteAsync();
        await Task.WhenAll(t1, t2);

        return (await GetAsync(id, i.KupacId))!;
    }

    public async Task<Pretraga?> GetAsync(long id, string kupacId)
    {
        var entries = await _db.HashGetAllAsync(Key(id));
        if (entries.Length == 0) return null;
        var d = entries.ToDictionary(x => x.Name.ToString(), x => x.Value.ToString());
        if (d["kupacId"] != kupacId) return null;

        return new Pretraga(
            id, d["kupacId"], d["naziv"],
            d.GetValueOrDefault("marka"),
            d.TryGetValue("cenaDo", out var c) ? decimal.Parse(c, CultureInfo.InvariantCulture) : null,
            d.TryGetValue("godisteOd", out var g) ? int.Parse(g) : null,
            d.GetValueOrDefault("gorivo"),
            long.Parse(d["datum"]));
    }

    public async Task<List<Pretraga>> ListaAsync(string kupacId)
    {
        var ids = await _db.SetMembersAsync(KupacKey(kupacId));
        var rezultat = new List<Pretraga>();
        foreach (var raw in ids.OrderBy(x => (long)x))
        {
            var p = await GetAsync((long)raw, kupacId);
            if (p != null) rezultat.Add(p);
        }
        return rezultat;
    }
    public async Task<Pretraga?> IzmeniAsync(long id, PretragaInput i)
    {
        var stara = await GetAsync(id, i.KupacId);
        if (stara == null) return null;

        var tran = _db.CreateTransaction();
        var t1 = tran.KeyDeleteAsync(Key(id));
        var t2 = tran.HashSetAsync(Key(id), Polja(i, stara.Datum).ToArray());
        await tran.ExecuteAsync();
        await Task.WhenAll(t1, t2);

        return await GetAsync(id, i.KupacId);
    }

    public async Task<bool> ObrisiAsync(long id, string kupacId)
    {
        if (await GetAsync(id, kupacId) == null) return false;

        var tran = _db.CreateTransaction();
        var t1 = tran.KeyDeleteAsync(Key(id));
        var t2 = tran.SetRemoveAsync(KupacKey(kupacId), id);
        await tran.ExecuteAsync();
        await Task.WhenAll(t1, t2);
        return true;
    }
}
