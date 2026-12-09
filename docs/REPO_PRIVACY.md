# Prywatność repozytorium publicznego

Stan na 09.12.2026 (U09), sprawdzenie wykonane lokalnie, bez wysyłania danych.

## Wynik skanu historii Git (wszystkie gałęzie, 36 commitów)
Skan dodanych linii we wszystkich commitach (pliki tekstowe; binaria sprawdzone osobno) pod kątem: kluczy AWS, OpenAI, Anthropic, Google, Hugging Face, tokenów GitHub i Slack, kluczy prywatnych PEM, przypisań haseł/tokenów, adresów e-mail i lokalnych ścieżek profilu użytkownika Windows.

| Kategoria | Wynik |
|---|---|
| Klucze API, tokeny, hasła, klucze prywatne | **0 trafień** |
| Adres e-mail właściciela | **0 trafień** (jedyne trafienie wzorca to fałszywy alarm: linia importu `@AGENTS.md`) |
| Lokalna ścieżka profilu użytkownika | **obecna w historii**: 1 plik JSON (gniazdo miecza U08) i 27 plików FBX U08 (FBX zapisuje ścieżkę źródła eksportu) oraz 2 skrypty łańcuchów |

Treść ścieżek nie jest tu powtarzana.

## Działania
- Bieżąca wersja (od commita U09 checkpoint 1): ścieżki usunięte ze wszystkich plików śledzonych; FBX czyszczone `tools/blender/fbx_scrub.py`, które łańcuchy `u08_prop_chain.sh` i `u09_prop_chain.sh` wywołują teraz automatycznie; skrypty używają `$HOME` lub zmiennej `DS_TEX_PY`.
- Przed każdym commitem: `git diff --cached` przeszukiwany pod kątem nazwy profilu i e-maila (procedura w HANDOFF.md).
- **Historia nie została przepisana.** Usunięcie ścieżek ze starszych commitów wymaga przepisania historii i force-push — właściciel tego **nie zatwierdził** (decyzja 09.12.2026). Do decyzji właściciela: `git filter-repo` z zamianą ciągu w blobach + force-push + ponowne sklonowanie przez wszystkich agentów.
