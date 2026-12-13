import './style.css';
import { utworz_biblioteke } from './dane';
import { renderuj } from './widok';

const korzen = document.getElementById('app');
const biblioteka = utworz_biblioteke();
const stan = { fraza: '' };

let rysuj = renderuj;
const odswiez = () => rysuj(korzen, biblioteka, stan);

korzen.addEventListener('click', ({ target }) => {
    const { wypozycz, zwroc } = target.dataset;
    if (wypozycz) {
        const czytelnik = prompt('Kto wypożycza?', 'Jan');
        if (czytelnik) {
            biblioteka.wypozycz(Number(wypozycz), czytelnik);
        }
        odswiez();
    } else if (zwroc) {
        biblioteka.zwroc(Number(zwroc));
        odswiez();
    }
});

korzen.addEventListener('change', ({ target }) => {
    if (target.id === 'szukaj') {
        stan.fraza = target.value.trim();
        odswiez();
    }
});

odswiez();

if (module.hot) {
    module.hot.accept('./widok', () => {
        rysuj = require('./widok').renderuj;
        odswiez();
    });
}
