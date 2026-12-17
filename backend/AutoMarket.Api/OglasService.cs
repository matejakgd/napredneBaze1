using StackExchange.Redis;

namespace AutoMarket.Api;
public class OglasService(IConnectionMultiplexer mux)
{
    private readonly IDatabase _db = mux.GetDatabase();
    public static readonly TimeSpan RezervacijaTtl = TimeSpan.FromMinutes(15);

    static string Key(long id) => $"oglas:{id}";
    static string MarkaKey(string marka) => $"oglasi:marka:{marka.Trim().ToLowerInvariant()}";
    static string RezKey(long id) => $"rezervacija:{id}";

    public async Task<Oglas> KreirajAsync(OglasInput i)
    {
        var id = await _db.StringIncrementAsync("oglas:seq");
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var batch = _db.CreateBatch();
        var tasks = new List<Task>
        {
            batch.HashSetAsync(Key(id), new HashEntry[]
            {
                new("marka", i.Marka), new("model", i.Model),
                new("godiste", i.Godiste), new("kilometraza", i.Kilometraza),
                new("cena", i.Cena.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new("gorivo", i.Gorivo), new("opis", i.Opis),
                new("prodavacId", i.ProdavacId),
                new("datum", now), new("pregledi", 0)
            }),
            batch.SortedSetAddAsync("oglasi:cena", id, (double)i.Cena),
            batch.SortedSetAddAsync("oglasi:datum", id, now),
            batch.SortedSetAddAsync("oglasi:pregledi", id, 0),
            batch.SetAddAsync(MarkaKey(i.Marka), id)
        };
        batch.Execute();
        await Task.WhenAll(tasks);

        return (await GetAsync(id, brojPregled: false))!;
    }

    public async Task<Oglas?> GetAsync(long id, bool brojPregled = true)
    {
        var entries = await _db.HashGetAllAsync(Key(id));
        if (entries.Length == 0) return null;

        if (brojPregled)
        {
            await _db.HashIncrementAsync(Key(id), "pregledi");
            await _db.SortedSetIncrementAsync("oglasi:pregledi", id, 1);
            entries = await _db.HashGetAllAsync(Key(id));
        }
        return Map(id, entries, await _db.KeyExistsAsync(RezKey(id)));
    }

    public async Task<List<Oglas>> ListaAsync(string sort, bool desc, string? marka)
    {
        var zset = sort switch { "cena" => "oglasi:cena", "pregledi" => "oglasi:pregledi", _ => "oglasi:datum" };
        var order = desc ? Order.Descending : Order.Ascending;
        var ids = await _db.SortedSetRangeByRankAsync(zset, 0, -1, order);

        var rezultat = new List<Oglas>();
        foreach (var raw in ids)
        {
            var id = (long)raw;
            if (!string.IsNullOrWhiteSpace(marka) &&
                !await _db.SetContainsAsync(MarkaKey(marka), id)) continue;

            var o = await GetAsync(id, brojPregled: false);
            if (o != null) rezultat.Add(o);
        }
        return rezultat;
    }

    public async Task<Oglas?> IzmeniAsync(long id, OglasInput i)
    {
        var staraMarka = (string?)await _db.HashGetAsync(Key(id), "marka");
        if (staraMarka == null) return null;

        var batch = _db.CreateBatch();
        var tasks = new List<Task>
        {
            batch.HashSetAsync(Key(id), new HashEntry[]
            {
                new("marka", i.Marka), new("model", i.Model),
                new("godiste", i.Godiste), new("kilometraza", i.Kilometraza),
                new("cena", i.Cena.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new("gorivo", i.Gorivo), new("opis", i.Opis),
                new("prodavacId", i.ProdavacId)
            }),
            batch.SortedSetAddAsync("oglasi:cena", id, (double)i.Cena)
        };
        if (!string.Equals(staraMarka, i.Marka, StringComparison.OrdinalIgnoreCase))
        {
            tasks.Add(batch.SetRemoveAsync(MarkaKey(staraMarka), id));
            tasks.Add(batch.SetAddAsync(MarkaKey(i.Marka), id));
        }
        batch.Execute();
        await Task.WhenAll(tasks);
        return await GetAsync(id, brojPregled: false);
    }

    public async Task<bool> ObrisiAsync(long id)
    {
        var marka = (string?)await _db.HashGetAsync(Key(id), "marka");
        if (marka == null) return false;

        var batch = _db.CreateBatch();
        var tasks = new List<Task>
        {
            batch.KeyDeleteAsync(Key(id)),
            batch.KeyDeleteAsync(RezKey(id)),
            batch.SortedSetRemoveAsync("oglasi:cena", id),
            batch.SortedSetRemoveAsync("oglasi:datum", id),
            batch.SortedSetRemoveAsync("oglasi:pregledi", id),
            batch.SetRemoveAsync(MarkaKey(marka), id)
        };
        batch.Execute();
        await Task.WhenAll(tasks);
        return true;
    }

    public async Task<(bool ok, string? poruka)> RezervisiAsync(long id, string kupacId)
    {
        if (!await _db.KeyExistsAsync(Key(id))) return (false, "Oglas ne postoji.");
        var uspeh = await _db.StringSetAsync(RezKey(id), kupacId, RezervacijaTtl, When.NotExists);
        return uspeh ? (true, null) : (false, "Vozilo je vec rezervisano.");
    }

    public async Task<bool> OtkaziRezervacijuAsync(long id, string kupacId)
    {
        var vlasnik = (string?)await _db.StringGetAsync(RezKey(id));
        if (vlasnik != kupacId) return false;
        return await _db.KeyDeleteAsync(RezKey(id));
    }

    public async Task<(string kupacId, double sekunde)?> StatusRezervacijeAsync(long id)
    {
        var kupac = (string?)await _db.StringGetAsync(RezKey(id));
        if (kupac == null) return null;
        var ttl = await _db.KeyTimeToLiveAsync(RezKey(id));
        return (kupac, ttl?.TotalSeconds ?? 0);
    }

    static Oglas Map(long id, HashEntry[] e, bool rezervisan)
    {
        var d = e.ToDictionary(x => x.Name.ToString(), x => x.Value.ToString());
        return new Oglas(
            id, d["marka"], d["model"], int.Parse(d["godiste"]), int.Parse(d["kilometraza"]),
            decimal.Parse(d["cena"], System.Globalization.CultureInfo.InvariantCulture),
            d["gorivo"], d["opis"], d["prodavacId"],
            long.Parse(d["datum"]), long.Parse(d["pregledi"]), rezervisan);
    }
}
