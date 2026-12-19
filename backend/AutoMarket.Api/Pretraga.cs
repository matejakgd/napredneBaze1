namespace AutoMarket.Api;

public record PretragaInput(
    string KupacId, string Naziv,
    string? Marka, decimal? CenaDo, int? GodisteOd, string? Gorivo);

public record Pretraga(
    long Id, string KupacId, string Naziv,
    string? Marka, decimal? CenaDo, int? GodisteOd, string? Gorivo, long Datum);
