# Décisions en attente

Choix non tranchés relevés par les agents (constitution, principe I). Chaque point décrit 2 ou 3
options avec leur coût, leur risque et leur effet sur la vidéo. Le point concerné reste bloqué jusqu'à
la décision de Nicolas ; le reste du lot avance.

Contexte commun : lecture du moteur `engine/GmlEdge.Core` (tag `v1.0-remise`) pendant
`/speckit-plan` de `specs/001-visionneuse-replay`, le 2026-12-26. Détails dans
`specs/001-visionneuse-replay/research.md`.

## D1 — ✅ tranché — Niveau d'alerte 0 à 3 (FR-002, FR-010b)

**Constat** : le moteur ne calcule aucun niveau d'alerte. Il donne un état (`Far`, `Approaching`,
`Inside`), un événement (`Approach`, `Entry`, `Exit`) et une distance au bord. La distance d'approche
est un paramètre choisi par l'appelant (500 m par défaut dans la CLI, interface en ligne de commande,
du POC).

| Option | Description | Coût | Risque | Effet sur la vidéo |
|--------|-------------|------|--------|--------------------|
| A | Traduction directe de l'état : `Far` → 0, `Approaching` → 2, `Inside` → 3 ; le niveau 1 n'apparaît jamais | Très faible | Aucun écart avec le moteur | 3 des 4 rendus de la Figure 3 ; Lyon : point 3 en niveau 2, point 4 en niveau 3 |
| B | Deux suivis du moteur avec deux distances d'approche : 1 000 m → niveau 1, 500 m → niveau 2 ; `Inside` → 3 ; sinon 0 | Faible (un second `ZoneMonitor`) | La distance de 1 000 m est un nouveau réglage à justifier | Les 4 rendus apparaissent sur Douai → Lille ; Lyon inchangé (point 2 à 2 712 m reste en niveau 0) |
| C | Ajouter le niveau d'alerte au moteur dans le POC, puis recopier `engine/` (principe III) | Élevé (nouvelle version du POC, tests, release) | Hors budget d'une demi-journée (principe XI) | Identique à A ou B |

**Conseil de l'agent** : B si les 4 rendus doivent apparaître dans la vidéo ; sinon A, plus simple.

**Décision de Nicolas (2026-12-26)** : B, avec 2 000 m pour le niveau 1 (Figure 3 de la copie :
« ZFE 2,0 km ») et 500 m pour le niveau 2. Ce sont deux appels au moteur avec son paramètre de distance
d'approche, pas une règle recodée ; les deux seuils sont des paramètres de l'exporteur, écrits dans
`replay.json` et dans le README.

## D2 — ✅ tranché — Vitesse affichée dans le HUD (FR-002, FR-010)

**Constat** : le moteur ne lit ni ne calcule aucune vitesse. La trace Lyon n'a pas de champ vitesse ;
la calculer donnerait environ 930 km/h entre les points 1 et 2 (2,6 km en 10 s) : les données de
l'énoncé ne sont pas réalistes sur ce point.

| Option | Description | Coût | Risque | Effet sur la vidéo |
|--------|-------------|------|--------|--------------------|
| A | Lire un champ `speed` (km/h) facultatif dans la trace ; s'il manque, le HUD affiche « — km/h » | Faible | Aucun calcul hors moteur | Lyon : « — km/h » ; Douai → Lille : vitesse réelle si le téléphone l'enregistre |
| B | Calculer la vitesse dans l'exporteur (distance Haversine du moteur ÷ écart de temps) | Faible | Règle de calcul hors moteur (principe II discutable) ; valeurs absurdes sur Lyon | Lyon : ~930 km/h à l'écran, à éviter devant le jury |
| C | Retirer la vitesse du HUD | Très faible | Écart avec FR-010 et la figure de la copie | HUD sans vitesse |

**Conseil de l'agent** : A.

**Décision de Nicolas (2026-12-26)** : A. Le champ vitesse facultatif sera rempli pour la trace
Lille (Sensor Logger fournit la vitesse GPS) ; pour Lyon, « — km/h » (données de l'énoncé fictives,
d'où les 930 km/h).

## D3 — ✅ tranché — Placer un freinage violent sur un point GPS (FR-002, FR-012)

**Constat** : le moteur date chaque freinage en temps Unix (Lyon : 2023-03-15T11:33:25Z) mais ne le
relie à aucun point GPS. La trace Lyon n'a que des heures sans date (« 08:00:20 ») : les deux horloges
ne peuvent pas être rapprochées.

| Option | Description | Coût | Risque | Effet sur la vidéo |
|--------|-------------|------|--------|--------------------|
| A | Rattacher le freinage au point GPS le plus proche dans le temps quand la trace a des horodatages date + heure complets ; sinon le freinage figure dans le journal et le résumé, sans marque sur la carte | Faible | Aucun lieu inventé | Lyon : freinage au journal seulement ; Douai → Lille : marque sur la carte |
| B | Recaler l'accéléromètre sur le début de la trace (première mesure = premier point) | Faible | Lieu du freinage inventé ; faux sur un vrai trajet | Lyon : marque sur la carte, mais à un endroit arbitraire |
| C | Ne jamais marquer les freinages sur la carte | Très faible | Écart avec FR-012 | Freinages au journal seulement |

**Conseil de l'agent** : A.

**Décision de Nicolas (2026-12-26)** : A.

## D4 — ✅ tranché — Ouverture de la page et chargement de `replay.json` (FR-008, FR-018)

**Constat** : une page ouverte depuis le disque (`file://`) ne peut pas lire `replay.json` avec les
navigateurs actuels, et la politique d'usage des tuiles OpenStreetMap demande un en-tête `Referer`
valide, absent en `file://`. De plus, le conteneur de développement tourne sur un serveur distant :
le navigateur est sur le poste de Nicolas.

| Option | Description | Coût | Risque | Effet sur la vidéo |
|--------|-------------|------|--------|--------------------|
| A | L'exporteur sert la page et `replay.json` sur `http://localhost:<port>` (serveur HTTP de la bibliothèque standard .NET, sans dépendance) et affiche l'adresse ; il ouvre le navigateur s'il en trouve un | Faible | Port à transférer depuis le conteneur (VS Code le fait) | Tuiles OSM servies normalement |
| B | L'exporteur écrit aussi `replay.js` (`window.REPLAY = …`) et la page s'ouvre en `file://` | Très faible | Tuiles OSM refusées ou bloquées faute de `Referer` | Risque de carte vide pendant l'enregistrement |
| C | Serveur externe (`python -m http.server`, `npx serve`) | Très faible | Dépendance de plus, deuxième commande (principe VII) | Identique à A |

**Conseil de l'agent** : A.

**Décision de Nicolas (2026-12-26)** : A (`http://localhost:8080`).

## D5 — ✅ tranché — Zone à plusieurs polygones (V4, FR-005)

**Constat** : le moteur n'accepte qu'un seul polygone, sous forme de liste `{ "lat", "lon" }`.
Le fichier fourni `data/lille/zfe-lille.json` est déjà un seul contour fermé de 2 832 sommets, que le
moteur lit sans erreur.

| Option | Description | Coût | Risque | Effet sur la vidéo |
|--------|-------------|------|--------|--------------------|
| A | Aucun code de choix du plus grand morceau : l'exporteur lit le format du moteur ; le README indique que la zone MEL fournie est un contour unique et d'où il vient | Nul | Une autre zone à plusieurs morceaux devra être préparée à la main | Aucun |
| B | L'exporteur lit aussi un GeoJSON `MultiPolygon`, garde le plus grand morceau et le signale (FR-005 tel quel) | Moyen (lecture GeoJSON, calcul d'aire, tests) | Code hors besoin actuel (principe XI) | Aucun avec les données fournies |

**Conseil de l'agent** : A, avec FR-005 ajusté en conséquence.

**Décision de Nicolas (2026-12-26)** : A ; FR-005 mis à jour.

## D6 — ✅ tranché — Unité de la vitesse et format de la trace Lille (suite de D2)

**Constat** : l'exporteur lit la trace au format du moteur (`[{ "timestamp", "lat", "lon" }, …]`).
Sensor Logger exporte dans son propre format (colonnes nommées autrement, temps en nanosecondes) et
donne la vitesse GPS en m/s. Il reste à fixer l'unité du champ vitesse et qui convertit l'export.

| Option | Description | Coût | Risque | Effet sur la vidéo |
|--------|-------------|------|--------|--------------------|
| A | Champ `speed` en m/s (unité du GPS et de Sensor Logger), affiché en km/h par l'exporteur (× 3,6) ; conversion de l'export Sensor Logger au format du moteur faite une fois par Nicolas, avec une commande `jq` donnée dans le README, résultat dans `data-perso/` | Faible | Une étape manuelle avant l'enregistrement, hors de la commande unique | Aucun |
| B | Champ `speedKmh` en km/h ; même conversion manuelle, qui fait aussi le × 3,6 | Faible | Même étape manuelle | Aucun |
| C | L'exporteur lit directement l'export Sensor Logger (nouvelle entrée) | Moyen (format à lire et à tester) | Code hors besoin minimal (principe XI) | Aucun ; une étape de moins |

**Conseil de l'agent** : A.

**Décision de Nicolas (2026-12-26)** : A pour l'unité : champ `speed` en m/s, affiché en km/h par
l'exporteur (× 3,6). Pas de `jq` : la conversion existe déjà en C# (`convertir.cs`, hors dépôt, qui
produit `gps.json` au format du moteur). Nicolas le copie dans `scripts/convertir-sensorlogger.cs` ;
seul ajout : le champ `speed` (m/s, tel que fourni par Sensor Logger). Sortie toujours dans
`data-perso/`. Commande documentée dans le README. Le badge qui suit le niveau d'alerte et le format
des distances (« 450 m » sous 1 000 m, « 2,0 km » au-delà) sont aussi validés.

## D7 — ✅ tranché — Heures sans date dans la trace Lille (suite de D3)

**Constat** : `scripts/convertir-sensorlogger.cs` écrit `"timestamp": "HH:mm:ss"` (heure locale, sans
date). Avec D3 = A, un freinage n'est placé sur la carte que si la trace a des dates-heures complètes :
sur la trace Lille, aucun freinage ne serait donc marqué sur la carte (journal et résumé seulement).
L'accéléromètre, lui, est daté en temps Unix (UTC, temps universel).

| Option | Description | Coût | Risque | Effet sur la vidéo |
|--------|-------------|------|--------|--------------------|
| A | Le convertisseur écrit la date-heure ISO 8601 avec décalage (`2026-12-26T12:53:20+01:00`) au lieu de « HH:mm:ss » ; le HUD et le journal affichent seulement l'heure | Très faible (une ligne) | Change le convertisseur au-delà du seul champ `speed` | Freinages marqués sur la carte au bon point |
| B | Garder « HH:mm:ss » | Nul | Aucun | Freinages au journal seulement, sur Lille comme sur Lyon |

**Conseil de l'agent** : A.

**Décision de Nicolas (2026-12-26)** : A, sous réserve que le moteur accepte l'ISO dans `timestamp`
(sinon : `timestamp` inchangé et champ facultatif `datetime` lu par l'exporteur seulement). Vérifié
dans `engine/` sans le modifier : `GpsTraceReader` garde `timestamp` comme texte « pour affichage »
et ne l'analyse jamais (`GpsReading.cs`) ; l'ISO est donc accepté. Simplification retenue : le
convertisseur écrit `timestamp` en ISO 8601 avec fuseau (`2026-12-26T12:53:20+01:00`), sans champ
`datetime`. Horloges vérifiées : GPS et accéléromètre viennent de la même colonne `time` de Sensor
Logger (nanosecondes Unix) ; sur un faux export, `12:53:20+01:00` = mesure `1766750000` (11:53:20 UTC).

## D8 — ✅ tranché — Tracé du trajet sur la carte (FR-008, FR-009)

**Constat** : la page dessine aujourd'hui le contour de la zone et le marqueur camion, mais pas la
trace. Entre deux points, le marqueur glisse en ligne droite alors que le HUD reste figé sur le
dernier point atteint (FR-009) : sans repère visible, le spectateur peut croire que le moteur décide
en continu. Proposition de Nicolas (2026-12-26, revue de la PR étape 2).

| Option | Description | Coût | Risque | Effet sur la vidéo |
|--------|-------------|------|--------|--------------------|
| A | Trace en trait fin pointillé (couleur `--encre` ou `--doux`) + petit rond à chaque point GPS ; affichage seul, aucune donnée nouvelle dans `replay.json` | Faible (une `L.polyline` et des `L.circleMarker` dans `app.js`) | Sur Lille (beaucoup de points), ronds serrés ; rayon à garder petit (3 à 4 px) | Montre que les décisions tombent aux points, pas entre eux |
| B | Option A, et le rond du point atteint prend la couleur du badge (vert, orange, rouge) | Faible + une mise à jour par point atteint | Couleur répétée avec le HUD ; reste sans animation (principe XII) | Lien visible entre la carte et le HUD |
| C | Pas de tracé (état actuel) | Nul | Malentendu possible sur « décision entre deux points » | Carte plus épurée |

**Conseil de l'agent** : A ; B seulement si le lien carte/HUD paraît utile à l'oral.

**Décision de Nicolas (2026-12-26)** : B. Trait fin pointillé gris pour toute la trace ; rond gris
pour les points pas encore atteints ; chaque point atteint prend la couleur du badge de son niveau
(vert, orange, rouge) et la garde. R remet tous les ronds en gris. Gris retenu par l'agent : `#6f6f6f`
(« discret » du thème nuit, déjà dans la constitution).

## D9 — ✅ tranché — Aspect de la marque de freinage sur la carte (FR-012, suite de D8)

**Constat** : FR-012 exige une marque sur la carte à chaque point auquel un freinage est rattaché,
gardée jusqu'à R, sans en fixer l'aspect. Depuis D8, chaque point porte déjà un rond de 4 px qui prend
la couleur de son niveau (vert, orange, rouge) : une marque rouge se confondrait avec les ronds
rouges dans la ZFE. La logique (quels points, quand) est faite et testée (`brakingMarks`) ; seul le
dessin attend.

| Option | Description | Coût | Risque | Effet sur la vidéo |
|--------|-------------|------|--------|--------------------|
| A | Anneau sombre `#16352a` (encre de la charte), rayon 9 px, sans remplissage, autour du rond du point | Très faible (`L.circleMarker`) | Discret sur fond de carte chargé | Distinct des ronds par la forme, pas par la couleur |
| B | Petit triangle d'avertissement avec « ! » (`divIcon` SVG), blanc bordé `#16352a`, posé au-dessus du point | Faible | Peut gêner le marqueur camion qui passe au même endroit | Lisible même zoomé loin |
| C | Rond du point agrandi (rayon 7 px) et bordé `#16352a`, couleur de niveau gardée | Très faible | Moins explicite qu'un pictogramme | Garde le lien couleur/niveau de D8 |

**Conseil de l'agent** : A (lisible, ne touche pas aux couleurs de D8, aucune animation).

**Décision de Nicolas (2026-12-26)** : A. Anneau `#16352a` de 9 px autour du rond du point, effacé
par R.
