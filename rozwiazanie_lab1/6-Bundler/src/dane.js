import Biblioteka from '../../4-Biblioteka/src/biblioteka';

export const utworz_biblioteke = () => new Biblioteka('Biblioteka PG').dodaj(
    { autor: 'Stanislaw Lem', tytul: 'Solaris', cena: 39.9, slowa_kluczowe: ['science fiction', 'kosmos'] },
    { autor: 'Adam Mickiewicz', tytul: 'Dziady', cena: 19.5, slowa_kluczowe: ['romantyzm', 'dramat'] },
    { autor: 'Boleslaw Prus', tytul: 'Lalka', cena: 29, slowa_kluczowe: ['pozytywizm', 'powiesc'] },
    { autor: 'Andrzej Sapkowski', tytul: 'Ostatnie zyczenie', cena: 45, slowa_kluczowe: ['fantasy', 'powiesc'] }
);
