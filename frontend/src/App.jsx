import { useEffect, useState } from "react";
import { api } from "./api.js";
import Pretrage from "./Pretrage.jsx";

const KUPAC_ID = "kupac1"; // privremeno, dok nema prijave korisnika
const PRAZNO = { marka: "", model: "", godiste: 2015, kilometraza: 0, cena: 0, gorivo: "Dizel", opis: "", prodavacId: "prodavac1" };

export default function App() {
  const [oglasi, setOglasi] = useState([]);
  const [sort, setSort] = useState("datum");
  const [order, setOrder] = useState("desc");
  const [marka, setMarka] = useState("");
  const [forma, setForma] = useState(PRAZNO);
  const [poruka, setPoruka] = useState("");

  const ucitaj = () =>
    api.lista({ sort, order, marka }).then(setOglasi).catch((e) => setPoruka(e.message));

  useEffect(() => { ucitaj(); }, [sort, order, marka]);

  const akcija = async (fn, uspeh) => {
    try { await fn(); setPoruka(uspeh); } catch (e) { setPoruka(e.message); }
    ucitaj();
  };

  const sacuvaj = (e) => {
    e.preventDefault();
    akcija(async () => { await api.kreiraj(forma); setForma(PRAZNO); }, "Oglas je objavljen.");
  };

  const polje = (ime, tip = "text") => (
    <input
      type={tip}
      placeholder={ime}
      value={forma[ime]}
      onChange={(e) => setForma({ ...forma, [ime]: tip === "number" ? +e.target.value : e.target.value })}
      required
    />
  );

  return (
    <div className="stranica">
      <header>
        <h1>AutoMarket</h1>
        <p>Polovni automobili. Rezervacija traje 15 minuta.</p>
      </header>

      {poruka && <div className="poruka" onClick={() => setPoruka("")}>{poruka}</div>}

      <section className="alati">
        <input placeholder="Filtriraj po marki" value={marka} onChange={(e) => setMarka(e.target.value)} />
        <select value={sort} onChange={(e) => setSort(e.target.value)}>
          <option value="datum">Datum</option>
          <option value="cena">Cena</option>
          <option value="pregledi">Broj pregleda</option>
        </select>
        <select value={order} onChange={(e) => setOrder(e.target.value)}>
          <option value="desc">Opadajuce</option>
          <option value="asc">Rastuce</option>
        </select>
      </section>

      <main>
        <ul className="oglasi">
          {oglasi.length === 0 && <li className="prazno">Nema oglasa. Dodajte prvi sa desne strane.</li>}
          {oglasi.map((o) => (
            <li key={o.id} className="oglas">
              <div className="cena">{o.cena.toLocaleString("sr-RS")} €</div>
              <div>
                <h3>{o.marka} {o.model}</h3>
                <p>{o.godiste}. · {o.kilometraza.toLocaleString("sr-RS")} km · {o.gorivo} · {o.pregledi} pregleda</p>
                <p className="opis">{o.opis}</p>
              </div>
              <div className="dugmad">
                {o.rezervisan ? (
                  <button onClick={() => akcija(() => api.otkazi(o.id, KUPAC_ID), "Rezervacija je otkazana.")}>
                    Rezervisano, otkazi
                  </button>
                ) : (
                  <button className="glavno" onClick={() => akcija(() => api.rezervisi(o.id, KUPAC_ID), "Vozilo je rezervisano na 15 minuta.")}>
                    Rezervisi
                  </button>
                )}
                <button onClick={() => akcija(() => api.obrisi(o.id), "Oglas je obrisan.")}>Obrisi</button>
              </div>
            </li>
          ))}
        </ul>

        <div className="bocno">
          <form className="forma" onSubmit={sacuvaj}>
            <h2>Novi oglas</h2>
            {polje("marka")}
            {polje("model")}
            {polje("godiste", "number")}
            {polje("kilometraza", "number")}
            {polje("cena", "number")}
            {polje("gorivo")}
            <textarea placeholder="opis" value={forma.opis} onChange={(e) => setForma({ ...forma, opis: e.target.value })} />
            <button className="glavno" type="submit">Objavi oglas</button>
          </form>

          <Pretrage kupacId={KUPAC_ID} />
        </div>
      </main>
    </div>
  );
}
