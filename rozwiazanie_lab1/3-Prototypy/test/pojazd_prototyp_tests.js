'use strict';

var expect = require('chai').expect;
var Pojazd = require('../src/pojazd_prototyp');

describe('pojazd-prototyp: interfejs', function () {
    var pojazd;

    beforeEach(function () {
        pojazd = new Pojazd('TEST 1234', 120);
    });

    it('nowy pojazd powinien stac', function () {
        expect(pojazd.status()).to.eql({ id: 'TEST 1234', max_predkosc: 120, predkosc: 0, jedzie: false });
    });

    it('start powinien ustawic predkosc', function () {
        expect(pojazd.start(50)).to.equal(50);
        expect(pojazd.status().jedzie).to.equal(true);
    });

    it('start nie powinien przekroczyc predkosci maksymalnej', function () {
        expect(pojazd.start(300)).to.equal(120);
    });

    it('start z niepoprawna predkoscia powinien rzucic wyjatek', function () {
        expect(function () { pojazd.start(0); }).to.throw('Predkosc musi byc liczba dodatnia');
    });

    it('stop powinien zatrzymac pojazd', function () {
        pojazd.start(80);
        expect(pojazd.stop()).to.equal(0);
        expect(pojazd.status().jedzie).to.equal(false);
    });
});

describe('pojazd-prototyp: publiczne pola', function () {
    var pojazd;

    beforeEach(function () {
        pojazd = new Pojazd('TEST 1234', 120);
    });

    it('pola sa dostepne do odczytu z zewnatrz', function () {
        expect(pojazd.id).to.equal('TEST 1234');
        expect(pojazd.max_predkosc).to.equal(120);
        expect(pojazd.predkosc).to.equal(0);
        expect(Object.keys(pojazd)).to.have.members(['id', 'max_predkosc', 'predkosc']);
    });

    it('zapis pola z zewnatrz zmienia stan obiektu', function () {
        pojazd.predkosc = 999;
        expect(pojazd.status().predkosc).to.equal(999);

        pojazd.max_predkosc = 300;
        expect(pojazd.start(250)).to.equal(250);
    });
});

describe('pojazd-prototyp: prototype, constructor, _prototype', function () {
    var pojazd;

    beforeEach(function () {
        pojazd = new Pojazd('TEST 1234', 120);
    });

    it('konstruktor ma pole prototype, obiekt go nie ma', function () {
        expect(Pojazd.prototype).to.be.an('object');
        expect(pojazd.prototype).to.be.undefined;
    });

    it('constructor wskazuje na funkcje Pojazd i pochodzi z prototypu', function () {
        expect(pojazd.constructor).to.equal(Pojazd);
        expect(pojazd.hasOwnProperty('constructor')).to.equal(false);
    });

    it('ukryte _prototype nie jest dostepne pod ta nazwa, a wskazuje na prototype konstruktora', function () {
        expect(pojazd._prototype).to.be.undefined;
        expect(Object.getPrototypeOf(pojazd)).to.equal(Pojazd.prototype);
        expect(pojazd.__proto__).to.equal(Pojazd.prototype);
    });
});

describe('pojazd-prototyp: modyfikacja prototypu po utworzeniu obiektu', function () {
    var Lokalny;

    beforeEach(function () {
        delete require.cache[require.resolve('../src/pojazd_prototyp')];
        Lokalny = require('../src/pojazd_prototyp');
    });

    it('funkcja dodana do prototypu jest widoczna w istniejacych obiektach', function () {
        var pojazd = new Lokalny('TEST 1234', 120);
        Lokalny.prototype.trabi = function () { return this.id + ': bip bip'; };
        expect(pojazd.trabi()).to.equal('TEST 1234: bip bip');
    });

    it('nadpisanie funkcji w prototypie zmienia zachowanie istniejacych obiektow', function () {
        var pojazd = new Lokalny('TEST 1234', 120);
        Lokalny.prototype.stop = function () { return 'nie zatrzymam sie'; };
        expect(pojazd.stop()).to.equal('nie zatrzymam sie');
    });

    it('podmiana obiektu prototype dziala tylko dla nowych obiektow', function () {
        var stary = new Lokalny('STARY', 100);
        Lokalny.prototype = {
            trabi: function () { return 'bip bip'; }
        };
        var nowy = new Lokalny('NOWY', 100);

        expect(stary.start).to.be.a('function');
        expect(stary.trabi).to.be.undefined;
        expect(nowy.trabi()).to.equal('bip bip');
        expect(nowy.start).to.be.undefined;
    });
});
