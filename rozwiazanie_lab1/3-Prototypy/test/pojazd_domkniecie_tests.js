'use strict';

var expect = require('chai').expect;
var Pojazd = require('../src/pojazd_domkniecie');

describe('pojazd-domkniecie: interfejs', function () {
    var pojazd;

    beforeEach(function () {
        pojazd = new Pojazd('TEST 1234', 120);
    });

    it('nowy pojazd powinien stac', function () {
        expect(pojazd.status()).to.eql({ id: 'TEST 1234', max_predkosc: 120, predkosc: 0, jedzie: false });
    });

    it('start powinien ustawic predkosc', function () {
        expect(pojazd.start(50)).to.equal(50);
        expect(pojazd.status().predkosc).to.equal(50);
        expect(pojazd.status().jedzie).to.equal(true);
    });

    it('start nie powinien przekroczyc predkosci maksymalnej', function () {
        expect(pojazd.start(300)).to.equal(120);
    });

    it('start z niepoprawna predkoscia powinien rzucic wyjatek', function () {
        expect(function () { pojazd.start(-5); }).to.throw('Predkosc musi byc liczba dodatnia');
    });

    it('stop powinien zatrzymac pojazd', function () {
        pojazd.start(80);
        expect(pojazd.stop()).to.equal(0);
        expect(pojazd.status().jedzie).to.equal(false);
    });
});

describe('pojazd-domkniecie: prywatnosc pol', function () {
    var pojazd;

    beforeEach(function () {
        pojazd = new Pojazd('TEST 1234', 120);
    });

    it('pola nie sa dostepne do odczytu z zewnatrz', function () {
        expect(pojazd.id).to.be.undefined;
        expect(pojazd.max_predkosc).to.be.undefined;
        expect(pojazd.predkosc).to.be.undefined;
        expect(Object.keys(pojazd)).to.have.members(['status', 'start', 'stop']);
    });

    it('zapis do pola z zewnatrz tworzy nowa wlasciwosc i nie zmienia stanu wewnetrznego', function () {
        pojazd.predkosc = 999;
        pojazd.id = 'PODMIANA';
        pojazd.max_predkosc = 1000;

        expect(pojazd.predkosc).to.equal(999);
        expect(pojazd.status()).to.eql({ id: 'TEST 1234', max_predkosc: 120, predkosc: 0, jedzie: false });
        expect(pojazd.start(500)).to.equal(120);
    });
});
