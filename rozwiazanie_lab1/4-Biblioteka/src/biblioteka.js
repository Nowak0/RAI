'use strict';

const Ksiazka = require('./ksiazka');

class Biblioteka {
    #ksiazki = new Map();
    #wypozyczenia = new Map();
    #historia = [];

    constructor(nazwa = 'Biblioteka') {
        this.nazwa = nazwa;
    }

    dodaj(...ksiazki) {
        ksiazki
            .map((ksiazka) => (ksiazka instanceof Ksiazka ? ksiazka : new Ksiazka(ksiazka)))
            .forEach((ksiazka) => this.#ksiazki.set(ksiazka.id, ksiazka));
        return this;
    }

    get ksiazki() {
        return [...this.#ksiazki.values()];
    }

    get lista_wypozyczen() {
        return this.#historia.map((wpis) => ({ ...wpis }));
    }

    wypozycz(id, czytelnik, data = new Date()) {
        const ksiazka = this.#znajdz(id);
        if (this.#wypozyczenia.has(id)) {
            throw new Error(`Ksiazka "${ksiazka.tytul}" jest juz wypozyczona`);
        }
        this.#wypozyczenia.set(id, { czytelnik, data });
        this.#zapisz('wypozyczenie', id, czytelnik, data);
        return ksiazka;
    }

    zwroc(id, data = new Date()) {
        const ksiazka = this.#znajdz(id);
        const wypozyczenie = this.#wypozyczenia.get(id);
        if (!wypozyczenie) {
            throw new Error(`Ksiazka "${ksiazka.tytul}" nie jest wypozyczona`);
        }
        this.#wypozyczenia.delete(id);
        this.#zapisz('zwrot', id, wypozyczenie.czytelnik, data);
        return ksiazka;
    }

    kto_wypozyczyl(id) {
        return this.#wypozyczenia.get(id)?.czytelnik ?? null;
    }

    szukaj(...slowa) {
        return this.ksiazki.filter((ksiazka) => slowa.some((slowo) => ksiazka.ma_slowo(slowo)));
    }

    tytuly_ze_strzalka() {
        return this.ksiazki.map((ksiazka) => `${this.nazwa}: ${ksiazka.tytul}`);
    }

    tytuly_z_funkcja() {
        return this.ksiazki.map(function (ksiazka) {
            return `${this.nazwa}: ${ksiazka.tytul}`;
        });
    }

    #znajdz(id) {
        const ksiazka = this.#ksiazki.get(id);
        if (!ksiazka) {
            throw new Error(`Brak ksiazki o id ${id}`);
        }
        return ksiazka;
    }

    #zapisz(typ, id, czytelnik, data) {
        this.#historia.push({ typ, id, czytelnik, data });
    }
}

module.exports = Biblioteka;
