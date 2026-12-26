---

description: "Liste des tâches de la visionneuse de trajet carte + HUD"
---

# Tasks: Visionneuse de trajet carte + HUD

**Input**: [Documents de conception](./) — plan.md, spec.md, research.md, data-model.md, contracts/,
quickstart.md ; décisions D1 à D6 dans `docs/decisions-en-attente.md`.

**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/

**Tests**: demandés. La constitution (principe VI) et FR-007 imposent des tests écrits avant le code
pour l'exporteur ; le principe V impose un test par cas d'erreur, côté exporteur et côté page. Chaque
test doit échouer avant l'écriture du code qu'il vérifie.

**Organization**: tâches groupées par user story ; chaque story se teste seule.

**Règles transverses** : ne jamais modifier `engine/` (principe III ; `scripts/engine-checksum.sh
--check` doit rester OK) ; aucune règle métier hors moteur (principe II) ; messages et documentation en
français, code et commits en anglais.

## Format: `[ID] [P?] [Story] Description`

- **[P]** : parallélisable (fichiers différents, aucune dépendance sur une tâche non terminée)
- **[Story]** : user story concernée (US1 à US4)

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: projets, dépendance Leaflet, CI, réglages du dépôt

- [X] T001 Créer `src/GmlEdge.Replay/GmlEdge.Replay.csproj` (console .NET 10, `ProjectReference` vers `engine/GmlEdge.Core/GmlEdge.Core.csproj`, aucun paquet NuGet) et `GmlEdge.Replay.slnx` à la racine (exporteur, tests, moteur), selon plan.md § Project Structure
- [X] T002 Créer `tests/GmlEdge.Replay.Tests/GmlEdge.Replay.Tests.csproj` (xUnit 2.9.3, Microsoft.NET.Test.Sdk 17.14.1, xunit.runner.visualstudio 3.1.4, `<Using Include="Xunit" />`, références vers l'exporteur et le moteur, copie de `data/**` et de `tests/GmlEdge.Replay.Tests/data/**` dans le dossier de sortie), comme le projet de tests du POC (research.md R6)
- [X] T003 [P] Ajouter `viewer/replay.json` à `.gitignore` (il peut contenir une trace personnelle, principe IV)
- [X] T004 [P] Ajouter le port 8080 (libellé « Visionneuse ») à `forwardPorts` et `portsAttributes` dans `.devcontainer/devcontainer.json` (D4)
- [X] T005 [P] Copier Leaflet 1.9.4 (`leaflet.js`, `leaflet.css`, `images/`) et son fichier `LICENSE` (BSD-2) dans `viewer/vendor/leaflet/`, depuis l'archive officielle de la version 1.9.4 ; noter la source et la version dans `viewer/vendor/leaflet/VERSION.md`
- [X] T006 [P] Ajouter à `.github/workflows/ci.yml` un job `tests` : `actions/setup-dotnet` (10.0.x), `dotnet test GmlEdge.Replay.slnx`, `actions/setup-node` (LTS), `node --test viewer/tests/` ; passer `actions/checkout` en v5 dans tous les jobs

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: modèle du fichier de rejeu, écriture sûre, lecture des heures, ligne de commande, squelette de la page

**⚠️ CRITICAL**: aucune user story ne commence avant la fin de cette phase

- [X] T007 [P] Écrire les tests de `TraceTime` dans `tests/GmlEdge.Replay.Tests/TraceTimeTests.cs` : « HH:mm:ss » et date-heure ISO 8601 → secondes depuis le premier point ; heure absente, illisible ou qui recule → erreur qui nomme le rang du point ; détection « toutes les heures ont une date » (pour D3) — data-model.md § Trace GPS.`timestamp`, § Point de rejeu.`t`
- [X] T008 [P] Écrire les tests de `ReplayWriter` dans `tests/GmlEdge.Replay.Tests/ReplayWriterTests.cs` : écriture dans un fichier temporaire du même dossier puis renommage ; fichier existant inchangé si l'écriture échoue ; JSON indenté, UTF-8, fins de ligne `\n` (research.md R7, contracts/replay-format.md)
- [X] T009 [P] Écrire les tests de `CommandLine` dans `tests/GmlEdge.Replay.Tests/CommandLineTests.cs` : options et défauts de contracts/exporter-cli.md ; option inconnue, `--zone` ou `--gps` absent, valeur hors limites, `--level2-distance-m` ≥ `--level1-distance-m` → erreur de ligne de commande (code 2)
- [X] T010 [P] Créer les types du fichier de rejeu dans `src/GmlEdge.Replay/ReplayModel.cs`, avec les noms JSON exacts de contracts/replay-format.md : data-model.md § Fichier de rejeu.`formatVersion`, `engine`, `parameters`, `zone`, `points`, `brakings`, `summary` ; § Zone (dans le fichier de rejeu).`name`, `vertices`, `closedAutomatically` ; § Point de rejeu.`rank`, `id`, `time`, `t`, `lat`, `lon`, `speedKmh`, `zfeState`, `zoneEvent`, `distanceToEdgeMeters`, `alertLevel`, `harshBraking` ; § Freinage violent.`timestamp`, `accelerationYMps2`, `pointRank` ; § Résumé.`pointCount`, `durationSeconds`, `pointsByState`, `harshBrakingCount`, `accelerometer`, `unplacedBrakingCount`
- [X] T011 Implémenter `src/GmlEdge.Replay/TraceTime.cs` (data-model.md § Trace GPS.`timestamp` → § Point de rejeu.`t`) pour faire passer T007
- [X] T012 Implémenter `src/GmlEdge.Replay/ReplayWriter.cs` (sérialisation `System.Text.Json` de `ReplayModel`, fichier temporaire puis `File.Move` avec remplacement) pour faire passer T008
- [X] T013 Implémenter `src/GmlEdge.Replay/CommandLine.cs` pour faire passer T009
- [X] T014 [P] Créer `viewer/js/replay-model.js` (module ES sans dépendance ni accès au DOM, exporte des fonctions pures) et `viewer/tests/replay-model.test.mjs` (`node:test`, `node:assert`) avec un premier test qui importe le module

**Checkpoint**: modèle, écriture, heures et ligne de commande testés ; la page a un module testable

---

## Phase 3: User Story 1 - Rejouer le scénario Lyon de l'énoncé (Priority: P1) 🎯 MVP

**Goal**: une commande produit `replay.json` à partir des données Lyon, sert la page sur `http://localhost:8080` ; le camion avance, le HUD passe de vert à orange (point 3) puis rouge (point 4), le journal note chaque changement

**Independent Test**: quickstart.md § 2 ; tests T015, T016, T019 à T021 au vert

### Tests for User Story 1 ⚠️

> Écrits d'abord ; ils doivent échouer avant l'implémentation

- [X] T015 [P] [US1] Écrire le test de référence Lyon dans `tests/GmlEdge.Replay.Tests/LyonReferenceTests.cs` à partir de `data/lyon/` : points 1 et 2 `OUT`, niveau 0 ; point 3 `APPROACH`, `APPROACH`, distance entre 405 et 495 m, niveau 2 ; point 4 `IN`, `ENTRY`, niveau 3 ; point 5 `IN`, niveau 3 ; `speedKmh` `null` partout ; un freinage, −3,45 m/s², `pointRank` `null` ; `summary` : 5 points, 40 s, OUT 2 / APPROACH 1 / IN 2, accéléromètre `present`, `unplacedBrakingCount` 1 ; `parameters` : 2 000 m et 500 m — data-model.md § Point de rejeu.`zfeState`/`zoneEvent`/`distanceToEdgeMeters`/`alertLevel`/`speedKmh`, § Freinage violent.`pointRank`, § Résumé (SC-002)
- [X] T016 [P] [US1] Écrire les tests de format dans `tests/GmlEdge.Replay.Tests/ReplayFormatTests.cs` : `formatVersion` 1 ; `engine.tag` et `engine.commit` lus dans `engine/VERSION.md` ; `zone.vertices` en `[lat, lon]` ; `t` du premier point = 0 et croissant ; champs et valeurs autorisées de contracts/replay-format.md § Règles — data-model.md § Fichier de rejeu.`formatVersion`/`engine`, § Point de rejeu.`t`
- [X] T017 [P] [US1] Écrire les tests de `BrakingPlacement` dans `tests/GmlEdge.Replay.Tests/BrakingPlacementTests.cs` : trace sans date → `pointRank` `null` ; trace ISO 8601 → point le plus proche dans le temps ; freinage avant le premier ou après le dernier point → `null` ; `harshBraking` vrai seulement sur le point rattaché — data-model.md § Freinage violent.`pointRank`, § Point de rejeu.`harshBraking` (D3, FR-003c)
- [X] T018 [P] [US1] Écrire les tests de `LocalServer` dans `tests/GmlEdge.Replay.Tests/LocalServerTests.cs` : `/` → `viewer/index.html` ; `/replay.json` → fichier écrit ; `/assets/charte/logo-gml.svg` servi ; chemin hors de `viewer/` et `assets/charte/` (`/../engine/…`, chemin encodé) → 404 ; types MIME de `.html`, `.js`, `.css`, `.svg`, `.json`, `.png` (research.md R5, D4)
- [X] T019 [P] [US1] Ajouter à `viewer/tests/replay-model.test.mjs` les tests du rendu HUD : `formatDistance` (451 → « 450 m », 995 → « 1,0 km », 2 000 → « 2,0 km ») ; `hudView(point)` pour les niveaux 0 à 3 (texte et couleur du badge, contenu de la zone centrale, sous-titre du niveau 3) ; `formatSpeed` (`null` → « — km/h ») ; `formatTime` (« 08:00:20 » inchangé, « 2026-12-26T12:53:20+01:00 » → « 12:53:20 ») ; aucune chaîne « Sortez » ; aucune valeur de score dans `hudView`, seulement la mention fixe « Score du trajet : à l'arrêt » (SC-008) — data-model.md § Rendu du HUD, § Point de rejeu.`alertLevel`/`distanceToEdgeMeters`/`speedKmh` (FR-010, FR-010b, SC-008)
- [X] T020 [P] [US1] Ajouter à `viewer/tests/replay-model.test.mjs` les tests de l'horloge : `reachedIndex(points, clock)` (dernier point avec `t` ≤ `clock`) ; `markerPosition` interpolée en ligne droite entre le point atteint et le suivant ; valeurs du HUD toujours celles du point atteint ; fin du trajet → pause au dernier point — data-model.md § État de la page.`clock`/`reachedIndex`/`markerPosition` (FR-009)
- [X] T021 [P] [US1] Ajouter à `viewer/tests/replay-model.test.mjs` les tests du journal : une ligne à l'heure `time` à chaque changement de `zfeState`, de `alertLevel`, à chaque freinage ; ligne de résumé en fin de trajet — data-model.md § État de la page.`journal` (FR-013)

### Implementation for User Story 1

- [X] T022 [US1] Implémenter `src/GmlEdge.Replay/ReplayBuilder.cs` : lecture de la zone (`ZoneReader`), de la trace (`GpsTraceReader`) et de l'accéléromètre facultatif (`AccelerometerReader`, `BrakingDetector` avec seuil, fenêtre et période réfractaire de la ligne de commande) ; deux `ZoneMonitor` sur la même `Zone` (niveau 1 : 2 000 m, niveau 2 : 500 m) ; remplit data-model.md § Point de rejeu.`rank`, `id`, `time`, `lat`, `lon` (trace), § Point de rejeu.`t` (via `TraceTime`), § Point de rejeu.`zfeState`, `zoneEvent`, `distanceToEdgeMeters` (suivi à 500 m), § Point de rejeu.`alertLevel` ; § Zone (dans le fichier de rejeu).`name` (nom du fichier sans extension), `vertices`, `closedAutomatically` ; § Fichier de rejeu.`parameters`, `engine` ; § Résumé.`pointCount`, `durationSeconds`, `pointsByState`, `harshBrakingCount`, `accelerometer` (FR-002, FR-003, FR-004 ; principe II : aucun autre calcul)
- [X] T023 [US1] Implémenter `src/GmlEdge.Replay/BrakingPlacement.cs` — data-model.md § Freinage violent.`timestamp`, `accelerationYMps2`, `pointRank`, § Point de rejeu.`harshBraking`, § Résumé.`unplacedBrakingCount` — pour faire passer T017, et l'appeler depuis `ReplayBuilder`
- [X] T024 [US1] Implémenter `src/GmlEdge.Replay/LocalServer.cs` (`HttpListener` sur `http://localhost:<port>/`, sert `viewer/` sous `/` et `assets/charte/` sous `/assets/charte/`, chemins normalisés et confinés à ces dossiers) pour faire passer T018
- [X] T025 [US1] Implémenter `src/GmlEdge.Replay/Program.cs` : ligne de commande → `ReplayBuilder` → `ReplayWriter` → résumé console (contracts/exporter-cli.md § Sortie console) ; sans `--no-open`, démarre `LocalServer`, affiche l'adresse et « Ctrl+C pour arrêter », puis ouvre la page avec la commande de la variable d'environnement `BROWSER` si elle existe (VS Code la fournit dans le conteneur distant et ouvre la page sur le poste), sinon `Process.Start` avec `UseShellExecute` ; un échec d'ouverture n'arrête pas le serveur (principe VII) ; faire passer T015 et T016
- [X] T026 [P] [US1] Créer `viewer/index.html` : liens vers `vendor/leaflet/leaflet.css`, `css/page.css`, `css/hud.css`, `js/app.js` (module) ; zones HUD à gauche, carte, journal et logo `/assets/charte/logo-gml.svg` en bas à gauche, rien en bas à droite (contracts/viewer-ui.md § Disposition)
- [X] T027 [P] [US1] Créer `viewer/css/page.css` avec seulement les variables du `:root` de `assets/charte/charte-gml.css` (encre, accent, orange, texte, texte secondaire, trait, fond), police `Segoe UI, system-ui`, sans importer le reste de ce fichier (FR-016, principe XII)
- [X] T028 [P] [US1] Créer `viewer/css/hud.css` : thème nuit (tablette `#2b2b2b`, écran `#121417`, texte `#bdbdbd`, discret `#6f6f6f`), badges vert, orange, rouge et leurs textes, zone centrale niveau 2 (`#1f1a12`) et niveau 3 (`#2a1414`), mentions « calcul embarqué » et « Score du trajet : à l'arrêt » ; aucune `transition`, `animation` ni clignotement (FR-010c, FR-016b, contracts/viewer-ui.md § HUD)
- [X] T029 [US1] Implémenter dans `viewer/js/replay-model.js` `formatDistance`, `formatSpeed`, `formatTime`, `hudView` (data-model.md § Point de rejeu.`alertLevel`, `distanceToEdgeMeters`, `speedKmh`, `time`), `reachedIndex`, `markerPosition` et les lignes du journal (data-model.md § État de la page.`clock`, `reachedIndex`, `markerPosition`, `journal`) pour faire passer T019 à T021
- [X] T030 [US1] Implémenter `viewer/js/app.js` : charge `/replay.json`, carte Leaflet avec tuiles OpenStreetMap et attribution visible, contour de la zone, cadrage sur l'ensemble zone + trace (tous les sommets et tous les points), marqueur camion, boucle `requestAnimationFrame` qui avance `clock` à la vitesse de lecture et ne met à jour le HUD et le journal qu'en atteignant un point, lecture en pause au chargement (FR-008, FR-009, FR-011, FR-013)
- [X] T050 [US1] Ajouter à `viewer/tests/replay-model.test.mjs` les tests de `pointTone(points, index, reached)` : gris avant d'être atteint, couleur du badge du niveau du point une fois atteint, gardée ; après R, tous gris (D8, contracts/viewer-ui.md § Trace)
- [X] T051 [US1] Implémenter `pointTone` dans `viewer/js/replay-model.js` et, dans `viewer/js/app.js`, la trace en trait fin pointillé gris et un rond par point GPS recoloré quand le point est atteint, remis en gris sur R (D8) pour faire passer T050

**Checkpoint**: le scénario Lyon se rejoue de bout en bout (quickstart.md § 2), en appuyant sur Espace dans le navigateur une fois US2 faite ; sans US2, lancer la lecture par la console du navigateur pour vérifier

---

## Phase 4: User Story 2 - Piloter la démonstration au clavier (Priority: P1)

**Goal**: Espace, 1, 2, 3, R pilotent tout le rejeu, sans souris ; coin bas droit vide

**Independent Test**: quickstart.md § 3 ; T031 au vert

### Tests for User Story 2 ⚠️

- [X] T031 [P] [US2] Ajouter à `viewer/tests/replay-model.test.mjs` les tests de `applyKey(state, key)` : Espace bascule lecture/pause ; 1, 2, 3 → vitesse 1, 5, 20 ; R → `clock` 0, pause, journal et marques vidés ; toute autre touche → état inchangé — data-model.md § État de la page.`playing`/`speed`/`clock`/`journal` (FR-014)

### Implementation for User Story 2

- [X] T032 [US2] Implémenter `applyKey` dans `viewer/js/replay-model.js` (data-model.md § État de la page.`playing`, `speed`, `clock`, `journal`) pour faire passer T031
- [X] T033 [US2] Brancher le clavier dans `viewer/js/app.js` (`keydown` sur `document`, `preventDefault` sur Espace pour ne pas faire défiler, remise à zéro du HUD, du journal et des marques sur R) et afficher la vitesse de lecture active en haut de la page
- [X] T034 [US2] Placer dans `viewer/js/app.js` et `viewer/css/page.css` l'attribution OpenStreetMap et les boutons de zoom hors du coin bas droit (au moins 25 % de la largeur × 30 % de la hauteur laissés vides à 1920 × 1080) ; désactiver le zoom à la molette et le déplacement à la souris inutiles à la démonstration (FR-015, contracts/viewer-ui.md § Disposition)

**Checkpoint**: prise complète du scénario Lyon sans un clic (SC-003)

---

## Phase 5: User Story 3 - Rejouer un trajet réel Douai → Lille dans la ZFE de la MEL (Priority: P2)

**Goal**: la zone MEL se lit entière ; la vitesse réelle et les freinages placés apparaissent ; la trace personnelle reste hors du dépôt

**Independent Test**: quickstart.md § 4 ; T035 à T037 au vert

### Tests for User Story 3 ⚠️

- [X] T035 [P] [US3] Écrire `tests/GmlEdge.Replay.Tests/LilleZoneTests.cs` : `data/lille/zfe-lille.json` lu entier (2 832 sommets dans `zone.vertices`, `closedAutomatically` faux) ; avec une trace synthétique de `tests/GmlEdge.Replay.Tests/data/lille-approche/gps.json` (export Sensor Logger fictif de `data/sensorlogger-fictif/` passé dans le convertisseur, dates-heures ISO 8601), un point entre 500 et 2 000 m du bord donne `OUT` et niveau 1, un point sous 500 m `APPROACH` et niveau 2, un point dedans `IN` et niveau 3 — data-model.md § Zone (dans le fichier de rejeu).`vertices`/`closedAutomatically`, § Point de rejeu.`alertLevel` (FR-005, D1, D5)
- [X] T036 [P] [US3] Écrire `tests/GmlEdge.Replay.Tests/SpeedTests.cs` : champ `speed` en m/s → `speedKmh` = × 3,6 ; champ absent ou non numérique → `null` ; aucune vitesse calculée à partir des positions — data-model.md § Trace GPS.`speed`, § Point de rejeu.`speedKmh` (FR-003b, D2, D6)
- [X] T037 [P] [US3] Ajouter à `viewer/tests/replay-model.test.mjs` le test `brakingMarks(points, reachedIndex)` : une marque par point atteint dont `harshBraking` est vrai, aucune pour un freinage sans point — data-model.md § Point de rejeu.`harshBraking`, § Freinage violent.`pointRank` (FR-012)

### Implementation for User Story 3

- [X] T038 [US3] Lire le champ `speed` par rang dans `src/GmlEdge.Replay/ReplayBuilder.cs` (lecture `System.Text.Json` du même fichier de trace, positions toujours prises au moteur) et écrire data-model.md § Point de rejeu.`speedKmh` = § Trace GPS.`speed` × 3,6 pour faire passer T036
- [X] T039 [US3] Implémenter `brakingMarks` dans `viewer/js/replay-model.js` et afficher les marques de freinage sur la carte dans `viewer/js/app.js`, effacées par R, pour faire passer T037 (anneau de D9)
- [X] T040 [US3] Ajouter le champ `speed` (m/s, tel que fourni par Sensor Logger ; `null` si la cellule n'est pas un nombre fini) à la sortie de `scripts/convertir-sensorlogger.cs`, sans autre changement ; sortie toujours sous `data-perso/` (FR-003d, D6) — fait le 2026-12-26 ; `timestamp` écrit en ISO 8601 avec fuseau (D7) ; vérifié sur un faux export : `gps.json` lu sans erreur par `GpsTraceReader`, heures GPS et accéléromètre sur la même horloge
- [ ] T041 [US3] Vérifier sur la trace réelle (quickstart.md § 4 ; marques de freinage sur la carte au point le plus proche dans le temps) : rejeu x20 d'un trajet d'une heure en 3 minutes au plus (SC-006) ; `git status` ne montre ni `data-perso/` ni `viewer/replay.json` (SC-007)

**Checkpoint**: Lille se rejoue avec vitesse, niveaux 1 à 3 et freinages placés

---

## Phase 6: User Story 4 - Recevoir un message clair en cas de fichier absent ou invalide (Priority: P2)

**Goal**: chaque fichier fautif donne un message lisible, côté exporteur comme côté page ; jamais d'écran blanc ni d'exception non gérée

**Independent Test**: quickstart.md § 5 et § 6 ; T042 et T043 au vert

### Tests for User Story 4 ⚠️

- [X] T042 [P] [US4] Écrire `tests/GmlEdge.Replay.Tests/InputErrorTests.cs` avec un fichier par cas dans `tests/GmlEdge.Replay.Tests/data/invalid/` : chaque cas de contracts/exporter-cli.md § Cas d'erreur couverts par des tests, plus une zone GeoJSON `MultiPolygon` (format refusé, D5) ; pour chacun : message `ERREUR : <fichier> : <problème>` sur la sortie d'erreur, code 1, fichier de sortie inchangé, aucune trace d'exception (FR-006, SC-004)
- [X] T043 [P] [US4] Ajouter à `viewer/tests/replay-model.test.mjs` les tests des messages d'erreur de la page : `validateReplay(text)` pour un fichier vide, un JSON invalide, `formatVersion` absent ou ≠ 1, chaque champ obligatoire absent, d'un mauvais type ou hors de ses valeurs (contracts/replay-format.md § Règles) ; `loadErrorMessage(status)` pour un fichier absent (404), une autre réponse HTTP en échec et une erreur réseau (`null`) ; `tileErrorBanner()` pour les tuiles indisponibles ; chaque message nomme le problème, et ceux du fichier de rejeu rappellent la commande de régénération ; fichier valide → aucun message — data-model.md § Fichier de rejeu.`formatVersion`, § Point de rejeu (règles de chaque champ) (FR-017, principe V)

### Implementation for User Story 4

- [X] T044 [US4] Traduire dans `src/GmlEdge.Replay/Program.cs` les `UnusableInputException` du moteur, les fichiers absents, les erreurs d'heure et de ligne de commande en messages et codes de sortie (1 ou 2) de contracts/exporter-cli.md ; aucune exception non gérée ne sort de `Main` ; faire passer T042
- [X] T045 [US4] Implémenter `validateReplay`, `loadErrorMessage` et `tileErrorBanner` dans `viewer/js/replay-model.js` (data-model.md § Fichier de rejeu.`formatVersion`) pour faire passer T043
- [X] T046 [US4] Dans `viewer/js/app.js`, afficher seulement les messages produits par `loadErrorMessage` et `validateReplay` à la place de la carte, et le bandeau de `tileErrorBanner` sur l'événement `tileerror` de Leaflet, zone, marqueur, HUD et journal restant affichés ; aucun texte d'erreur écrit dans `app.js` (contracts/viewer-ui.md § Messages d'erreur)

**Checkpoint**: tous les cas limites de spec.md donnent un message lisible

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: documentation, vérifications finales, traçabilité

- [X] T047 Écrire `README.md` (français) : prérequis ; commande unique Lyon et Lille ; adresse `http://localhost:8080` et transfert du port depuis le conteneur ; touches ; seuils des niveaux 1 et 2 et réglages du moteur ; vitesse en m/s convertie en km/h ; freinages placés seulement avec des dates-heures complètes ; zone MEL : contour de l'EPCI (établissement public de coopération intercommunale) Métropole européenne de Lille (95 communes), téléchargé sur geo.api.gouv.fr (https://geo.api.gouv.fr/epcis/200093201?format=geojson&geometry=contour), Licence Ouverte Etalab 2.0, contour unique de 2 832 sommets, le moteur n'accepte qu'un polygone (FR-005) ; avertissement : périmètre approché, la ZFE réelle de la MEL a ses propres règles (véhicules, horaires) ; commande de `scripts/convertir-sensorlogger.cs` ; règle « `engine/` jamais modifié » et `scripts/engine-checksum.sh` (FR-018, FR-019)
- [ ] T048 [P] Vérifier `scripts/engine-checksum.sh --check` et `git ls-files -- data-perso` (vide), puis dérouler quickstart.md de bout en bout sur une machine propre (SC-001)
- [X] T049 [P] Ajouter l'entrée de la réalisation dans `docs/ia/journal-prompts.md` (principe X)

---

## Phase 8: Publication GitHub Pages (FR-020, décision de Nicolas du 2026-12-26)

**Goal**: site statique avec les rejeux Lyon et Lille fictif ; aucune donnée de `data-perso/` publiée

- [X] T052 [P] Ajouter à `viewer/tests/replay-model.test.mjs` les tests de `replaySources(search)` : `?replay=lyon` → `replays/lyon.json` ; `?replay=lille-fictif` → `replays/lille-fictif.json` ; sans paramètre → `replay.json` puis `replays/lyon.json` ; valeur inconnue → message qui liste les valeurs admises
- [X] T053 Implémenter `replaySources` et le message de rejeu inconnu dans `viewer/js/replay-model.js` ; dans `viewer/js/app.js`, essayer les sources dans l'ordre (la suivante seulement si la précédente répond 404) ; chemins relatifs partout (`index.html` : logo `assets/charte/logo-gml.svg` ; `app.js` : `replay.json`) ; `viewer/replays/` ignoré par Git
- [X] T054 Écrire `scripts/pages-site.sh <dossier>` : exporteur `--no-open` pour Lyon et Lille fictif vers `<dossier>/replays/`, copie des seuls fichiers suivis par Git de `viewer/` et `assets/charte/`, puis garde-fou : échec si un fichier du site n'est pas dans la liste attendue, si un fichier est identique à un fichier de `data-perso/`, ou si `git ls-files -- data-perso` n'est pas vide
- [X] T055 Écrire `.github/workflows/pages.yml` (push sur `main`) : build et tests, `scripts/pages-site.sh`, `actions/upload-pages-artifact`, auto-test du garde-fou (fichier planté, copie dans `data-perso/`), puis `actions/deploy-pages` (Pages activé par Nicolas, source « GitHub Actions », le 2026-12-26)
- [X] T056 Compléter `README.md` : lien GitHub Pages (`https://niccou.github.io/studi-gml-edge-poc-vision/`, `?replay=lyon`, `?replay=lille-fictif`), phrase « la trace réelle n'est jamais publiée », source de Pages « GitHub Actions »

## Phase 9: Lisibilité du HUD en vidéo (FR-016b, décision de Nicolas du 2026-12-26)

- [X] T057 Ajouter à `viewer/tests/page-layout.test.mjs` les contrôles de `viewer/css/hud.css` : mentions en `#a0a0a0`, contraste ≥ 7:1 sur `#121417`, taille ≥ 1 rem, plus petites que la vitesse et le badge et plus pâles que la vitesse ; aucune `font-size` du HUD sous 1 rem (l'unité « km/h » est dans le texte de la vitesse)
- [X] T058 Passer `.mention` de `viewer/css/hud.css` en `#a0a0a0` et 1 rem ; mettre à jour FR-016b et `contracts/viewer-ui.md`

## Phase 10: Rejeu Lyon simulé à 1 Hz (FR-020, décision de Nicolas du 2026-12-26)

- [X] T059 [P] Ajouter `tests/GmlEdge.Replay.Tests/LyonSimulatedReferenceTests.cs` : niveaux 0 → 1 → 2 → 3 aux rangs 134, 204 et 243 (environ 1 992 m, 491 m, entrée 8 m après le bord), 582 points, 90 puis 50 km/h ; et dans `viewer/tests/replay-model.test.mjs`, `?replay=lyon-1hz` → `replays/lyon-1hz.json`
- [X] T060 Ajouter `data/lyon-simule/README.md` (« Trace simulée… ce ne sont pas des données réelles ») ; `lyon-1hz` dans `PUBLISHED_REPLAYS` (`viewer/js/replay-model.js`), dans `scripts/pages-site.sh` et dans la validation de `ci.yml` et `pages.yml`
- [X] T061 Compléter `README.md` : commande du rejeu 1 Hz (zone `data/lyon/lyon_polygon.json`), conseil « en x20 », lien `?replay=lyon-1hz`, un seul camion par carte

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)** : aucune dépendance
- **Foundational (Phase 2)** : après le Setup ; bloque toutes les stories
- **US1 (Phase 3)** : après la Phase 2
- **US2 (Phase 4)** : après T029 et T030 (elle pilote la boucle de rejeu de US1)
- **US3 (Phase 5)** : après T022 et T030 ; T040 fait
- **US4 (Phase 6)** : après la Phase 2 pour l'exporteur (T042, T044) ; après T030 pour la page (T046)
- **Polish (Phase 7)** : après les stories voulues ; T047 après T040 pour la commande de conversion

### Within Each User Story

- Tests d'abord, en échec, puis implémentation
- Exporteur : `ReplayModel` → `ReplayBuilder` → `Program`
- Page : `replay-model.js` (logique testée) → `app.js` (affichage)

### Parallel Opportunities

- Phase 1 : T003 à T006 en parallèle après T001 et T002
- Phase 2 : T007, T008, T009, T010, T014 en parallèle
- US1 : T015 à T021 (tests) en parallèle ; T026, T027, T028 en parallèle
- US3 et US4 : leurs tests en parallèle ; US4 côté exporteur en parallèle de US1 côté page

---

## Parallel Example: User Story 1

```bash
# Tests de US1, ensemble :
Task: "Test de référence Lyon dans tests/GmlEdge.Replay.Tests/LyonReferenceTests.cs"
Task: "Tests de format dans tests/GmlEdge.Replay.Tests/ReplayFormatTests.cs"
Task: "Tests de BrakingPlacement dans tests/GmlEdge.Replay.Tests/BrakingPlacementTests.cs"
Task: "Tests de LocalServer dans tests/GmlEdge.Replay.Tests/LocalServerTests.cs"
Task: "Tests du rendu HUD, de l'horloge et du journal dans viewer/tests/replay-model.test.mjs"

# Fichiers statiques de la page, ensemble :
Task: "viewer/index.html"
Task: "viewer/css/page.css"
Task: "viewer/css/hud.css"
```

---

## Implementation Strategy

### MVP First (User Story 1 + User Story 2)

1. Phase 1 puis Phase 2
2. US1 : scénario Lyon complet
3. US2 : clavier et coin webcam — ensemble, c'est la vidéo minimale
4. **STOP and VALIDATE** : quickstart.md § 2 et § 3

### Incremental Delivery

1. Setup + Foundational → une PR
2. US1 + US2 → PR (MVP : vidéo Lyon possible)
3. US4 → PR (zéro plantage)
4. US3 → PR (trajet réel)
5. Polish → PR (README, vérifications)

Chaque PR suit le principe IX (Quoi, Pourquoi, Comment vérifier, À comprendre) et vise la branche
précédente (PR empilées).

---

## Notes

- [P] = fichiers différents, aucune dépendance sur une tâche non terminée
- Les tests de la page portent sur `viewer/js/replay-model.js` seulement ; `app.js` se vérifie avec quickstart.md
- Budget : une demi-journée (principe XI) ; toute fonctionnalité absente de la spec est refusée
- Vérifier que chaque test échoue avant d'écrire le code
