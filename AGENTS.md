# PrepMeUp

Beredskabsabonnement. En kunde opretter en konto og tilmelder sig med en første ordre, hvor kunden vælger antal pakker af standard-pakketyperne for voksne og børn (Beredskabsstyrelsens retningslinjer for en normal kost).
Når administratoren markerer en ordre som sendt, får ordren en udløbsdato ét år efter. 14 dage før udløb opretter systemet automatisk næste ordre med samme pakketyper og antal, og administratoren ser de planlagte ordrer i admin-panelet.
Leverandøren er ikke en rigtig integration, og betaling og notifikationer er ikke en del af version 1.0 (kravspecifikationen, bilag 1.2).
SW4PRJ4, 4. semester softwareteknologi, gruppe 3.

## Stak

| Område | Valg |
|---|---|
| Kunde-app | Expo (TypeScript, Expo Router). Mindst Android, måske web |
| Admin-panel | React + Vite (TypeScript, React Router) |
| Backend | ASP.NET Core Web API, .NET 10, EF Core |
| Database | SQL i Docker |
| Migrations | EF Core Migrations (code-first) i `PrepMeUp.Infrastructure`. Skemaet ændres kun via `dotnet ef migrations add`, aldrig i hånden. Deploy kører dem som migration bundle |
| Test | NUnit + NSubstitute (backend), Vitest (klienter) |
| CI | GitHub Actions: grøn build + test før merge (`.github/workflows/ci.yml`) |
| Drift | Coolify på egen server. Én `Dockerfile` pr. service, samlet i `docker-compose.yml` |
| Auth | Trin 2: Keycloak som ekstern authority, selvhostet i samme compose |

## Sprog

- Chat, planer og eksamination: dansk.
- Kode, identifiers, kommentarer og commits: engelsk.
- Agenter skriver ikke kommentarer i kildekoden. Begrundelsen hører i commit-beskeden, PR-teksten eller chatten. Kommentarer skrevet af gruppen står urørt.
- Alt brugeren ser i appen: engelsk. Labels, knapper, validerings- og API-fejlbeskeder. Ingen i18n.
- Rapport og bilag i `docs/`: engelsk. **Undtagelse:** dagsordener (`docs/appendices/process/09-meeting-invitations`) og mødereferater (`docs/appendices/process/10-meeting-minutes`) skrives på dansk.

## Kilder (obligatorisk)

- Slå op i [context/INDEX.md](context/INDEX.md) **før** du læser kursusmateriale. Læs kun de filer, der matcher emnet. Læs aldrig `context/` igennem i blinde.
- Hvert svar, der foreslår eller skriver kode, slutter med sektionen **Kilder** med markdown-links til de `context/`-filer og linjer, mønsteret stammer fra. Henvis også til `docs/standalone/architecture-pitch.tex`, når en lagregel er grundlaget.
- Ingen kildehenvisninger som kommentarer i kildekoden. Kilder står i chatten, aldrig i koden.
- `context/`-stier og linjenumre bruges kun i chatten. I `docs/` citeres kun originale kilder (litteratur og dokumentation) med `\cite`, aldrig slides eller Brightspace-links — se Referencer i `docs/AGENTS.md`. `context/` er en lokal konvertering, som censor ikke har.
- Findes mønsteret ikke i kursusmaterialet, skriv: `⚠ Ikke i kursusmaterialet: <begrundelse>`. Det gælder bl.a. Coolify, TanStack Query, klientgenerering til TypeScript og Keycloak-integration.

## Link-format

Altid `[sti:linjer](sti#Lstart-Lslut)` — linkteksten er selv den relative sti med linjenumre:
`[src/PrepMeUp.Application/HouseholdService.cs:42-51](src/PrepMeUp.Application/HouseholdService.cs#L42-L51)`

VS Code-udvidelsen bruger linkmålet, åbner filen og markerer intervallet. VS Code's integrerede terminal genkender `sti:linje` i den viste linktekst og åbner på linjen med Ctrl+klik. Én skrivemåde dækker begge.

## Diagrammer

- Diagrammer der skal i rapporten eller bilagene laves i draw.io. Kilden er en `.drawio`-fil i `docs/assets/drawio/`, og den committes — PDF'en genereres af `latexmk` og er et build-artefakt.
- Indsæt med `\drawiofig{filnavn}{caption}{fig:label}`. Ingen `\includegraphics` direkte mod en genereret PDF.
- Agenter bruger `drawio-skill` til at skrive og validere XML'en. Skriv ikke draw.io-XML i hånden uden validering.
- Mermaid og PlantUML er til skitser i chat og i `.plans/` — aldrig til noget der ender i `docs/`. Ét format i rapporten.
- **Undtagelse: dataplots** (fx burn-up) laves med `pgfplots` direkte i LaTeX og læser data fra en CSV-fil i `docs/assets/data/`. Tallene skrives kun i CSV-filen; tabeller og plots genereres fra den.

## Lagregler

Fra `docs/standalone/architecture-pitch.tex`, slide 5.

| modul | må | må ikke |
|---|---|---|
| `Api` | route, validere, mappe contract mod domæne, statuskoder, autorisation | forretningsregler; kende `DbContext` |
| `Application` | orkestrere use cases, definere repository-interfaces, transaktionsgrænser | kende HTTP, `ControllerBase`, EF-typer, SQL |
| `Domain` | entiteter, invarianter, pakkeindhold, udløb, næste ordre | referere til noget andet projekt overhovedet |
| `Infrastructure` | EF-konfiguration, queries, migrations | træffe beslutninger — den henter og gemmer |
| `clients/apps` | kalde API'et via `api-client`, holde UI-state | duplikere forretningsregler; gå uden om klientpakken |

## Modulafhængigheder

Slide 6. Pilen peger mod det, der refereres.

- `Api` → `Application` → `Domain`.
- `Infrastructure` implementerer `Application`s interfaces og mapper `Domain`-entiteter.
- `Domain` refererer ingenting. Derfor kan forretningsreglerne testes uden database, HTTP eller browser.
- `Api` kender kun `Infrastructure` i composition root (`Program.cs`, DI-registrering). Ingen andre steder.
- `Tests.Unit` → `Application`. `Tests.Integration` → `Api` (`WebApplicationFactory`).

## Repo-struktur

```
src/PrepMeUp.Domain/           entiteter, invarianter — ingen referencer
src/PrepMeUp.Application/      use cases, repository-interfaces
src/PrepMeUp.Infrastructure/   DbContext, EF-repositories, migrations
src/PrepMeUp.Api/              controllers, contracts, middleware, BackgroundService
clients/apps/mobile/           Expo — kunde-app
clients/apps/admin/            React + Vite — admin-panel
clients/packages/api-client/   genereret fra OpenAPI — redigeres aldrig i hånden
tests/PrepMeUp.Tests.Unit/
tests/PrepMeUp.Tests.Integration/
docs/                          rapport og bilag (LaTeX)
context/                       kursusmateriale + INDEX.md
.plans/                        planer fra /plan
```

## Kommandoer

`Makefile` i roden samler kommandoerne nedenfor. `make help` lister målene: `up`/`down`, `admin`, `mobile`, `android` (headless emulator + `adb reverse` for 5001, 8082 og 8081), `check` (samme trin som CI), `api-client`, `report`, `hand-in` (rapport og alle bilag samlet i `docs/build/hand-in/`), `clean` (kun gitignorerede build-mapper, aldrig `.env`) og `db-reset`.

| Kommando | Hvad |
|---|---|
| `dotnet build` | bygger hele solution |
| `dotnet test` | kører unit- og integrationstests |
| `docker compose up` | api + db lokalt; db eksponeres ikke til host. Kræver `MSSQL_SA_PASSWORD` i miljøet eller `.env` |
| `npm install` | **køres fra `clients/`** — ét workspace for begge apps og `api-client` |
| `npm test` / `npm run typecheck` | Vitest og `tsc` på tværs af alle klient-workspaces |
| `npm run generate:api-client` | genererer `api-client` fra API'ets OpenAPI-dokument (NSwag) |
| `latexmk` | **køres fra `docs/`**, ikke fra roden |

## Git

GitHub Flow. `main` er den eneste langlivede branch og altid deploybar — Coolify deployer den. Fremgangsmåde trin for trin: `.claude/skills/git-workflow/SKILL.md`.

- **Commit aldrig direkte på `main`.** Står du på `main`, så opret en branch først.
- **Branch:** `<type>/<slug>` fra en frisk `main`. Slug i små bogstaver med bindestreger, Kaneo-nummer først når der er et kort: `feat/pmu-12-household-profile`. Kortlivet — dage, ikke uger.
- **Typer** (samme for branch og commit): `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, `revert`.
- **Commits:** Conventional Commits på engelsk, imperativ, header maks. 72 tegn: `feat(api): add household profile endpoint`. Scope er valgfrit.
- **Hold branchen ajour** med `git merge origin/main`. Ingen rebase af pushede branches, ingen force push.
- **Merge:** pull request mod `main`, grøn CI og ét review. **Squash merge** — PR-titlen bliver commit-beskeden på `main` og skal derfor selv være en Conventional Commits-header. Branchen slettes efter merge.
- **Releases:** annoteret tag på `main` ved sprint-afslutning eller aflevering (`v0.1.0`). Ingen release-branches.

Reglerne står ét sted: `.githooks/check-conventions.sh`. Den bruges af `commit-msg`- og `pre-push`-hooks lokalt og af `.github/workflows/conventions.yml` på hver PR. `npm install` i `clients/` aktiverer hooks; ellers `git config core.hooksPath .githooks` én gang pr. klon.

## Kaneo

Claude må læse, kommentere og oprette opgaver og labels, sætte labels og relationer, og sætte forfaldsdato til sprintens sidste dag og startdato til sprintens første dag. Et spillover-kort beholder startdatoen fra den sprint, det startede i, og får den nye sprints sidste dag som forfaldsdato. Claude må også flytte kort mellem Backlog-visningen og kolonnerne på boardet med `move_task` og `update_task_status`, når et gruppemedlem beder om det. Startdatoer sættes med `update_task`, som kræver godkendelse ved hvert kald, fordi det samme kald også kan ændre status, titel og beskrivelse. Claude må fjerne labels med `detach_label_from_task`, fx sprint-labels fra kort i Backlog-visningen. Nye kort oprettes med `status: "planned"`, så de lander i Backlog-visningen og ikke på boardet, og skrives på dansk.

Hvilke kort der flyttes, og hvornår, er stadig gruppens beslutning og et bedømt læringsmål — Claude flytter kun på besked og aldrig på eget initiativ. Tildeling og sletning gør Claude ikke. Claude estimerer og sætter selv point-labelen, når et gruppemedlem beder om det; gruppen retter den, hvis den er uenig. Blokeringen håndhæves af deny-listen i `.claude/settings.json`.

### Sprints

To uger, onsdag til tirsdag. Undtagelse: sprint 2 er en mini-sprint på én uge, så den slutter med en demo, sprint 3 er tre uger på grund af efterårsferien (uge 42), sprint 4 er én uge, og sprint 7 er de sidste dage op til afleveringen. Sprint review, retrospective og planning holdes samme dag.

| Sprint | Periode |
|---|---|
| 1 | 16/9 – 29/9 |
| 2 | 30/9 – 6/10 |
| 3 | 7/10 – 27/10 |
| 4 | 28/10 – 3/11 |
| 5 | 4/11 – 17/11 |
| 6 | 18/11 – 1/12 |
| 7 | 2/12 – 11/12 |

Aflevering fredag 11/12 kl. 13.00. Sprint 7 slutter med afleveringen og har ingen sprint review. Done for sprint 7 tælles ved afleveringen.

- **Backlog-visningen** (`planned`) er Product Backlog. **Boardet** er Sprint Backlog. Der oprettes ikke en kolonne ved navn Backlog.
- Et kort flyttes fra Backlog til `To Do` ved sprint planning og kun når det er **ready**: beskrivelse med `Krav: FR-xx` som første linje (eller ingen FR ved `Teknisk`/`Rapport`), definition of done, point-label, epic-label og en ejer.
- Kort i Backlog-visningen har ingen sprint-label. Labelen sættes, når kortet trækkes ind ved sprint planning.
- Et kort der ikke bliver færdigt, beholder sin sprint-label og får den næste oveni. To sprint-labels = spillover.

### Labels

| Type | Labels | Farve |
|---|---|---|
| Point | `0 pt`, `½ pt`, `1 pt`, `2 pt`, `3 pt`, `5 pt`, `8 pt`, `13 pt`, `20 pt`, `40 pt`, `? pt` | grøn 0–2, gul 3–5, rød 8+, grå `?` |
| Sprint | `Sprint 1` … `Sprint 7` | blå |
| Epic | `Account`, `Household`, `Subscription`, `Notifications`, `Catalogue`, `Dispatch` — korte navne for epics i kravspecifikationen. `Household` er epic Order contents (navnet er fra før kravspec 1.4) | teal |
| Ikke-krav | `Teknisk`, `Rapport` | grå |
| Undergruppe | `Gruppe 1`, `Gruppe 2`, `Alle`. Fra sprint 3 har hver arbejdsgruppe sin egen label (fx `Gruppe MAM`, `Gruppe AII`, `Gruppe OF`), og i sprint 5–6 hedder holdene `Hold 1`–`Hold 4` og `Hold Malejandro` | lilla, gul, mørkegrå |

Velocity: ved sprint planning noteres summen af point i `To Do` (committed), ved sprint review summen i `Done` (done). Tallene skrives i `docs/assets/data/sprint-velocity.csv` (kolonnerne `committed`, `done`, `spillover` og `scope` = samlede point på alle kort, der har været med i en sprint til og med denne, uanset kolonne. Kort i Backlog-visningen uden sprint-label tæller ikke med). Tabellen i bilag 7.2 og burn-up-figuren i kap. 2 genereres fra filen.

## Secrets

Kun fra miljøvariabler. Aldrig i repoet, aldrig i en fil agenten kan læse, aldrig i konteksten.

## Definition of done

`dotnet build` og `dotnet test` er grønne. Ændringen er merget til `main` via en PR med grøn CI. Den, der committer, kan forklare ændringen — også til eksamen. Kaneo-opgaven er linket i PR'en. Kilder er angivet i svaret.
