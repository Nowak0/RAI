const wiersz = (biblioteka, ksiazka) => {
    const czytelnik = biblioteka.kto_wypozyczyl(ksiazka.id);
    const akcja = czytelnik
        ? `<button data-zwroc="${ksiazka.id}">Zwróć</button>`
        : `<button data-wypozycz="${ksiazka.id}">Wypożycz</button>`;
    return `
        <tr>
            <td>${ksiazka.opis()}</td>
            <td>${ksiazka.slowa_kluczowe.join(', ')}</td>
            <td>${czytelnik ?? '—'}</td>
            <td>${akcja}</td>
        </tr>`;
};

export const renderuj = (korzen, biblioteka, { fraza = '' } = {}) => {
    const ksiazki = fraza ? biblioteka.szukaj(fraza) : biblioteka.ksiazki;
    korzen.innerHTML = `
        <h1>${biblioteka.nazwa}</h1>
        <input id="szukaj" placeholder="Szukaj po słowie kluczowym" value="${fraza}">
        <table>
            <thead><tr><th>Książka</th><th>Słowa kluczowe</th><th>Wypożyczył</th><th></th></tr></thead>
            <tbody>${ksiazki.map((ksiazka) => wiersz(biblioteka, ksiazka)).join('')}</tbody>
        </table>
        <p>Operacji w historii: ${biblioteka.lista_wypozyczen.length}</p>`;
};
