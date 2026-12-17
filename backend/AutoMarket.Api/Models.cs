namespace AutoMarket.Api;

public record OglasInput(
    string Marka, string Model, int Godiste, int Kilometraza,
    decimal Cena, string Gorivo, string Opis, string ProdavacId);

public record Oglas(
    long Id, string Marka, string Model, int Godiste, int Kilometraza,
    decimal Cena, string Gorivo, string Opis, string ProdavacId,
    long Datum, long Pregledi, bool Rezervisan);

public record RezervacijaInput(string KupacId);
