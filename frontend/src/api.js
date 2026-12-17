const BASE = "/api/oglasi";

async function req(url, options) {
  const res = await fetch(url, {
    headers: { "Content-Type": "application/json" },
    ...options,
  });
  if (!res.ok) {
    const body = await res.json().catch(() => ({}));
    throw new Error(body.poruka || `Greska ${res.status}`);
  }
  return res.status === 204 ? null : res.json();
}

export const api = {
  lista: ({ sort = "datum", order = "desc", marka = "" } = {}) =>
    req(`${BASE}?sort=${sort}&order=${order}&marka=${encodeURIComponent(marka)}`),
  detalji: (id) => req(`${BASE}/${id}`),
  kreiraj: (o) => req(BASE, { method: "POST", body: JSON.stringify(o) }),
  izmeni: (id, o) => req(`${BASE}/${id}`, { method: "PUT", body: JSON.stringify(o) }),
  obrisi: (id) => req(`${BASE}/${id}`, { method: "DELETE" }),
  rezervisi: (id, kupacId) =>
    req(`${BASE}/${id}/rezervacija`, { method: "POST", body: JSON.stringify({ kupacId }) }),
  otkazi: (id, kupacId) => req(`${BASE}/${id}/rezervacija/${kupacId}`, { method: "DELETE" }),
};
