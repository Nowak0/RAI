'use strict';

function Pojazd(id, max_predkosc) {
    var predkosc = 0;

    this.status = function () {
        return {
            id: id,
            max_predkosc: max_predkosc,
            predkosc: predkosc,
            jedzie: predkosc > 0
        };
    };

    this.start = function (nowa_predkosc) {
        if (typeof nowa_predkosc !== 'number' || nowa_predkosc <= 0) {
            throw new Error('Predkosc musi byc liczba dodatnia');
        }
        predkosc = Math.min(nowa_predkosc, max_predkosc);
        return predkosc;
    };

    this.stop = function () {
        predkosc = 0;
        return predkosc;
    };
}

module.exports = Pojazd;
