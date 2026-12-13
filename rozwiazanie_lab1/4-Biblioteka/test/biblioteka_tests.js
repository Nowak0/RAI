'use strict';

const { expect } = require('chai');
const Biblioteka = require('../src/biblioteka');
const Ksiazka = require('../src/ksiazka');

describe('biblioteka', () => {
    let biblioteka;
    let solaris, dziady, lalka, wiedzmin;

    beforeEach(() => {
        solaris = new Ksiazka({ autor: 'Stanislaw Lem', tytul: 'Solaris', cena: 39.9, slowa_kluczowe: ['science fiction', 'kosmos'] });
        dziady = new Ksiazka({ autor: 'Adam Mickiewicz', tytul: 'Dziady', cena: 19.5, slowa_kluczowe: ['romantyzm', 'dramat'] });
        lalka = new Ksiazka({ autor: 'Boleslaw Prus', tytul: 'Lalka', cena: 29, slowa_kluczowe: ['pozytywizm', 'powiesc'] });
        wiedzmin = new Ksiazka({ autor: 'Andrzej Sapkowski', tytul: 'Ostatnie zyczenie', cena: 45, slowa_kluczowe: ['fantasy', 'powiesc'] });
        biblioteka = new Biblioteka('Biblioteka PG').dodaj(solaris, dziady, lalka, wiedzmin);
    });

    describe('dodawanie', () => {
        it('powinna przyjmowac dowolna liczbe ksiazek', () => {
            expect(biblioteka.ksiazki).to.have.lengthOf(4);
        });

        it('powinna tworzyc ksiazke z obiektu z danymi', () => {
            biblioteka.dodaj({ autor: 'Olga Tokarczuk', tytul: 'Bieguni' });
            expect(biblioteka.ksiazki.map(({ tytul }) => tytul)).to.include('Bieguni');
        });
    });

    describe('wypozycz', () => {
        it('powinna wypozyczyc dostepna ksiazke', () => {
            expect(biblioteka.wypozycz(solaris.id, 'Jan')).to.equal(solaris);
            expect(biblioteka.kto_wypozyczyl(solaris.id)).to.equal('Jan');
        });

        it('nie powinna wypozyczyc ksiazki juz wypozyczonej', () => {
            biblioteka.wypozycz(solaris.id, 'Jan');
            expect(() => biblioteka.wypozycz(solaris.id, 'Anna')).to.throw('Ksiazka "Solaris" jest juz wypozyczona');
        });

        it('nie powinna wypozyczyc nieistniejacej ksiazki', () => {
            expect(() => biblioteka.wypozycz(-1, 'Jan')).to.throw('Brak ksiazki o id -1');
        });
    });

    describe('zwroc', () => {
        it('powinna przyjac zwrot i zwolnic ksiazke', () => {
            biblioteka.wypozycz(dziady.id, 'Anna');
            expect(biblioteka.zwroc(dziady.id)).to.equal(dziady);
            expect(biblioteka.kto_wypozyczyl(dziady.id)).to.be.null;
        });

        it('nie powinna przyjac zwrotu niewypozyczonej ksiazki', () => {
            expect(() => biblioteka.zwroc(dziady.id)).to.throw('Ksiazka "Dziady" nie jest wypozyczona');
        });
    });

    describe('lista wypozyczen i zwrotow', () => {
        it('powinna rejestrowac historie operacji', () => {
            const dzien = new Date('2026-03-01');
            biblioteka.wypozycz(solaris.id, 'Jan', dzien);
            biblioteka.zwroc(solaris.id, dzien);
            biblioteka.wypozycz(solaris.id, 'Anna', dzien);

            expect(biblioteka.lista_wypozyczen.map(({ typ, czytelnik }) => `${typ}:${czytelnik}`))
                .to.eql(['wypozyczenie:Jan', 'zwrot:Jan', 'wypozyczenie:Anna']);
        });
    });

    describe('kto_wypozyczyl', () => {
        it('powinna zwrocic null dla niewypozyczonej lub nieznanej ksiazki', () => {
            expect(biblioteka.kto_wypozyczyl(lalka.id)).to.be.null;
            expect(biblioteka.kto_wypozyczyl(12345)).to.be.null;
        });
    });

    describe('szukaj', () => {
        it('powinna znalezc ksiazki po jednym slowie kluczowym', () => {
            expect(biblioteka.szukaj('powiesc')).to.have.members([lalka, wiedzmin]);
        });

        it('powinna znalezc ksiazki pasujace do dowolnego ze slow', () => {
            expect(biblioteka.szukaj('Science Fiction', 'dramat')).to.have.members([solaris, dziady]);
        });

        it('powinna zwrocic pusta liste gdy nic nie pasuje', () => {
            expect(biblioteka.szukaj('kryminal')).to.eql([]);
        });
    });

    describe('this w funkcji zagniezdzonej i strzalkowej', () => {
        it('funkcja strzalkowa dziedziczy this z metody', () => {
            expect(biblioteka.tytuly_ze_strzalka()[0]).to.equal('Biblioteka PG: Solaris');
        });

        it('zwykla funkcja zagniezdzona ma this === undefined w trybie strict', () => {
            expect(() => biblioteka.tytuly_z_funkcja()).to.throw(TypeError);
        });
    });
});
