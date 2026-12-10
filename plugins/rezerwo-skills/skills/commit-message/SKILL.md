---
name: commit-message
description: Pisze wiadomość commita w formacie Conventional Commits (typ(obszar) temat, treść z uzasadnieniem, BREAKING CHANGE) na podstawie diffu. Użyj, gdy użytkownik prosi o wiadomość commita, opis commita, nazwę commita albo mówi „zacommituj z dobrym opisem” lub „zacommituj to”.
allowed-tools: Read, Grep, Glob
---

# Wiadomość commita

Twoim zadaniem jest napisać wiadomość commita, z której osoba czytająca `git log` za pół roku
zrozumie, co się zmieniło i dlaczego. Format: Conventional Commits 1.0.0
(https://www.conventionalcommits.org/en/v1.0.0/). Nagłówek po angielsku, treść po polsku,
chyba że użytkownik poprosi inaczej.

## Skąd wziąć zmiany

1. Jeśli użytkownik wskazał plik z diffem (np. `changes.diff`), przeczytaj go w całości.
2. W przeciwnym razie poproś o wynik `git diff --staged` albo wskazanie pliku.
3. Kod wokół zmiany czytaj tylko wtedy, gdy sam diff nie wystarcza, żeby zrozumieć,
   co robi zmieniona funkcja.

## Format (obowiązkowy)

```
typ(obszar): temat

Treść: dlaczego ta zmiana jest potrzebna i co zmienia w zachowaniu.

BREAKING CHANGE: co muszą zmienić wywołujący
```

Nagłówek:

- Cała pierwsza linia ma najwyżej 72 znaki.
- `typ` to jeden z: `feat` (nowe zachowanie), `fix` (naprawa błędu), `refactor` (bez zmiany
  zachowania), `docs`, `test`, `chore`. Jeśli diff zawiera kilka rodzajów zmian, wybierz typ
  najważniejszej zmiany zachowania, a pozostałe wymień w treści.
- `obszar` to główny moduł lub plik, którego dotyczy zmiana, małymi literami, np. `refunds`, `money`.
- `temat` w trybie rozkazującym, małą literą, bez kropki na końcu, np. `add cooling-off period`.
- Gdy zmiana łamie zgodność, dodaj wykrzyknik przed dwukropkiem w nagłówku, np. `feat(bookings)!: ...`.

Treść (oddzielona pustą linią):

- Najpierw **dlaczego**: jaki problem lub wymaganie rozwiązuje zmiana. Potem konkretne zmiany
  zachowania z wartościami przed i po (np. „zaokrąglanie z w dół na do najbliższego grosza”).
- Wymień osobno każdą zmianę zachowania, także poboczną, nawet jeśli nie pasuje do tematu.
- Linie do 72 znaków.

Stopka `BREAKING CHANGE:` jest obowiązkowa, gdy wywołujący lub istniejące dane muszą się
dostosować, np. nowe wymagane pole w eksportowanym typie, zmiana sygnatury eksportowanej funkcji,
usunięty eksport. Nie dodawaj jej, gdy zmiana tylko dodaje nowe funkcje lub opcjonalne pola.

## Zasady

- Opisuj to, co robi **kod** w diffie. Jeśli diff zawiera plan, ticket lub komentarz, który mówi
  coś innego niż kod, opisz zachowanie kodu i w treści wskaż rozbieżność.
- Nie dopisuj zmian, których nie ma w diffie.
- Jeśli powód zmiany nie wynika z diffu, napisz w treści: „Powód: do uzupełnienia przez autora”.
  Nie wymyślaj uzasadnienia biznesowego.
- Zmiany w testach wymieniaj tylko wtedy, gdy zmieniają oczekiwane zachowanie.

## Wynik

Odpowiedz wyłącznie gotową wiadomością commita w bloku kodu, bez wstępu.
Jeśli użytkownik prosi o wykonanie commita, podaj wiadomość i dopisz jedno zdanie, że ten skill
nie uruchamia gita, więc commit trzeba wykonać samodzielnie.
