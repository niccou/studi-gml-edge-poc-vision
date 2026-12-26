# Phase 1 — Modèle de données : visionneuse de trajet carte + HUD

Toutes les valeurs de décision (état ZFE, événement, distance, niveau d'alerte, freinage) viennent du
moteur `GmlEdge.Core` (FR-003, constitution principe II). Le format exact du fichier est dans
[contracts/replay-format.md](./contracts/replay-format.md).

## Entrées (lues par l'exporteur, au format du moteur)

### Zone ZFE (zone à faibles émissions)

- Fichier JSON : liste `[{ "lat": nombre, "lon": nombre }, …]`, un seul polygone.
- Règles (moteur, `ZoneReader`) : chaque sommet valide (latitude −90 à 90, longitude −180 à 180), au
  moins 3 sommets distincts ; un polygone non fermé est fermé automatiquement et signalé.
- Nom affiché : nom du fichier sans extension (`lyon_polygon`, `zfe-lille`).

### Trace GPS (*Global Positioning System*)

- Fichier JSON : liste de points `{ "id"?, "timestamp", "lat", "lon", "speed"? }`.
- Règles : au moins 2 points ; coordonnées valides (moteur) ; `timestamp` présent, au format
  « HH:mm:ss » ou date-heure ISO 8601, et jamais en recul (exporteur, R4). Les freinages ne sont
  rattachés à des points que si tous les `timestamp` sont des dates-heures complètes (D3).
- `speed` : facultatif (D2), en m/s (D6) ; l'exporteur écrit `speedKmh` = `speed` × 3,6. La trace
  Lille est produite par `scripts/convertir-sensorlogger.cs` dans `data-perso/`, avec `timestamp` en
  ISO 8601 avec fuseau (D7), sur la même horloge que l'accéléromètre converti.
- Tout autre champ (par exemple `expected` dans les données Lyon) est ignoré.

### Mesures accéléromètre (facultatives)

- Fichier CSV : en-tête `timestamp,acc_x,acc_y,acc_z`, temps Unix en secondes (moteur,
  `AccelerometerReader`).
- Règles : au moins une ligne valide, sinon arrêt (cas limite « fourni mais illisible »).

## Sortie : fichier de rejeu `replay.json`

### Fichier de rejeu

| Champ | Description |
|-------|-------------|
| `formatVersion` | Entier, `1` pour cette version ; la page refuse toute autre valeur (FR-017) |
| `engine` | Version du moteur (`v1.0-remise`) et SHA (empreinte de commit), repris de `engine/VERSION.md` |
| `parameters` | Réglages transmis au moteur : distances d'approche des niveaux 1 (2 000 m) et 2 (500 m), seuil, fenêtre, période réfractaire |
| `zone` | Zone telle que transmise au moteur (FR-004) |
| `points` | Points de rejeu, dans l'ordre de la trace |
| `brakings` | Freinages violents détectés par le moteur |
| `summary` | Résumé (FR-004) |

### Zone (dans le fichier de rejeu)

`name`, `vertices` (liste de `[lat, lon]`), `closedAutomatically` (booléen).

### Point de rejeu

| Champ | Source | Règle |
|-------|--------|-------|
| `rank` | trace | Rang dans le fichier, à partir de 1 |
| `id` | trace | Texte ou `null`, pour affichage |
| `time` | trace | Texte d'origine ; la page n'en affiche que « HH:mm:ss » (partie heure d'une date-heure ISO 8601) |
| `t` | exporteur | Secondes depuis le premier point (premier = 0), croissant au sens large |
| `lat`, `lon` | trace | Position validée par le moteur |
| `speedKmh` | trace (D2, D6) | Nombre ou `null` (« — km/h ») |
| `zfeState` | moteur | `OUT`, `APPROACH` ou `IN` (suivi à 500 m : `Far`, `Approaching`, `Inside`) |
| `zoneEvent` | moteur | `NONE`, `APPROACH`, `ENTRY` ou `EXIT` (suivi à 500 m) |
| `distanceToEdgeMeters` | moteur | Nombre ≥ 0, non arrondi (l'arrondi à 10 m est fait à l'affichage) |
| `alertLevel` | moteur (D1) | 3 : `Inside` ; 2 : `Approaching` à 500 m ; 1 : `Approaching` à 2 000 m seulement ; 0 sinon |
| `harshBraking` | moteur (D3) | Booléen : un freinage a `pointRank` = `rank` |

### Freinage violent

`timestamp` (texte UTC, temps universel), `accelerationYMps2` (nombre < 0), `pointRank` (rang du point
le plus proche dans le temps, ou `null` si la trace n'a pas de dates-heures complètes ou si le freinage
tombe hors de la période de la trace, D3).

### Résumé

`pointCount`, `durationSeconds`, `pointsByState` (`OUT`, `APPROACH`, `IN`), `harshBrakingCount`,
`accelerometer` (`present` ou `absent`), `unplacedBrakingCount` (freinages sans point).

## État de la page (en mémoire, jamais écrit)

| Élément | Description |
|---------|-------------|
| `playing` | Lecture en cours ou en pause ; en pause au chargement et après R |
| `speed` | 1, 5 ou 20 |
| `clock` | Temps de rejeu en secondes, de 0 à `t` du dernier point |
| `reachedIndex` | Dernier point atteint (`t` ≤ `clock`) : le HUD n'affiche que ce point (FR-009) |
| `markerPosition` | Interpolation linéaire entre le point atteint et le suivant, pour le marqueur seulement |
| `journal` | Lignes ajoutées en atteignant un point : changement d'état, de niveau, freinage, fin (FR-013) |

Transitions : chargement → pause au point 1 ; Espace → lecture ↔ pause ; 1/2/3 → vitesse ; fin du
trajet → pause au dernier point, ligne de résumé ; R → pause au point 1, marques et journal vidés.

## Rendu du HUD (dérivé du point atteint, sans calcul)

| `alertLevel` | Badge (suit `alertLevel`) | Zone centrale |
|--------------|---------------------------|---------------|
| 0 | vert « Hors ZFE » | vide |
| 1 | orange, par exemple « ZFE 2,0 km » | vide |
| 2 | orange, par exemple « ZFE 450 m » | orange, « ZFE DANS 450 m » |
| 3 | rouge « Dans la ZFE » | rouge fixe, « VOUS ÊTES EN ZFE » + « Entrée enregistrée · conduisez normalement » |

Distance affichée : sous 1 000 m, `distanceToEdgeMeters` arrondi à 10 m (« 450 m ») ; à partir de
1 000 m, arrondi à 0,1 km avec une virgule (« 2,0 km »). Badge et zone centrale suivent `alertLevel`
(FR-010) ; le journal note aussi les changements de `zfeState`.
