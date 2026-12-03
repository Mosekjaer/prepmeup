# docs/

LaTeX-projektet: rapport, bilag og standalone-dokumenter. Se [docs/README.md](README.md) for opsætning.
Rod-[CLAUDE.md](../CLAUDE.md) gælder også her.

## Sprog

Rapport og bilag skrives på **engelsk**.
Undtagelse: dagsordener i `appendices/process/09-meeting-invitations/` og mødereferater i `appendices/process/10-meeting-minutes/` skrives på **dansk** og beholder `\usepackage[danish]{babel}`.

## Pakker

Alle LaTeX-pakker deklareres i `report/styles/dependencies.sty`. Aldrig et `\usepackage` i et kapitel eller i `main.tex`.
Standalone-dokumenter i `standalone/` og bilag er selvstændige og har deres egen præambel.

## Referencer

Citation style er **numerisk** (biblatex `style=numeric, sorting=none` — nummereret efter første optræden, ikke alfabetisk). Sat op i `report/styles/dependencies.sty` for rapporten og i `appendices/appendix-style.sty` for bilag, så begge bruger samme stil. AU stiller ikke krav om en bestemt style, kun konsekvens — og hvis numerisk: kronologisk nummerering (`god-rapportskrivning.md`). Denne stil matcher AU ECE's egen rapportskabelon.

Alle kilder samles i **én fælles fil**: `assets/references.bib`. Et bilag der har brug for kilder tilføjer `\addbibresource{../../../assets/references.bib}` (juster antal `../` efter dybde) og `\printbibliography` — opret aldrig en ny `.bib`-fil pr. bilag.

**Nøglekonvention:** kebab-case, `<organisation-eller-forfatter>-<emneord>[-<årstal>]`, fx `samsik-forberedt-paa-kriser`, `keycloak-authorization-services`. Undgår konflikter når flere tilføjer kilder samtidig.

**Kilder der ikke er bøger eller artikler** (myndighedsretningslinjer, leverandørdokumentation som Microsoft/Keycloak/Coolify-docs, GitHub-repos) citeres som `@online` (organisation som `author` i dobbelt-klammer, `{{Beredskabsstyrelsen}}`, så biblatex ikke tolker det som fornavn/efternavn) eller `@software` for et repo. Tilgangsdato skrives i `urldate`-feltet, ikke som fritekst i `note`.

`assets/references.bib` har én eksempelkilde af hver type (`@online`, `@software`, `@book`, `@article`) som skabelon — brug dem som forlæg, ikke som rigtige kilder (undtagen `samsik-forberedt-paa-kriser`, `agents365-drawio-skill` og `schwaber-scrum-guide-2016`, som er reelle).

**Slides og Brightspace-links er ikke kilder.** Vejleder har afgjort det på mødet 6/10 (referat 10.4): rapport og bilag henviser kun til originale kilder, dvs. litteratur og dokumentation.

- Bygger en pointe på et slide, så find originalen: pensumbogen, standarden (fx en RFC) eller leverandørens dokumentation. HTTP citeres fx som specifikationen for HTTP, ikke som slidet om HTTP.
- Bøger citeres med kapitel og side: `\cite[ch.~8, p.~245]{goldman-maui-in-action}`. Dokumentation citeres som `@online`, se ovenfor.
- Almen softwareviden kræver ingen reference.
- Kan originalen ikke findes, så sig det i chatten. Opfind ikke en kilde, og fald ikke tilbage på slidet.
- Opret ingen `@misc`-poster med `howpublished = {Lecture slides, ...}`. De gamle er fjernet fra `references.bib` (PMU-81).
- En sti i `context/` er aldrig en kilde. `context/` bruges til at finde ud af, hvad kurset siger, ikke til at citere det.

Brug af AI-værktøjer citeres ikke i `references.bib` — det dækkes af AI-deklarationen, se nedenfor.

## Figurer

Dataplots er undtaget fra draw.io-reglen: de laves med `pgfplots` og læser data fra en CSV-fil i `assets/data/`. Se burn-up-figuren i `report/chapters/02-method.tex`.

Indsæt draw.io-diagrammer med alle tre argumenter:

```latex
\drawiofig{<navn>}{Caption text}{fig:my-label}
```

Kun kilden `assets/drawio/<navn>.drawio` committes. Den genererede `assets/drawio/<navn>.pdf` er et build-artefakt — `latexmk` genskaber den automatisk og den er gitignored.

Agenter tegner og retter diagrammer med skill'en `drawio-skill` (`.claude/skills/` for Claude Code, `.agents/skills/` for Antigravity):

1. `python3 <skill-dir>/scripts/validate.py assets/drawio/<navn>.drawio` skal give 0 fejl før eksport.
2. Udkast-PNG til visuelt tjek: `drawio -x -f png --width 2000 -o build/drawio-preview/<navn>.png assets/drawio/<navn>.drawio`.
3. Endelig PDF: `drawio -x -f pdf --crop -o assets/drawio/<navn>.pdf assets/drawio/<navn>.drawio` — samme kommando som `latexmkrc.example`.

**draw.io fra snap (Linux)** må ikke skrive til `/tmp` og fejler med `Error writing to file`. Eksportér derfor under `build/`, aldrig til `/tmp`. Følg heller ikke skill'ens råd om `export HOME=/tmp` — det bryder snap-udgaven.

## Build

- `latexmk` køres fra `docs/`, ikke fra repo-roden. Det er dér `main.tex` og `latexmkrc` ligger.
- `latexmkrc` er lokal og **må ikke committes** — den har maskinspecifikke stier (fx draw.io-binærens placering). Hver bruger kopierer `latexmkrc.example`.
- `build/` er gitignored og kan altid slettes; alt i den genskabes.
- **Aflevering:** `bash docs/scripts/hand-in.sh` (eller `make hand-in`) bygger rapporten og alle bilag og samler dem i `build/hand-in/` med bilagsnummeret i filnavnet, fx `appendices/technical/01-specifications/1.1-project-thesis.pdf`. Kildekoden pakkes som `build/hand-in/PrepMeUp-source.zip` med `git archive` fra HEAD, så kun committede filer kommer med. `context/`, `.claude/`, `.agents/`, `AGENTS.md`/`CLAUDE.md`, `.mcp.json` og `tasks/` er udeladt. `INDEX.txt` lister alle filer, og `build/PrepMeUp-hand-in.zip` er klar til upload, hvis `zip` findes. Skabelonerne 9.1 og 10.1 springes over. Kræver en lokal `latexmkrc`. På Windows med msys64-`make` fejler MiKTeX's `latexmk`; kør scriptet direkte i Git Bash.
- Bilag er standalone-dokumenter og kompilerer hver for sig: `latexmk -r ../../../latexmkrc -pdf -outdir=build <fil>.tex` i bilagets egen mappe. `-r` indlæser `docs/latexmkrc`, så draw.io-reglen kører, og et ændret diagram eksporteres i samme build. Uden `-r` bruger bilaget den PDF, der i forvejen ligger i `assets/drawio/`. Alle bilag ligger tre mapper under `docs/`. VS Code's recipe i `.vscode/settings.json` sender samme `-r` med og kræver derfor en lokal `docs/latexmkrc`. `-outdir=build` er obligatorisk: `latexmkrc` læses kun fra `docs/`, og uden flaget lægges `.aux`/`.bbl` ved siden af `.tex`-filen, hvorefter VS Code's build kører `bibtex` i stedet for `biber` og fejler.

## Længde

Rapportens brødtekst fra `report/chapters/01-introduction.tex` til og med `09-conclusion.tex` må maks fylde **72.000 tegn med mellemrum**. Bilag, figurer og tabeller tæller ikke med. Tæl med `python3 docs/scripts/count-characters.py` eller `/report-check`, ikke med `texcount -char` alene, som udelader mellemrum.

Tallene i rapporten skrives ikke i hånden. `count-characters.py --write` skriver tegnantallet til `assets/data/character-count.csv`, og `latexmkrc.example` kører det før hvert build. `make test-counts` (`docs/scripts/count-tests.py`) tæller testene med `dotnet test --list-tests` og en kørsel af Vitest (`vitest list` tæller en `it.each` som én test) og skriver `assets/data/test-counts.csv`. Rapporten læser dem med `\DocNbrCharacters` og `\testcount{<nøgle>}`. Begge CSV-filer committes, så Overleaf bygger uden Python.

## AI-deklaration

Bilag 8.3 er AU's officielle skema, `appendices/process/08-team/03-ai-declaration-au-form.docx`. Det udfyldes **i hånden** i Word før aflevering og **skal** med som bilag, når AI er brugt i projektet. Claude skriver det ikke. Der er ingen `.tex`-version.

Eksportér skemaet til `appendices/process/08-team/03-ai-declaration-au-form.pdf` og commit den. `hand-in.sh` kopierer PDF'en til `build/hand-in/` som bilag 8.3 og melder en fejl, hvis den mangler. Eksportér igen, hver gang `.docx`-filen ændres.
