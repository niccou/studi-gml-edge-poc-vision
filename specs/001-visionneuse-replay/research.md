# Phase 0 — Recherche : visionneuse de trajet carte + HUD

Date : 2026-12-26. Sources : code de `engine/GmlEdge.Core` (copie figée du tag `v1.0-remise`), CLI
(interface en ligne de commande) du POC au même tag (lue dans un clone temporaire, non copiée), données
`data/lyon/` et `data/lille/`, exécution du moteur sur ces données dans un programme jetable.

Les points qui demandaient un choix de Nicolas sont dans `docs/decisions-en-attente.md`
(constitution, principe I). D1 à D6 sont tranchés (2026-12-26).

## R1 — Ce que le moteur fournit réellement

- **Zone** : `ZoneReader.ReadAsync` lit une liste JSON `[{ "lat", "lon" }, …]` (un seul polygone,
  au moins 3 sommets distincts, fermé automatiquement si besoin) ; `new Zone(vertices)`.
- **État ZFE** : `ZoneMonitor(zone, warnDistanceMeters).Update(point)` renvoie un `ZoneEvent`
  (`None`, `Approach`, `Entry`, `Exit`) et met à jour `State` (`Far`, `Approaching`, `Inside`).
  Traduction pour le fichier de rejeu : `Far` → `OUT`, `Approaching` → `APPROACH`, `Inside` → `IN`.
- **Distance au bord** : `ZoneMonitor.DistanceToEdgeMeters(point)`, dedans comme dehors.
- **Trace GPS** : `GpsTraceReader.ReadAsync` renvoie, par rang, un point (`Position`, `Id`, `Time`
  texte « pour affichage ») ou une erreur ; un fichier corrompu lève `UnusableInputException` après
  avoir rendu les points valides qui précèdent.
- **Accéléromètre** : `AccelerometerReader.Read` (en-tête `timestamp,acc_x,acc_y,acc_z`, temps Unix en
  secondes) puis `BrakingDetector.Add` / `Complete()` → liste de `BrakingEvent(StartMicroseconds,
  LowestAcceleration)`.
- **Réglages par défaut de la CLI du POC** : distance d'approche 500 m, seuil de freinage −2,5 m/s²,
  fenêtre 300 ms, période réfractaire 2 000 ms. L'exporteur reprend ces valeurs par défaut pour que la
  visionneuse rejoue exactement le comportement du POC remis.
- **Absent du moteur** : niveau d'alerte 0 à 3, vitesse, lien entre un freinage et un point GPS.
- **Niveau d'alerte (D1 = B)** : deux `ZoneMonitor` sur la même `Zone`, distances d'approche 2 000 m
  et 500 m (paramètres de l'exporteur). Niveau 3 si le suivi à 500 m donne `Inside` ; 2 s'il donne
  `Approaching` ; 1 si seul le suivi à 2 000 m donne `Approaching` ; 0 sinon. `Inside` ne dépend pas
  de la distance d'approche, donc les deux suivis sont toujours d'accord dans la zone. L'état ZFE écrit
  est celui du suivi à 500 m (comportement par défaut du POC).
- **Vitesse (D2 = A, D6 = A)** : champ facultatif `speed` de la trace, en m/s ; `speedKmh` = × 3,6.
  La trace Lille vient de `scripts/convertir-sensorlogger.cs` (conversion C# de Nicolas, copiée dans le
  dépôt ; seul ajout : `speed`), exécutable avec `dotnet run` sur un fichier `.cs` (.NET 10).
- **Freinage (D3 = A)** : rattaché au point dont l'instant est le plus proche, seulement si tous les
  points ont une date-heure ISO 8601 complète et si le freinage tombe entre le premier et le dernier
  point ; sinon `pointRank` = `null`.

**Décision** : l'exporteur n'appelle que ces types publics et ne recode aucune règle (principe II).
**Alternatives écartées** : appeler la CLI du POC et analyser sa sortie console (fragile, texte destiné
à un humain) ; recopier la CLI (code du POC hors `engine/`, principe III).

## R2 — Vérification du scénario de référence Lyon

Moteur exécuté sur `data/lyon/` avec une distance d'approche de 500 m :

| Point | Heure | État | Événement | Distance au bord |
|-------|-------|------|-----------|------------------|
| 1 | 08:00:00 | Far | None | 5 116 m |
| 2 | 08:00:10 | Far | None | 2 712 m |
| 3 | 08:00:20 | Approaching | Approach | 451 m |
| 4 | 08:00:30 | Inside | Entry | 2 281 m |
| 5 | 08:00:40 | Inside | None | 1 003 m |

Accéléromètre Lyon : un freinage violent, 2023-03-15T11:33:25Z, −3,45 m/s².

**Décision** : le test de référence vérifie `APPROACH` et une distance entre 405 et 495 m au point 3
(affichée « 450 m » après arrondi à 10 m), `IN` au point 4 (SC-002).
Le champ `expected` du fichier Lyon (« IN (Bordure) » au point 3) est ignoré : il vient de l'énoncé et
ne reflète pas le comportement du moteur avec une distance d'approche ; la constitution (principe VI)
fixe la référence à « approche ».

## R3 — Zone de la MEL et point V4

`data/lille/zfe-lille.json` : 2 832 sommets, un seul anneau fermé (premier sommet = dernier), au format
du moteur ; `ZoneReader` le lit sans erreur. Le moteur n'accepte qu'un polygone.
Coût de calcul : `Locate` est O(V) près de la zone ; 2 832 sommets × quelques milliers de points GPS
reste sous la seconde.

**Décision (D5 = A)** : aucun code « plus grand morceau » ; l'exporteur lit le format du moteur et
refuse tout autre format avec un message ; le README dit que la zone fournie est un contour unique,
cite sa source et sa licence.

## R4 — Heure des points et cadence du rejeu

Le moteur garde l'heure en texte. La page a besoin d'instants pour avancer à x1, x5, x20.

**Décision** : l'exporteur convertit l'heure de chaque point en secondes écoulées depuis le premier
point (`t`) et garde le texte d'origine (`time`) pour l'affichage. Formats acceptés : « HH:mm:ss » et
date-heure ISO 8601. Heure absente, illisible ou qui recule : arrêt avec le rang du point (FR-006,
cas limites). C'est une mise en forme du temps, pas une décision métier.
**Alternative écartée** : interpoler un temps régulier entre les points (invente une cadence).

## R5 — Page : technologie et chargement

- Page statique HTML + JavaScript (modules ES) + CSS, sans framework ni étape de construction.
- Leaflet 1.9.4 copié dans `viewer/vendor/leaflet/` avec sa licence BSD-2 (pas de CDN, réseau de
  diffusion de contenu). Tuiles OpenStreetMap en ligne, attribution visible.
- La description de la spec, écrite par Nicolas, demande déjà « page HTML statique avec Leaflet copié
  dans le dépôt (pas de CDN) » et une « carte OpenStreetMap » : les options V2 et V3 de la constitution
  sont prises comme confirmées par cette description, à valider à la relecture de la PR.
- Chargement et ouverture (D4 = A) : l'exporteur sert `viewer/` sous `/`, `assets/charte/` sous
  `/assets/charte/` et `replay.json` sur `http://localhost:8080` avec `HttpListener` (bibliothèque
  standard), puis tente d'ouvrir le navigateur ; il affiche toujours l'adresse. Dans le conteneur
  distant, le port 8080 doit être transféré : ajout de 8080 à `forwardPorts` de
  `.devcontainer/devcontainer.json`. Seuls les fichiers de ces deux dossiers sont servis (chemins
  normalisés, aucun accès hors de ces dossiers).

**Alternatives écartées** : framework (React, Vue) ou outil de construction : hors budget (principe VIII).

## R6 — Tests

- **Exporteur** : xUnit 2.9.3, comme le POC (`Microsoft.NET.Test.Sdk` 17.14.1,
  `xunit.runner.visualstudio` 3.1.4). Tests écrits avant le code (principe VI) : référence Lyon, zone
  MEL lisible, chaque cas d'erreur (principe V), sortie sans fichier partiel.
- **Page** : la logique sans affichage (validation du fichier de rejeu, rendu HUD attendu par niveau,
  arrondi à 10 m, position du marqueur entre deux points, gestion des touches) est dans un module
  JavaScript pur, testé avec `node --test` (Node.js LTS déjà présent dans le conteneur, aucune
  dépendance npm). Chaque cas d'erreur de la page a son test (principe V).
- **CI** : nouveau job `dotnet test` + `node --test`, à côté des contrôles existants (`engine/`,
  `data-perso/`).

**Alternative écartée** : tests de navigateur (Playwright) : dépendance lourde, hors budget.

## R7 — Écriture sans fichier partiel

**Décision** : l'exporteur calcule tout en mémoire, écrit dans un fichier temporaire du même dossier,
puis le renomme en `replay.json` ; en cas d'erreur, rien n'est remplacé (FR-006).

## R8 — Fins de ligne et somme de contrôle

`.gitattributes` (`engine/** -text`) fige les fins de ligne de `engine/` ; le projet de l'exporteur
référence `engine/GmlEdge.Core/GmlEdge.Core.csproj` sans rien écrire dans ce dossier hors `bin/` et
`obj/`, que la somme de contrôle exclut.
