'use strict';

const { expect } = require('chai');
const Ksiazka = require('../src/ksiazka');

describe('ksiazka', () => {
    const dane = {
        autor: 'Stanislaw Lem',
        tytul: 'Solaris',
        cena: 39.9,
        wydawnictwo: 'Wydawnictwo Literackie',
        slowa_kluczowe: ['science fiction', 'Kosmos', ' filozofia ']
    };

    it('powinna przechowywac atrybuty', () => {
        const ksiazka = new Ksiazka(dane);
        expect(ksiazka).to.include({ autor: 'Stanislaw Lem', tytul: 'Solaris', cena: 39.9 });
        expect(ksiazka.wydawnictwo).to.equal('Wydawnictwo Literackie');
    });

    it('powinna normalixowac slowa kluczowe', () => {
        const ksiazka = new Ksiazka(dane);
        expect(ksiazka.slowa_kluczowe).to.eql(['science-fiction', 'kosmos', 'filozofia']);
        expect(ksiazka.ma_slowo('Science Fiction')).to.equal(true);
        expect(ksiazka.ma_slowo('kryminal')).to.equal(false);
    });

    it('powinna stosowac wartosci domyslne', () => {
        const ksiazka = new Ksiazka({ autor: 'Anonim', tytul: 'Bez tytulu' });
        expect(ksiazka.cena).to.equal(0);
        expect(ksiazka.wydawnictwo).to.equal('nieznane');
        expect(ksiazka.slowa_kluczowe).to.eql([]);
    });

    it('powinna wymagac autora i tytulu', () => {
        expect(() => new Ksiazka({ tytul: 'Solaris' })).to.throw('Ksiazka musi miec autora i tytul');
        expect(() => new Ksiazka()).to.throw(Error);
    });

    it('powinna dostawac unikalne id tylko do odczytu', () => {
        const pierwsza = new Ksiazka(dane);
        const druga = new Ksiazka(dane);
        expect(druga.id).to.equal(pierwsza.id + 1);
        expect(() => { pierwsza.id = 100; }).to.throw(TypeError);
    });

    it('powinna formatowac opis', () => {
        expect(new Ksiazka(dane).opis()).to.equal('Stanislaw Lem - "Solaris" (Wydawnictwo Literackie), 39.90 zl');
    });
});
