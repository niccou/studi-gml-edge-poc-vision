# Visionneuse de trajet carte + HUD — POC Edge GreenMove Logistics

Rejoue un trajet de camion sur une carte OpenStreetMap, avec le HUD (affichage tête haute) de la
tablette sur le côté, pour la vidéo de démonstration du POC Edge. Toutes les décisions (état ZFE,
distance au bord, niveau d'alerte, freinages) viennent du moteur du POC, `GmlEdge.Core`, copié sans
modification dans `engine/`. La page ne fait qu'afficher.

Deux parties :

- `src/GmlEdge.Replay` : exporteur console .NET 10. Il lit une zone, une trace GPS et, en option, un
  fichier accéléromètre, appelle le moteur, écrit `viewer/replay.json`, puis sert la page.
- `viewer/` : page HTML statique (Leaflet 1.9.4 copié dans `viewer/vendor/leaflet/`, sans CDN).

Spécification, plan et contrats : `specs/001-visionneuse-replay/`. Décisions : `docs/decisions-en-attente.md`.

## Démonstration en ligne

La visionneuse est publiée sur GitHub Pages, avec quatre rejeux de démonstration :

- Lyon (jeu de l'énoncé) : <https://niccou.github.io/studi-gml-edge-poc-vision/?replay=lyon>
- Lyon à 1 Hz (trace **simulée**, même chemin, un point par seconde ; à regarder en x20) :
  <https://niccou.github.io/studi-gml-edge-poc-vision/?replay=lyon-1hz>
- Lyon, zone réelle (périmètre officiel de la Métropole de Lyon, 750 sommets, même trace **simulée**) :
  <https://niccou.github.io/studi-gml-edge-poc-vision/?replay=lyon-reel>
- Lille fictif (zone MEL, export Sensor Logger inventé des tests) :
  <https://niccou.github.io/studi-gml-edge-poc-vision/?replay=lille-fictif>

**La trace réelle n'est jamais publiée.** Le site est construit par `.github/workflows/pages.yml` à
chaque push sur `main`, avec `scripts/pages-site.sh` : seuls les fichiers suivis par Git de `viewer/`
et `assets/charte/` sont copiés, plus les quatre rejeux ci-dessus ; la publication échoue si un autre
fichier, ou une copie d'un fichier de `data-perso/`, se retrouve dans le site.

Sans paramètre `?replay=`, la page charge le `replay.json` local écrit par l'exporteur, sinon Lyon.
Un seul camion par carte : pour comparer Lyon et Lyon à 1 Hz, on joue les deux rejeux l'un après
l'autre.

## Prérequis

- SDK (kit de développement) .NET 10.
- Node.js LTS, seulement pour les tests de la page.
- Un navigateur récent et un accès réseau aux tuiles OpenStreetMap.

Le conteneur de développement (`.devcontainer/`) contient déjà .NET et Node.js. Depuis un conteneur
distant, VS Code transfère le port 8080 (étiquette « Visionneuse ») et ouvre la page sur le poste.

## Commande unique

Depuis la racine du dépôt :

```bash
# Jeu Lyon de l'énoncé
dotnet run --project src/GmlEdge.Replay -- \
  --zone data/lyon/lyon_polygon.json --gps data/lyon/truck_gps.json \
  --accelerometer data/lyon/accelerometer_data.csv

# Même chemin à 1 Hz (trace simulée, 582 points, sans accéléromètre) : à lire en x20 (touche 3)
dotnet run --project src/GmlEdge.Replay -- \
  --zone data/lyon/lyon_polygon.json --gps data/lyon-simule/truck_gps_1hz_simule.json

# Même trace simulée, avec le périmètre officiel de la ZFE de Lyon
dotnet run --project src/GmlEdge.Replay -- \
  --zone data/lyon-reel/zfe-lyon.json --gps data/lyon-simule/truck_gps_1hz_simule.json

# Zone MEL et trace Douai → Lille (trace personnelle, voir plus bas)
dotnet run --project src/GmlEdge.Replay -- \
  --zone data/lille/zfe-lille.json --gps data-perso/douai-lille/gps.json \
  --accelerometer data-perso/douai-lille/accel.csv
```

La commande écrit `viewer/replay.json` (ignoré par Git), affiche un résumé, sert la page sur
**http://localhost:8080** et l'ouvre dans le navigateur (variable `BROWSER` si elle existe, sinon le
navigateur du système ; en cas d'échec, ouvrir l'adresse à la main). Ctrl+C arrête le serveur.

Options :

| Option | Défaut | Rôle |
|--------|--------|------|
| `--zone <fichier>` | obligatoire | Zone ZFE : liste JSON de sommets `{ "lat", "lon" }` |
| `--gps <fichier>` | obligatoire | Trace : liste JSON de points `{ "id"?, "timestamp", "lat", "lon", "speed"? }` |
| `--accelerometer <fichier>` | aucun | CSV `timestamp,acc_x,acc_y,acc_z` (secondes Unix) |
| `--output <fichier>` | `viewer/replay.json` | Fichier de rejeu |
| `--level1-distance-m <n>` | 2000 | Distance d'approche du niveau 1 |
| `--level2-distance-m <n>` | 500 | Distance d'approche du niveau 2 (et état ZFE) |
| `--threshold <n>` | −2,5 | Seuil de freinage violent, m/s² |
| `--window-ms <n>` | 300 | Fenêtre de lissage de l'accéléromètre |
| `--refractory-ms <n>` | 2000 | Période réfractaire entre deux freinages |
| `--no-open` | — | Écrit le fichier sans servir la page |
| `--port <n>` | 8080 | Port du serveur local |

Codes de sortie : 0 succès ; 1 fichier d'entrée absent ou invalide (une ligne
`ERREUR : <fichier> : <problème>`, aucun fichier de rejeu écrit ni remplacé) ; 2 ligne de commande
invalide.

## Touches de la page

| Touche | Effet |
|--------|-------|
| Espace | Lecture / pause |
| 1, 2, 3 | Vitesse x1, x5, x20 (affichée en haut) |
| R | Retour au point 1, en pause ; HUD, ronds de la trace, marques et journal remis à zéro |

Aucune souris n'est nécessaire. Après un zoom avec les boutons + et −, la carte se déplace à la souris
(cliquer-glisser) ; recharger la page rend le cadrage de départ ; le coin bas droit reste vide pour la webcam.

## Ce que montre le HUD

- **Niveau d'alerte** : deux suivis du moteur sur la même zone, à 2 000 m et à 500 m. Niveau 3 dans
  la zone ; 2 en approche à 500 m ; 1 en approche à 2 000 m seulement ; 0 sinon. Badge vert
  « Hors ZFE » (0), orange « ZFE <distance> » (1 et 2), rouge « Dans la ZFE » (3) ; zone centrale
  « ZFE DANS <distance> » au niveau 2, « VOUS ÊTES EN ZFE » au niveau 3.
- **Distance** : « 450 m » (à 10 m près) sous 1 000 m, « 2,0 km » au-delà.
- **Vitesse** : champ `speed` de la trace, en m/s, converti en km/h par l'exporteur (× 3,6). Sans ce
  champ (jeu Lyon), « — km/h ». Aucune vitesse n'est calculée à partir des positions.
- **Freinages** : détectés par le moteur sur l'accéléromètre. Un freinage n'est placé sur le point GPS
  le plus proche dans le temps que si toutes les heures de la trace sont des dates-heures complètes
  (ISO 8601 avec fuseau) et s'il tombe dans la période du trajet ; sinon il figure seulement au
  journal et au résumé (cas du jeu Lyon, heures sans date). Un freinage placé laisse un anneau sombre
  autour du rond de son point, jusqu'à R.
- **Trace** : trait fin pointillé gris ; un rond par point GPS, gris tant que le point n'est pas
  atteint, puis de la couleur du badge de son niveau. Entre deux points, le marqueur glisse mais rien
  n'est décidé : le moteur décide aux points seulement.

## Données

- `data/lyon/` : jeu de l'énoncé (zone, trace de 5 points, accéléromètre). Point 3 en approche à
  environ 450 m du bord, point 4 dans la zone.
- `data/lyon-simule/truck_gps_1hz_simule.json` : trace **simulée**, générée par interpolation des
  5 points de l'énoncé ; ce ne sont pas des données réelles. Un point par seconde (582 points),
  90 km/h puis 50 km/h. Le moteur donne le niveau 1 à 1 992 m du bord, le niveau 2 à 491 m et
  l'entrée 8 m après le bord, contre 2 281 m après le bord avec les 5 points de l'énoncé (point 4).
- `data/lille/zfe-lille.json` : contour de l'EPCI (établissement public de coopération
  intercommunale) Métropole européenne de Lille (95 communes), téléchargé sur geo.api.gouv.fr
  (<https://geo.api.gouv.fr/epcis/200093201?format=geojson&geometry=contour>), données sous
  Licence Ouverte Etalab 2.0, converti au format du moteur. C'est un contour unique de 2 832 sommets,
  lu entier : le moteur n'accepte qu'un polygone, une zone en plusieurs morceaux est refusée.

> **Avertissement** : ce contour est un périmètre approché. La ZFE réelle de la MEL a ses propres
> règles (véhicules concernés, horaires) que la démonstration ne reproduit pas.

## Trace personnelle (Sensor Logger)

Les traces réelles restent dans `data-perso/`, ignoré par Git ; la CI échoue si un fichier y est suivi.
Pour convertir un export CSV de l'application Sensor Logger (dossier contenant `Location.csv` et
`Accelerometer.csv`) :

```bash
dotnet run scripts/convertir-sensorlogger.cs -- <dossier-export> data-perso/douai-lille
```

Le convertisseur écrit dans `data-perso/douai-lille/` : `gps.json` (heure ISO 8601 avec fuseau, vitesse
`speed` en m/s, points de précision au-delà de 50 m écartés), `accel.csv` (secondes Unix, même horloge
que le GPS) et une fausse `zone.json` de test, inutile ici (la zone est `data/lille/zfe-lille.json`).
Un export fictif sert aux tests : `tests/GmlEdge.Replay.Tests/data/sensorlogger-fictif/`.

## Moteur figé

`engine/GmlEdge.Core` est une copie du tag `v1.0-remise` du dépôt du POC ; `engine/VERSION.md` donne
le dépôt source, le commit et la somme de contrôle. **Le code de `engine/` n'est jamais modifié dans
ce dépôt** : un besoin de changement est noté dans `docs/decisions-en-attente.md`, fait dans le POC,
puis recopié. La CI échoue si la somme de contrôle ne correspond plus :

```bash
scripts/engine-checksum.sh --check
```

## Tests

```bash
dotnet test GmlEdge.Replay.slnx          # exporteur, dont les références Lyon et Lyon 1 Hz, et chaque cas d'erreur
node --test viewer/tests/*.test.mjs      # logique et messages de la page
```

Guide de validation complet : `specs/001-visionneuse-replay/quickstart.md`.
