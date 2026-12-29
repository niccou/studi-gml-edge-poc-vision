# Contrat : page de rejeu (clavier et écran)

## Clavier (FR-014)

| Touche | Effet |
|--------|-------|
| Espace | Lecture ↔ pause |
| 1, 2, 3 | Vitesse x1, x5, x20 ; la vitesse active est affichée |
| R | Retour au point 1, en pause, HUD, marques de freinage et journal vidés |
| Autre | Aucun effet |

Espace ne fait pas défiler la page. Aucune action du rejeu n'exige la souris.
La carte se déplace par cliquer-glisser, sans changer l'état du rejeu (FR-008b).

## Disposition (1920 × 1080)

| Zone de l'écran | Contenu |
|-----------------|---------|
| Gauche | HUD (affichage tête haute) : tablette `#2b2b2b`, écran `#121417` |
| Centre et droite | Carte OpenStreetMap cadrée sur la zone et tout le trajet, contour de la zone, trace (D8), marqueur camion, marques de freinage |
| Haut | Titre, légende des touches (FR-014b), vitesse de lecture active |
| Bas gauche | Journal des événements, logo GML (`assets/charte/logo-gml.svg`) |
| Bas droite | Vide : au moins 25 % de la largeur × 30 % de la hauteur (webcam, FR-015) ; attribution OSM et contrôles de zoom déplacés hors de cette zone |

## Trace (D8)

- Toute la trace en trait fin pointillé gris `#6f6f6f`, dessinée dès le chargement.
- Un petit rond à chaque point GPS : gris `#6f6f6f` tant que le point n'est pas atteint ; une fois
  atteint, couleur du badge de son niveau (`#2ecc71` niveau 0, `#f28c28` niveaux 1 et 2, `#e74c3c`
  niveau 3), gardée jusqu'à R. R remet tous les ronds en gris. Aucun rond entre deux points : le
  moteur décide aux points seulement.
- Freinage (D9) : anneau `#16352a` (encre de la charte), rayon 9 px, trait 2 px, sans remplissage,
  autour du rond de chaque point atteint auquel un freinage est rattaché ; gardé jusqu'à R.

## HUD

- Haut droite, mention `#a0a0a0` à 1 rem (contraste ≥ 7:1 sur `#121417`, FR-016b) : « calcul embarqué ».
- Vitesse : `speedKmh` arrondi à l'unité + « km/h », ou « — km/h » si `null` (Lyon).
- Badge et zone centrale : table « Rendu du HUD » de [data-model.md](../data-model.md).
- Bas, même mention (`#a0a0a0`, 1 rem) : « Score du trajet : à l'arrêt ». Aucune valeur de score.
- Aucun texte du HUD sous 1 rem ; l'unité « km/h » fait partie du texte de la vitesse (3 rem).
- Couleurs : badge vert `#2ecc71` / texte `#0f2a18`, orange `#f28c28` / `#1a1a1a`, rouge `#e74c3c` /
  blanc ; zone centrale niveau 2 fond `#1f1a12`, niveau 3 fond `#2a1414` ; texte `#bdbdbd`.
- Aucune transition, animation ni clignotement CSS dans le HUD (principe XII).

## Cadre de la page

Variables du `:root` de `assets/charte/charte-gml.css` seulement (encre `#16352a`, accent `#1f7a4d`,
orange `#d97706`, texte `#33443d`, texte secondaire `#5d6d66`, trait `#d5ded9`, fond `#ffffff`) ;
police `Segoe UI, system-ui`. Le reste de ce fichier n'est pas importé.

## Messages d'erreur (FR-017, cas limites)

| Cas | Message affiché à la place de la carte |
|-----|-----------------------------------------|
| `replay.json` absent (404) | « Fichier de rejeu introuvable. » + commande de régénération |
| Autre échec HTTP ou réseau | « Fichier de rejeu inaccessible : <détail>. » + commande |
| Vide ou JSON invalide | « Fichier de rejeu illisible : <détail>. » + commande |
| Version inconnue | « Version de format inconnue : <n> (attendue : 1). » + commande |
| Champ manquant ou invalide | « Fichier de rejeu invalide : <champ> <problème>. » + commande |
| Tuiles indisponibles | Bandeau « Fond de carte indisponible » ; zone, marqueur, HUD et journal restent affichés |

Les textes d'erreur sont produits par `viewer/js/replay-model.js` (testés, principe V) ;
`app.js` ne fait que les afficher.

## Journal (FR-013)

Une ligne par événement, à l'heure du point (`time`, partie « HH:mm:ss » seulement) : changement de `zfeState`, changement de
`alertLevel`, freinage violent ; à la fin, une ligne de résumé (points, durée, freinages).
