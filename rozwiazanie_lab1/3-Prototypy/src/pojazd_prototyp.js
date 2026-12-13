'use strict';

function Pojazd(id, max_predkosc) {
    this.id = id;
    this.max_predkosc = max_predkosc;
    this.predkosc = 0;
}

Pojazd.prototype.status = function () {
    return {
        id: this.id,
        max_predkosc: this.max_predkosc,
        predkosc: this.predkosc,
        jedzie: this.predkosc > 0
    };
};

Pojazd.prototype.start = function (nowa_predkosc) {
    if (typeof nowa_predkosc !== 'number' || nowa_predkosc <= 0) {
        throw new Error('Predkosc musi byc liczba dodatnia');
    }
    this.predkosc = Math.min(nowa_predkosc, this.max_predkosc);
    return this.predkosc;
};

Pojazd.prototype.stop = function () {
    this.predkosc = 0;
    return this.predkosc;
};

module.exports = Pojazd;
