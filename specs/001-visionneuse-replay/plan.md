# Implementation Plan: Visionneuse de trajet carte + HUD

**Branch**: `001-visionneuse-replay-plan` | **Date**: 2026-12-26 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/001-visionneuse-replay/spec.md`

## Summary

Un exporteur console .NET 10 lit la zone, la trace GPS et, en option, l'accéléromètre, appelle les
types publics du moteur figé `engine/GmlEdge.Core` (`ZoneReader`, `Zone`, `ZoneMonitor`,
`GpsTraceReader`, `AccelerometerReader`, `BrakingDetector`) et écrit `replay.json`. Une page statique
(HTML, modules JavaScript, CSS, Leaflet copié) rejoue ce fichier : carte OpenStreetMap, marqueur qui
glisse, HUD au thème nuit, journal, pilotage au clavier.

La recherche montre que le moteur ne fournit ni niveau d'alerte, ni vitesse, ni lien entre freinage et
point GPS, et qu'une page en `file://` ne peut pas charger le fichier ni les tuiles de façon fiable.
Décisions de Nicolas (`docs/decisions-en-attente.md`, 2026-12-26) : niveau d'alerte par deux suivis du
moteur à 2 000 m et 500 m (D1 = B) ; vitesse lue dans la trace, sinon « — km/h » (D2 = A) ; freinage
rattaché au point le plus proche dans le temps si la trace a des dates-heures complètes (D3 = A) ;
page servie sur `http://localhost:8080` (D4 = A) ; zone à un seul polygone, sans choix du plus grand
morceau (D5 = A) ; vitesse en m/s dans la trace, convertie en km/h, trace Lille produite par
`scripts/convertir-sensorlogger.cs` (D6 = A).

## Technical Context

**Language/Version**: C# sur .NET 10 (LTS, support à long terme) pour l'exporteur ; HTML, CSS et
JavaScript (modules ES, sans étape de construction) pour la page

**Primary Dependencies**: `engine/GmlEdge.Core` (référence de projet, tag `v1.0-remise`) ;
Leaflet 1.9.4 copié dans `viewer/vendor/leaflet/` ; bibliothèque standard .NET seulement
(`System.Text.Json`, `HttpListener`)

**Storage**: fichiers (`data/`, `data-perso/`, `viewer/replay.json`)

**Testing**: xUnit 2.9.3 (`dotnet test`), comme le POC ; `node --test` pour la logique de la page,
sans paquet npm

**Target Platform**: exporteur sous Linux (conteneur, CI) et Windows ; page dans un navigateur récent
sur écran 1920 × 1080

**Project Type**: outil en ligne de commande + page web statique

**Performance Goals**: zone MEL (2 832 sommets) × quelques milliers de points exportés en moins de
5 s ; rejeu fluide (rafraîchissement du marqueur à chaque image) ; x20 sur un trajet d'une heure en
3 minutes au plus (SC-006)

**Constraints**: aucune règle métier hors moteur (principe II) ; `engine/` jamais modifié
(principe III) ; aucune trace personnelle versionnée, `viewer/replay.json` ignoré par Git
(principe IV) ; pas de CDN ; coin bas droit vide ; aucune animation dans le HUD ; une demi-journée de
travail (principe XI)

**Scale/Scope**: 1 projet exporteur, 1 projet de tests, 1 page (environ 4 fichiers JavaScript et
2 fichiers CSS), 2 jeux de données

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principe | Vérification | Avant | Après conception |
|----------|--------------|-------|------------------|
| I. Auteur humain | D1 à D6 tranchés par Nicolas | ✅ | ✅ |
| II. La visionneuse affiche | État, événement, distance, freinage viennent du moteur ; le niveau d'alerte vient de deux appels au moteur, chacun avec sa distance d'approche (paramètres) ; la vitesse vient de la trace ; la page n'affiche que `replay.json` | ✅ | ✅ |
| III. Moteur figé | Référence de projet vers `engine/GmlEdge.Core`, aucun fichier ajouté dans ce dossier ; somme de contrôle en CI | ✅ | ✅ |
| IV. Données | Données Lyon et MEL versionnées ; `data-perso/` ignoré ; `viewer/replay.json` ajouté au `.gitignore` (il peut contenir une trace personnelle) | ✅ | ✅ |
| V. Zéro plantage | Messages de l'exporteur et de la page pour chaque cas ; écriture par fichier temporaire ; tests pour chaque cas d'erreur, côté exporteur et côté page | ✅ | ✅ |
| VI. Tests d'abord | Tests xUnit écrits avant le code ; référence Lyon : point 3 `APPROACH` à 451 m (mesuré), point 4 `IN` | ✅ | ✅ |
| VII. Clavier, sans clic | Espace, 1, 2, 3, R ; coin bas droit vide ; une commande qui écrit `replay.json` et sert la page sur `http://localhost:8080` ; README pour une machine propre | ✅ | ✅ |
| VIII. Simplicité | Pas de framework, pas de npm ; Leaflet seule dépendance (V2 et V3 demandées par la description de la spec, à valider à la relecture) ; xUnit pour les tests | ✅ | ✅ |
| IX. Une PR par lot | Plan sur `001-visionneuse-replay-plan` ; réalisation en lots séparés | ✅ | ✅ |
| X. Traçabilité de l'IA | Entrée du journal des prompts dans la même PR | ✅ | ✅ |
| XI. Demi-journée | Pas de lecture multi-polygones (D5 = A), pas de tests navigateur | ✅ | ✅ |
| XII. Charte et HUD | Variables `:root` de la charte seulement, Segoe UI, logo en bas à gauche ; thème nuit du HUD ; aucune animation | ✅ | ✅ |

**Résultat** : passe, avant et après conception. D6 convertit seulement une unité (m/s → km/h), sans
décision métier.

## Project Structure

### Documentation (this feature)

```text
specs/001-visionneuse-replay/
├── plan.md              # Ce fichier
├── research.md          # Phase 0
├── data-model.md        # Phase 1
├── quickstart.md        # Phase 1
├── contracts/
│   ├── replay-format.md # Fichier replay.json, version 1
│   ├── exporter-cli.md  # Ligne de commande de l'exporteur
│   └── viewer-ui.md     # Clavier, disposition, HUD, messages
└── tasks.md             # Phase 2 (/speckit-tasks), pas encore créé
```

### Source Code (repository root)

```text
GmlEdge.Replay.slnx                  # Solution : exporteur, tests, moteur
engine/GmlEdge.Core/                 # Moteur figé (jamais modifié)
src/GmlEdge.Replay/
├── GmlEdge.Replay.csproj            # Référence engine/GmlEdge.Core
├── Program.cs
├── CommandLine.cs                   # Options et code de sortie 2
├── ReplayBuilder.cs                 # Appels au moteur → modèle de rejeu
├── ReplayModel.cs                   # Types du fichier replay.json
├── ReplayWriter.cs                  # Écriture par fichier temporaire
├── TraceTime.cs                     # « HH:mm:ss » ou ISO 8601 → secondes
├── BrakingPlacement.cs              # Freinage → point le plus proche dans le temps (D3)
└── LocalServer.cs                   # Sert viewer/ et assets/charte/ sur localhost:8080 (D4)
tests/GmlEdge.Replay.Tests/
├── GmlEdge.Replay.Tests.csproj      # xUnit ; copie data/ et tests/data/
├── LyonReferenceTests.cs
├── LilleZoneTests.cs
├── InputErrorTests.cs
├── ReplayFormatTests.cs
└── data/                            # Fichiers invalides des cas d'erreur
viewer/
├── index.html
├── css/page.css                     # Variables :root de la charte
├── css/hud.css                      # Thème nuit, sans transition
├── js/replay-model.js               # Logique pure : validation, rendu attendu, horloge, touches
├── js/app.js                        # DOM et Leaflet
├── vendor/leaflet/                  # Leaflet 1.9.4 + LICENSE
└── tests/replay-model.test.mjs      # node --test
.github/workflows/ci.yml             # + job dotnet test et node --test
scripts/convertir-sensorlogger.cs    # Copie de convertir.cs (Nicolas) + champ speed
README.md                            # Lancement, données, conversion Sensor Logger, seuils
.devcontainer/devcontainer.json      # + port 8080 dans forwardPorts
.gitignore                           # + viewer/replay.json
```

**Structure Decision** : un seul projet exporteur et un seul projet de tests, à côté du moteur figé ;
la page est un dossier statique servi tel quel ; sa logique testable est isolée dans
`viewer/js/replay-model.js` pour la tester sans navigateur. Le logo est lu depuis
`assets/charte/logo-gml.svg` (servi sous `/assets/charte/`), sans copie.

## Complexity Tracking

Aucune violation à justifier à ce stade.
