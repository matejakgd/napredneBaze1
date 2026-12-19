import { useEffect, useState } from "react";
import { api } from "./api.js";
import "./pretrage.css";

const PRAZNO = { naziv: "", marka: "", cenaDo: "", godisteOd: "", gorivo: "" };

export default function Pretrage({ kupacId }) {
  const [lista, setLista] = useState([]);
  const [forma, setForma] = useState(PRAZNO);
  const [izmena, setIzmena] = useState(null); // id pretrage koja se menja
  const [greska, setGreska] = useState("");

  const ucitaj = () =>
    api.pretrage(kupacId).then(setLista).catch((e) => setGreska(e.message));

  useEffect(() => { ucitaj(); }, [kupacId]);

  const telo = () => ({
    kupacId,
    naziv: forma.naziv,
    marka: forma.marka || null,
    cenaDo: forma.cenaDo === "" ? null : Number(forma.cenaDo),
    godisteOd: forma.godisteOd === "" ? null : Number(forma.godisteOd),
    gorivo: forma.gorivo || null,
  });

  const sacuvaj = async (e) => {
    e.preventDefault();
    setGreska("");
    try {
      if (izmena) await api.izmeniPretragu(izmena, telo());
      else await api.kreirajPretragu(telo());
      otkazi();
      ucitaj();
    } catch (err) { setGreska(err.message); }
  };

  const uredi = (p) => {
    setIzmena(p.id);
    setForma({
      naziv: p.naziv, marka: p.marka ?? "", cenaDo: p.cenaDo ?? "",
      godisteOd: p.godisteOd ?? "", gorivo: p.gorivo ?? "",
    });
  };

  const otkazi = () => { setIzmena(null); setForma(PRAZNO); };

  const obrisi = async (id) => {
    setGreska("");
    try { await api.obrisiPretragu(id, kupacId); if (izmena === id) otkazi(); ucitaj(); }
    catch (err) { setGreska(err.message); }
  };

  const opis = (p) =>
    [p.marka, p.cenaDo && `do ${p.cenaDo} €`, p.godisteOd && `od ${p.godisteOd}.`, p.gorivo]
      .filter(Boolean).join(", ") || "Bez filtera";

  const unos = (ime, placeholder, tip = "text") => (
    <input type={tip} placeholder={placeholder} value={forma[ime]}
      onChange={(e) => setForma({ ...forma, [ime]: e.target.value })} />
  );

  return (
    <section className="pretrage">
      <h2>Moje pretrage</h2>
      {greska && <p className="greska">{greska}</p>}

      <ul>
        {lista.length === 0 && <li className="prazno">Nemate sacuvanih pretraga.</li>}
        {lista.map((p) => (
          <li key={p.id}>
            <div>
              <strong>{p.naziv}</strong>
              <span>{opis(p)}</span>
            </div>
            <div className="dugmad-red">
              <button onClick={() => uredi(p)}>Izmeni</button>
              <button onClick={() => obrisi(p.id)}>Obrisi</button>
            </div>
          </li>
        ))}
      </ul>

      <form onSubmit={sacuvaj}>
        <h3>{izmena ? "Izmena pretrage" : "Nova pretraga"}</h3>
        <input placeholder="Naziv pretrage" value={forma.naziv} required
          onChange={(e) => setForma({ ...forma, naziv: e.target.value })} />
        {unos("marka", "Marka")}
        {unos("cenaDo", "Cena do (€)", "number")}
        {unos("godisteOd", "Godiste od", "number")}
        {unos("gorivo", "Gorivo")}
        <div className="dugmad-red">
          <button className="glavno" type="submit">{izmena ? "Sacuvaj izmene" : "Sacuvaj pretragu"}</button>
          {izmena && <button type="button" onClick={otkazi}>Odustani</button>}
        </div>
      </form>
    </section>
  );
}
