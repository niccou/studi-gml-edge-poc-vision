# Guide de validation : visionneuse de trajet carte + HUD

Scénarios à dérouler pour prouver que la fonctionnalité marche de bout en bout. Formats et règles :
[contracts/](./contracts/) et [data-model.md](./data-model.md). Les points D1 à D5 renvoient à
`docs/decisions-en-attente.md`.

## Prérequis

- SDK (kit de développement) .NET 10 et Node.js LTS (déjà dans le conteneur de développement).
- Navigateur récent sur le poste ; depuis le conteneur distant, le port 8080 transféré par VS Code.
- Accès réseau aux tuiles OpenStreetMap.

## 1. Contrôles et tests automatisés

```bash
scripts/engine-checksum.sh --check     # OK : engine/GmlEdge.Core inchangé
git ls-files -- data-perso             # aucune ligne
dotnet test GmlEdge.Replay.slnx        # tous les tests passent, dont la référence Lyon
node --test viewer/tests/*.test.mjs    # tous les tests de la page passent
```

## 2. Scénario Lyon (User Story 1, SC-001, SC-002)

```bash
dotnet run --project src/GmlEdge.Replay -- \
  --zone data/lyon/lyon_polygon.json --gps data/lyon/truck_gps.json \
  --accelerometer data/lyon/accelerometer_data.csv
```

Attendu :

- Console : `viewer/replay.json` écrit, 5 points, 40 s, OUT 2 / APPROACH 1 / IN 2, 1 freinage sans
  point (trace sans date), accéléromètre présent, seuils 2 000 m et 500 m, puis l'adresse
  `http://localhost:8080/`.
- Page ouverte, cadrée sur le polygone, en pause, badge vert « Hors ZFE ».
- HUD : « — km/h » sur tout le trajet (données Lyon sans vitesse).
- Espace : le marqueur glisse ; points 1 et 2 (5 116 m et 2 712 m) en niveau 0, badge vert ; au
  point 3, badge orange « ZFE 450 m » et zone centrale « ZFE DANS 450 m » (niveau 2) ; au point 4,
  badge rouge et « VOUS ÊTES EN ZFE » / « Entrée enregistrée · conduisez normalement » (niveau 3) ;
  une ligne de journal à chaque changement.
- Le freinage figure au journal et au résumé, sans marque sur la carte (D3).

## 3. Pilotage clavier (User Story 2, SC-003)

Sans toucher la souris : Espace (lecture, pause), 3 (x20 affiché), 2 (x5), 1 (x1), R (retour au
point 1, en pause, journal vide). Une autre touche, par exemple A, ne fait rien. Coin bas droit vide :
aucun élément, attribution ni bouton de zoom.

## 4. Zone MEL et trace Douai → Lille (User Story 3)

```bash
dotnet run --project src/GmlEdge.Replay -- \
  --zone data/lille/zfe-lille.json --gps data-perso/douai-lille/gps.json \
  [--accelerometer data-perso/douai-lille/accel.csv]
```

La trace `data-perso/douai-lille/gps.json` est préparée au préalable depuis l'export Sensor Logger avec
`scripts/convertir-sensorlogger.cs` (commande dans le README) ; elle contient `speed` en m/s et des
heures ISO 8601 avec fuseau (D7).

Attendu : zone lue en entier (2 832 sommets, D5) ; vitesse réelle dans le HUD ; à l'approche, badge
orange « ZFE 2,0 km » (niveau 1), puis zone centrale « ZFE DANS … m » sous 500 m (niveau 2), puis
« VOUS ÊTES EN ZFE » (niveau 3) ; freinages marqués sur la carte au point le plus proche dans le temps ;
en x20, un trajet d'une heure dure 3 minutes au plus (SC-006) ; sans accéléromètre, le résumé dit
« accéléromètre absent ». `git status` ne montre ni `data-perso/` ni
`viewer/replay.json`.

## 5. Erreurs (User Story 4, SC-004)

```bash
dotnet run --project src/GmlEdge.Replay -- --zone absent.json --gps data/lyon/truck_gps.json --no-open
echo $?                                # 1, message « ERREUR : absent.json : fichier introuvable »
```

Page : renommer `viewer/replay.json`, recharger → message « Fichier de rejeu introuvable » et la
commande de régénération, jamais un écran blanc. La liste complète des cas est couverte par les tests
de l'étape 1.

## 6. Hors réseau

Couper le réseau, recharger la page : bandeau « Fond de carte indisponible » ; contour, marqueur, HUD
et journal restent affichés.
