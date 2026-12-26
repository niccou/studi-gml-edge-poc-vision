# Contrat : fichier de rejeu `replay.json`, version 1

Produit par l'exporteur, lu par la page. Encodage UTF-8, JSON (*JavaScript Object Notation*) indenté,
fins de ligne `\n`. Les règles des champs marqués (D1), (D2), (D3) suivent les décisions de
`docs/decisions-en-attente.md` ; la vitesse d'entrée est en m/s (D6).

## Exemple (scénario Lyon ; distances du moteur arrondies au mètre dans cet exemple, écrites non arrondies dans le vrai fichier ; points 2 et 5 omis)

```json
{
  "formatVersion": 1,
  "engine": { "tag": "v1.0-remise", "commit": "a726591b0908a7ac5ac5df2422807f796de58ab7" },
  "parameters": {
    "level1WarnDistanceMeters": 2000,
    "level2WarnDistanceMeters": 500,
    "brakingThresholdMps2": -2.5,
    "smoothingWindowMs": 300,
    "refractoryPeriodMs": 2000
  },
  "zone": {
    "name": "lyon_polygon",
    "vertices": [[45.78, 4.8], [45.79, 4.86], [45.75, 4.88], [45.73, 4.82], [45.745, 4.81], [45.78, 4.8]],
    "closedAutomatically": false
  },
  "points": [
    {
      "rank": 1, "id": "1", "time": "08:00:00", "t": 0, "lat": 45.81, "lon": 4.75,
      "speedKmh": null, "zfeState": "OUT", "zoneEvent": "NONE",
      "distanceToEdgeMeters": 5116, "alertLevel": 0, "harshBraking": false
    },
    {
      "rank": 3, "id": "3", "time": "08:00:20", "t": 20, "lat": 45.785, "lon": 4.805,
      "speedKmh": null, "zfeState": "APPROACH", "zoneEvent": "APPROACH",
      "distanceToEdgeMeters": 451, "alertLevel": 2, "harshBraking": false
    },
    {
      "rank": 4, "id": "4", "time": "08:00:30", "t": 30, "lat": 45.76, "lon": 4.8357,
      "speedKmh": null, "zfeState": "IN", "zoneEvent": "ENTRY",
      "distanceToEdgeMeters": 2281, "alertLevel": 3, "harshBraking": false
    }
  ],
  "brakings": [
    { "timestamp": "2023-03-15T11:33:25Z", "accelerationYMps2": -3.45, "pointRank": null }
  ],
  "summary": {
    "pointCount": 5,
    "durationSeconds": 40,
    "pointsByState": { "OUT": 2, "APPROACH": 1, "IN": 2 },
    "harshBrakingCount": 1,
    "accelerometer": "present",
    "unplacedBrakingCount": 1
  }
}
```

## Règles

| Champ | Type | Règle |
|-------|------|-------|
| `formatVersion` | entier | Vaut 1 ; toute autre valeur → message « version de format inconnue » dans la page |
| `engine.tag`, `engine.commit` | texte | Repris de `engine/VERSION.md` |
| `parameters.*` | nombre | Réglages effectivement transmis au moteur ; `level1WarnDistanceMeters` > `level2WarnDistanceMeters` (D1) |
| `zone.vertices` | liste de `[lat, lon]` | Au moins 3 sommets |
| `points` | liste | Au moins 2 éléments, `t` croissant au sens large, `t` du premier = 0 |
| `points[].zfeState` | texte | `OUT`, `APPROACH` ou `IN` |
| `points[].zoneEvent` | texte | `NONE`, `APPROACH`, `ENTRY` ou `EXIT` |
| `points[].distanceToEdgeMeters` | nombre ≥ 0 | Non arrondi |
| `points[].alertLevel` | entier 0–3 | 3 `Inside`, 2 approche au seuil 2, 1 approche au seuil 1 seulement, 0 sinon (D1) |
| `points[].speedKmh` | nombre ≥ 0 ou `null` | (D2) |
| `points[].harshBraking` | booléen | Vrai si un freinage a `pointRank` = `rank` (D3) |
| `brakings[].pointRank` | entier ou `null` | Point le plus proche dans le temps si la trace a des dates-heures complètes et couvre l'instant, sinon `null` (D3) |
| `summary.accelerometer` | texte | `present` ou `absent` |
| `summary.unplacedBrakingCount` | entier ≥ 0 | Freinages dont `pointRank` = `null` |

La page vérifie ces règles avant tout affichage. Un champ obligatoire absent, d'un mauvais type ou hors
de ses valeurs → message qui nomme le champ et rappelle la commande de régénération (FR-017). Les
champs inconnus sont ignorés.
