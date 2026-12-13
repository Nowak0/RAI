'use strict';

class Ksiazka {
    static #nastepne_id = 1;

    #id;

    constructor({ autor, tytul, cena = 0, wydawnictwo = 'nieznane', slowa_kluczowe = [] } = {}) {
        if (!autor || !tytul) {
            throw new Error('Ksiazka musi miec autora i tytul');
        }
        this.#id = Ksiazka.#nastepne_id++;
        this.autor = autor;
        this.tytul = tytul;
        this.cena = cena;
        this.wydawnictwo = wydawnictwo;
        this.slowa_kluczowe = slowa_kluczowe.map((slowo) => Ksiazka.#normalizuj(slowo));
    }

    get id() {
        return this.#id;
    }

    static #normalizuj(slowo) {
        return slowo.trim().toLowerCase().replaceAll(' ', '-');
    }

    ma_slowo(slowo) {
        return this.slowa_kluczowe.includes(Ksiazka.#normalizuj(slowo));
    }

    opis() {
        const { autor, tytul, wydawnictwo, cena } = this;
        return `${autor} - "${tytul}" (${wydawnictwo}), ${cena.toFixed(2)} zl`;
    }
}

module.exports = Ksiazka;
