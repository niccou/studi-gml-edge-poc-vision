# Feature Specification: Visionneuse de trajet carte + HUD

**Feature Branch**: `001-visionneuse-replay`

**Created**: 2026-12-26

**Status**: Draft

**Input**: User description: "Je veux une visionneuse qui rejoue un trajet de camion sur une carte
OpenStreetMap avec le HUD de la tablette sur le côté, pour la vidéo de démo du POC Edge (bloc 2).
Deux parties : (1) un exporteur console .NET 10 qui lit une zone ZFE, une trace GPS et en option un
CSV accéléromètre, appelle GmlEdge.Core (moteur du POC) et écrit replay.json (zone, points avec heure,
position, vitesse, état ZFE OUT/APPROACH/IN, niveau d'alerte 0 à 3, distance au bord en mètres,
freinage violent oui/non, résumé) ; (2) une page HTML statique avec Leaflet copié dans le dépôt (pas
de CDN) qui charge replay.json, se cadre sur la zone, dessine le polygone, fait avancer un marqueur
camion, montre à gauche un HUD (vitesse, badge ZFE vert/orange/rouge avec pictogramme et texte, zone
centrale d'alerte « Sortez dans 500 m » ou « Vous êtes en ZFE »), marque les freinages sur la carte et
tient un petit journal des événements. Pilotage clavier : Espace lecture/pause, 1/2/3 vitesse
x1/x5/x20, R recommencer. Attribution OpenStreetMap visible. Couleurs du cadre : charte GML style
Forêt (fournie). Coin bas droit vide. Doit marcher avec les données Lyon de l'énoncé (point 3 en
approche à environ 450 m, point 4 dans la zone) et avec la zone de la Métropole européenne de Lille et
une trace Douai vers Lille. La zone de Lille peut compter plusieurs polygones et beaucoup de sommets
(point V4 : vérifier que GmlEdge.Core l'accepte, sinon prendre le plus grand morceau et le dire). Les
traces GPS personnelles restent dans data-perso/, jamais commitées."

Sigles utilisés : HUD (affichage tête haute, *Head-Up Display*) ; POC (preuve de concept, *Proof Of
Concept*) ; ZFE (zone à faibles émissions) ; GPS (*Global Positioning System*) ; CSV (valeurs séparées
par des virgules, *Comma-Separated Values*) ; JSON (*JavaScript Object Notation*) ; CDN (réseau de
diffusion de contenu, *Content Delivery Network*) ; MEL (Métropole européenne de Lille) ; CI
(intégration continue).

## Clarifications

### Session 2026-12-26

- Q : Entre deux points, le marqueur saute-t-il ou glisse-t-il ? → R : il glisse en ligne droite ;
  le HUD reste figé sur le dernier point atteint ; aucune décision n'est calculée entre deux points.
- Q : Quel texte d'approche ? → R : badge « ZFE 450 m » et zone centrale « ZFE DANS 450 m », avec la
  distance au bord donnée par le moteur, arrondie à 10 m ; jamais « Sortez dans … », le moteur ne
  connaît pas les routes.
- Q : Comment le niveau d'alerte 0 à 3 se voit-il ? → R : les 4 rendus de la Figure 3 de la copie.
- Q : Mentions fixes du HUD ? → R : « calcul embarqué » en haut à droite, « Score du trajet : à
  l'arrêt » en bas ; aucun score affiché pendant le roulage.
- Q : Couleurs ? → R : thème nuit des figures de la copie pour le HUD ; charte Forêt (variables
  `:root` de `assets/charte/charte-gml.css` seulement) pour le cadre de la page.

### Session 2026-12-26 (décisions du plan, `docs/decisions-en-attente.md`)

- D1 : le niveau d'alerte vient de deux appels au moteur, chacun avec sa distance d'approche :
  2 000 m pour le niveau 1 (Figure 3 : « ZFE 2,0 km »), 500 m pour le niveau 2 ; dans la zone :
  niveau 3 ; sinon 0. Les deux seuils sont des paramètres de l'exporteur, écrits dans `replay.json`
  et dans le README.
- D2 : vitesse lue dans un champ facultatif de la trace (rempli pour la trace Lille, fournie par
  Sensor Logger) ; sans ce champ, « — km/h » (cas de Lyon, données fictives).
- D3 : un freinage est rattaché au point GPS le plus proche dans le temps quand la trace a des
  horodatages date + heure complets ; sinon il figure seulement dans le journal et le résumé.
- D4 : l'exporteur sert la page sur `http://localhost:8080`.
- D5 : le moteur n'accepte qu'un polygone ; la zone MEL fournie est un contour unique ; aucun choix
  automatique du plus grand morceau.
- D6 : champ `speed` de la trace en m/s, converti en km/h par l'exporteur (× 3,6). La trace Lille est
  produite par `scripts/convertir-sensorlogger.cs` (conversion C# existante de Nicolas, à laquelle on
  ajoute seulement `speed`), toujours dans `data-perso/` ; commande documentée dans le README.
- Validés : badge qui suit le niveau d'alerte ; distances « 450 m » sous 1 000 m, « 2,0 km » au-delà.
- D7 : le convertisseur écrit l'heure de chaque point en ISO 8601 avec fuseau dans `timestamp` (le
  moteur garde ce champ comme texte) ; les freinages de la trace Lille peuvent donc être placés. Le
  HUD et le journal n'affichent que l'heure (« HH:mm:ss »).

## User Scenarios & Testing *(mandatory)*

Acteur principal : Nicolas, qui enregistre la vidéo de démonstration du POC Edge devant sa webcam.
Spectateur : le jury Studi, qui regarde la vidéo.

### User Story 1 - Rejouer le scénario Lyon de l'énoncé (Priority: P1)

Nicolas lance une seule commande. Le fichier de rejeu est produit à partir de la zone et de la trace
Lyon de l'énoncé, puis la page s'ouvre, cadrée sur la zone et le trajet. Il appuie sur Espace : le camion avance,
le HUD à gauche montre la vitesse, le badge ZFE passe du vert (dehors) à l'orange (approche) au
point 3, puis au rouge (dans la zone) au point 4, avec le message d'alerte central correspondant.

**Why this priority** : c'est le scénario que le jury connaît ; il prouve à lui seul que la visionneuse
montre les décisions réelles du moteur. Sans lui, pas de vidéo.

**Independent Test** : lancer la commande unique sur les données Lyon, appuyer sur Espace et vérifier
l'état affiché aux points 3 et 4.

**Acceptance Scenarios** :

1. **Given** les données Lyon de l'énoncé, **When** Nicolas lance la commande unique, **Then** le
   fichier de rejeu est écrit et la page s'ouvre cadrée sur le contour de la zone et l'ensemble du trajet,
   lecture en pause.
2. **Given** la page ouverte, **When** le marqueur atteint le point 3, **Then** le badge est orange
   et affiche « ZFE 450 m » ; si le niveau d'alerte est 2, la zone centrale affiche « ZFE DANS
   450 m » ; la distance est celle du moteur, arrondie à 10 m.
3. **Given** la lecture en cours, **When** le marqueur atteint le point 4, **Then** le badge est rouge
   et la zone centrale, rouge et fixe, affiche « VOUS ÊTES EN ZFE » avec le sous-titre « Entrée
   enregistrée · conduisez normalement ».
4. **Given** la lecture en cours, **When** l'état ZFE ou le niveau d'alerte change, **Then** une ligne
   horodatée s'ajoute au journal des événements.

---

### User Story 2 - Piloter la démonstration au clavier (Priority: P1)

Pendant l'enregistrement, Nicolas pilote tout au clavier, sans jamais toucher la souris : Espace pour
lancer ou mettre en pause, 1, 2 et 3 pour la vitesse x1, x5 et x20, R pour recommencer depuis le
début. Le coin bas droit reste libre pour l'incrustation de sa webcam.

**Why this priority** : la vidéo se tourne d'une traite ; un clic visible ou une webcam qui masque le
HUD rend la prise inutilisable.

**Independent Test** : sur n'importe quel fichier de rejeu valide, enchaîner les touches et observer
l'effet de chacune, sans souris.

**Acceptance Scenarios** :

1. **Given** la lecture en pause, **When** Nicolas appuie sur Espace, **Then** la lecture démarre ; un
   nouvel appui la met en pause.
2. **Given** la lecture en cours à x1, **When** il appuie sur 3, **Then** le trajet avance 20 fois plus
   vite ; 2 donne x5, 1 revient à x1 ; la vitesse active est visible à l'écran.
3. **Given** une lecture en cours ou terminée, **When** il appuie sur R, **Then** le marqueur revient
   au premier point, le HUD, les marques de freinage et le journal sont remis à zéro et la lecture est
   en pause.
4. **Given** la page ouverte, **When** on observe le coin bas droit, **Then** aucun élément (HUD,
   journal, attribution, contrôle de carte, logo) n'y est placé.

---

### User Story 3 - Rejouer un trajet réel Douai → Lille dans la ZFE de la MEL (Priority: P2)

Nicolas rejoue une trace réelle Douai → Lille, conservée dans `data-perso/`, contre la zone de la
Métropole européenne de Lille. Si la trace est accompagnée d'un fichier accéléromètre, les freinages
violents détectés par le moteur apparaissent sur la carte et dans le journal.

**Why this priority** : montre que le POC tient sur un vrai trajet et une vraie zone, au-delà de
l'exemple de l'énoncé ; utile pour la vidéo mais non indispensable.

**Independent Test** : lancer la commande unique avec la zone MEL et la trace Douai → Lille, rejouer
en x20 et vérifier l'entrée dans la zone et les marques de freinage.

**Acceptance Scenarios** :

1. **Given** la zone MEL fournie (contour unique de 2 832 sommets), **When** l'exporteur la lit,
   **Then** le moteur l'accepte entière, sans simplification, et le résumé l'indique.
2. **Given** une trace horodatée en date + heure avec fichier accéléromètre, **When** le moteur
   signale un freinage violent, **Then** la carte porte une marque au point GPS le plus proche dans le
   temps et le journal une ligne horodatée ; si la trace n'a que des heures sans date (Lyon), le
   freinage figure seulement au journal et au résumé.
3. **Given** une trace sans fichier accéléromètre, **When** l'exporteur s'exécute, **Then** il produit
   quand même le fichier de rejeu, sans freinage, et le résumé indique que l'accéléromètre était absent.
4. **Given** un fichier placé sous `data-perso/`, **When** on consulte l'état du dépôt Git, **Then** ce
   fichier n'apparaît pas comme suivi, et la CI échoue si un tel fichier est suivi.

---

### User Story 4 - Recevoir un message clair en cas de fichier absent ou invalide (Priority: P2)

Si un fichier d'entrée manque ou est mal formé, l'exporteur l'explique et s'arrête proprement. Si le
fichier de rejeu manque ou est invalide, la page affiche un message lisible au lieu d'un écran blanc.

**Why this priority** : principe V de la constitution (zéro plantage) ; une erreur pendant la
préparation doit se corriger en quelques secondes.

**Independent Test** : lancer l'exporteur et la page avec chacun des fichiers fautifs listés dans les
cas limites et lire le message obtenu.

**Acceptance Scenarios** :

1. **Given** un chemin de zone ou de trace inexistant, **When** l'exporteur s'exécute, **Then** il
   affiche quel fichier manque, n'écrit pas de fichier de rejeu partiel et se termine avec un code
   d'échec.
2. **Given** un fichier de rejeu absent, vide ou mal formé, **When** la page s'ouvre, **Then** elle
   affiche un message qui nomme le problème et la commande pour régénérer le fichier.

---

### Edge Cases

- Zone absente, vide, mal formée ou sans polygone exploitable : message de l'exporteur, aucun fichier
  de rejeu écrit.
- Zone à très nombreux sommets (MEL) : lue entière (User Story 3, scénario 1). Zone à plusieurs
  polygones (format autre que celui du moteur) : refusée avec un message, comme une zone mal formée.
- Freinage hors de la période couverte par la trace : non rattaché à un point, il figure au journal et
  au résumé.
- Trace absente, vide, avec moins de deux points ou mal formée : message de l'exporteur.
- Point de trace aux coordonnées invalides ou à l'heure manquante : l'exporteur s'arrête et nomme le
  point fautif (numéro de ligne ou rang).
- Fichier accéléromètre fourni mais illisible : message de l'exporteur, arrêt (on ne masque pas une
  entrée que Nicolas a explicitement demandée).
- Fichier de rejeu absent, vide, mal formé ou d'une version de format inconnue : message dans la page.
- Tuiles de carte indisponibles (pas de réseau) : la zone, le marqueur, le HUD et le journal restent
  affichés sur fond neutre, et un message indique que le fond de carte est indisponible.
- Fin du trajet atteinte : la lecture s'arrête sur le dernier point ; R permet de recommencer.
- Touche autre que Espace, 1, 2, 3 ou R : sans effet.
- Lecture en pause ou marqueur entre deux points : le HUD montre les valeurs du dernier point atteint,
  jamais une valeur intermédiaire.
- État ZFE et niveau d'alerte discordants (par exemple IN avec un niveau inférieur à 3) : la page
  affiche chacun tel que le moteur l'a donné, sans les réconcilier.
- Trace sans champ vitesse (Lyon) : le HUD affiche « — km/h ».

## Requirements *(mandatory)*

### Functional Requirements

**Exporteur**

- **FR-001** : L'exporteur DOIT lire une zone ZFE, une trace GPS et, en option, un fichier
  accéléromètre, puis écrire un fichier de rejeu `replay.json`.
- **FR-002** : Pour chaque point de la trace, l'exporteur DOIT inscrire dans le fichier de rejeu
  l'heure, la position, la vitesse si la trace la fournit, l'état ZFE (OUT, APPROACH ou IN), le
  niveau d'alerte (0 à 3), la distance au bord de la zone en mètres et l'indicateur de freinage violent
  (oui ou non).
- **FR-003** : L'état ZFE, la distance au bord, le niveau d'alerte et le freinage violent DOIVENT être
  ceux calculés par le moteur `GmlEdge.Core` ; l'exporteur ne les calcule ni ne les corrige
  (constitution, principe II). Le niveau d'alerte résulte de deux suivis du moteur, avec deux
  distances d'approche paramétrables (défauts : 2 000 m et 500 m) : niveau 3 si le moteur place le
  point dans la zone ; niveau 2 s'il est en approche à 500 m ; niveau 1 s'il est en approche à
  2 000 m seulement ; niveau 0 sinon. L'état ZFE est celui du suivi à 500 m.
- **FR-003b** : La vitesse DOIT venir de la trace (champ `speed`, en m/s), jamais d'un calcul de
  l'exporteur ni de la page ; l'exporteur la convertit seulement en km/h (× 3,6). Sans vitesse dans la
  trace, le point n'en a pas.
- **FR-003c** : Un freinage violent DOIT être rattaché au point GPS le plus proche dans le temps
  seulement si la trace porte des horodatages date + heure complets et si le freinage tombe dans la
  période qu'elle couvre ; sinon il reste sans point.
- **FR-003d** : `scripts/convertir-sensorlogger.cs` DOIT produire la trace au format du moteur avec le
  champ `speed` (m/s, tel que fourni par Sensor Logger), toujours sous `data-perso/` ; le README DOIT
  donner la commande.
- **FR-004** : Le fichier de rejeu DOIT contenir la zone telle qu'elle a été transmise au moteur, les
  réglages transmis au moteur (dont les deux distances d'approche) et un résumé : nombre de points,
  durée du trajet, nombre de points par état ZFE, nombre de freinages violents, nombre de freinages
  sans point, présence ou absence de l'accéléromètre.
- **FR-005** : L'exporteur DOIT lire la zone au format du moteur, qui n'accepte qu'un polygone
  (vérification V4 faite : la zone MEL fournie est un contour unique de 2 832 sommets, lu entier). Une
  zone dans un autre format, dont un ensemble de plusieurs polygones, DOIT être refusée avec un message
  (FR-006). Le README DOIT indiquer que la zone MEL fournie est un contour unique, sa source et sa
  licence, et que le moteur n'accepte qu'un polygone.
- **FR-006** : En cas de fichier d'entrée absent ou invalide, l'exporteur DOIT afficher un message qui
  nomme le fichier et le problème, ne laisser aucun fichier de rejeu partiel et se terminer avec un
  code d'échec, sans trace d'exception non gérée.
- **FR-007** : Chaque comportement de l'exporteur DOIT être couvert par un test automatisé, dont le
  test de référence Lyon (point 3 en approche à environ 450 m du bord, point 4 dans la zone) et chaque
  cas d'erreur de FR-006 (constitution, principes V et VI).

**Page de rejeu**

- **FR-008** : La page DOIT charger le fichier de rejeu, se cadrer sur l'ensemble zone + trajet (tous
  les sommets et tous les points) et dessiner le contour de la zone
  sur une carte OpenStreetMap dont l'attribution reste visible en permanence.
- **FR-008b** (ajout du 2026-12-29, demande de Nicolas) : La carte DOIT pouvoir être déplacée par
  cliquer-glisser, sans changer l'état du rejeu ; recharger la page rend le cadrage de départ.
- **FR-009** : La page DOIT faire avancer un marqueur camion le long de la trace, dans l'ordre des
  heures des points, à la vitesse de lecture choisie. Entre deux points, le marqueur glisse en ligne
  droite de l'un à l'autre. Le HUD reste figé sur les valeurs du dernier point atteint jusqu'à
  l'arrivée au point suivant ; aucune décision n'est calculée ni interpolée entre deux points.
- **FR-010** : Un HUD placé à gauche DOIT afficher la vitesse du point courant (« — km/h » sans
  vitesse) et un badge ZFE qui suit le niveau d'alerte en combinant couleur, pictogramme et texte :
  vert « Hors ZFE » au niveau 0, orange « ZFE <distance> » aux niveaux 1 et 2, rouge « Dans la ZFE »
  au niveau 3. En approche de niveau 2, la zone centrale affiche « ZFE DANS <distance> ». La distance
  est la distance au bord donnée par le moteur, écrite « 450 m » (arrondie à 10 m) sous 1 000 m et
  « 2,0 km » (arrondie à 0,1 km) à partir de 1 000 m. Le HUD NE DOIT JAMAIS afficher de consigne
  d'itinéraire du type « Sortez dans … » : le moteur ne connaît pas les routes.
- **FR-010b** : La zone centrale d'alerte DOIT suivre le niveau d'alerte donné par le moteur, selon
  les 4 rendus de la Figure 3 de la copie :

  | Niveau | Badge | Zone centrale |
  |--------|-------|---------------|
  | 0 | vert « Hors ZFE » | vide |
  | 1 | orange, par exemple « ZFE 2,0 km » | vide |
  | 2 | orange, par exemple « ZFE 450 m » | orange (fond `#1f1a12`), texte « ZFE DANS 450 m » (FR-010) |
  | 3 | rouge « Dans la ZFE » | rouge fixe (fond `#2a1414`), « VOUS ÊTES EN ZFE », sous-titre « Entrée enregistrée · conduisez normalement » |

- **FR-010c** : Le HUD DOIT porter deux mentions fixes et discrètes : « calcul embarqué » en haut à
  droite et « Score du trajet : à l'arrêt » en bas. Aucune valeur de score NE DOIT être affichée
  pendant le roulage.
- **FR-011** : La page DOIT afficher exclusivement les valeurs du fichier de rejeu ; elle ne déduit
  aucun état, distance, niveau d'alerte ni freinage (constitution, principe II).
- **FR-012** : Chaque point auquel un freinage violent est rattaché (FR-003c) DOIT laisser une marque
  sur la carte, qui reste jusqu'à la remise à zéro.
- **FR-013** : Un journal des événements DOIT ajouter une ligne horodatée à chaque changement d'état
  ZFE, à chaque changement de niveau d'alerte et à chaque freinage violent, et une ligne de résumé à la
  fin du trajet.
- **FR-014** : Le clavier DOIT suffire : Espace lance ou met en pause, 1, 2 et 3 règlent la vitesse à
  x1, x5 et x20, R remet le rejeu au premier point, en pause, HUD, marques et journal vidés.
- **FR-014b** : L'en-tête de la page DOIT afficher en permanence la légende de ces touches, lisible en
  vidéo (décision de Nicolas du 2026-12-29).
- **FR-015** : Le coin bas droit de l'écran DOIT rester vide de tout élément, pour l'incrustation de la
  webcam.
- **FR-016** : Le cadre de la page (fond, titres, journal, boutons) DOIT suivre la charte GML, style
  Forêt, en reprenant seulement les variables de couleur du `:root` de `assets/charte/charte-gml.css`
  (encre `#16352a`, accent `#1f7a4d`, orange `#d97706`, texte `#33443d`, texte secondaire `#5d6d66`,
  trait `#d5ded9`, fond `#ffffff`), police Segoe UI, system-ui, logo GML en bas à gauche
  (constitution, principe XII).
- **FR-016b** : Le HUD DOIT suivre le thème nuit des figures 2 et 3 de la copie : cadre de la
  tablette `#2b2b2b`, écran `#121417`, texte `#bdbdbd`, texte discret `#6f6f6f` ; badge vert `#2ecc71`
  (texte `#0f2a18`), orange `#f28c28` (texte `#1a1a1a`), rouge `#e74c3c` (texte blanc). Aucun
  élément NE DOIT clignoter ni s'animer pour attirer l'œil (constitution, principe XII).
  Lisibilité en vidéo (décision de Nicolas du 2026-12-26) : les mentions « calcul embarqué » et
  « Score du trajet : à l'arrêt » DOIVENT être en `#a0a0a0` (contraste ≥ 7:1 sur `#121417`) et à
  1 rem minimum, tout en restant plus petites et plus pâles que la vitesse et le badge ; aucun texte
  du HUD, unité « km/h » comprise, NE DOIT être sous 1 rem.
- **FR-017** : Si le fichier de rejeu est absent ou invalide, la page DOIT afficher un message lisible
  qui nomme le problème et la commande pour le régénérer, jamais un écran blanc.

**Lancement et données**

- **FR-018** : Une commande unique DOIT produire le fichier de rejeu puis servir la page sur
  `http://localhost:8080` et l'ouvrir dans le navigateur quand c'est possible ; le README
  DOIT décrire comment l'exécuter sur une machine propre.
- **FR-019** : Le jeu Lyon de l'énoncé (`data/lyon/`) et la zone MEL (`data/lille/zfe-lille.json`)
  DOIVENT pouvoir être rejoués ; la trace Douai → Lille, personnelle, DOIT rester dans `data-perso/`,
  ignoré par Git, et la CI DOIT échouer si un fichier y est suivi (constitution, principe IV).
- **FR-020** (ajout du 2026-12-26, décision de Nicolas) : La visionneuse DOIT pouvoir être publiée sur
  GitHub Pages avec deux rejeux de démonstration, Lyon (`data/lyon/`) et Lille fictif (export Sensor
  Logger fictif des tests), choisis par `?replay=lyon|lille-fictif` ; sans paramètre, la page charge le
  `replay.json` local, sinon Lyon. Tous les chemins de la page sont relatifs, le serveur local marche
  comme avant. La publication DOIT échouer si un fichier de `data-perso/` (ou le `replay.json` local)
  se retrouve dans le site publié : la trace réelle n'est jamais publiée. Pages est activé par Nicolas
  (source « GitHub Actions »).
  Ajout du 2026-12-26 (décision de Nicolas) : un troisième rejeu, Lyon à 1 Hz (`?replay=lyon-1hz`),
  construit depuis la trace **simulée** `data/lyon-simule/` (interpolation des 5 points de l'énoncé,
  pas des données réelles) avec la zone de Lyon. Il montre qu'à 1 Hz le moteur détecte l'entrée à la
  frontière (niveau 1 au rang 134, niveau 2 au rang 204, entrée au rang 243, 8 m après le bord). Un
  seul camion par carte : les rejeux se jouent l'un après l'autre.
  Ajout du 2026-12-29 (décision de Nicolas) : un quatrième rejeu, Lyon avec le périmètre officiel de la
  ZFE (`?replay=lyon-reel`, `data/lyon-reel/`, Licence Ouverte 2.0) et la même trace simulée. Celle-ci
  ne suit pas les routes et coupe le bord réel 5 fois (3 entrées, 2 sorties). La zone de l'énoncé reste
  inchangée.

### Key Entities

- **Zone ZFE** : un polygone (liste de sommets latitude/longitude) et un nom.
- **Trace GPS** : suite ordonnée de points horodatés avec latitude, longitude et, si disponible,
  vitesse.
- **Mesures accéléromètre** (optionnelles) : suite horodatée de mesures ; le moteur en tire les
  freinages violents, rattachés à un point selon FR-003c.
- **Point de rejeu** : heure, position, vitesse, état ZFE, niveau d'alerte, distance au bord, freinage
  violent ; tous les champs de décision viennent du moteur.
- **Fichier de rejeu** : version du format, zone, liste des points de rejeu, résumé.
- **Événement du journal** : heure, type (changement d'état, changement d'alerte, freinage, fin), texte
  affiché.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001** : Sur une machine propre, en suivant uniquement le README, Nicolas obtient la page Lyon
  prête à rejouer avec une seule commande de lancement, sans étape manuelle supplémentaire.
- **SC-002** : Sur le scénario Lyon, le point 3 s'affiche en approche avec une distance au bord
  comprise entre 405 et 495 m, et le point 4 s'affiche dans la zone ; le test de référence le vérifie à
  chaque exécution de la CI.
- **SC-003** : Une prise complète de la démonstration (Lyon, puis Douai → Lille en x20) se fait sans
  aucun clic de souris.
- **SC-004** : 100 % des cas d'erreur listés dans les cas limites produisent un message lisible ;
  aucun ne donne un écran blanc ni une exception non gérée.
- **SC-005** : Chaque changement d'état ZFE ou de niveau d'alerte est visible dans le HUD (badge ou
  zone centrale) et dans le journal au moment où le
  marqueur atteint le point concerné, à toutes les vitesses de lecture.
- **SC-006** : Un trajet d'une heure se rejoue en x20 en 3 minutes au plus.
- **SC-007** : Aucune trace GPS personnelle n'apparaît dans l'historique Git du dépôt.
- **SC-008** : Sur toute la prise, aucun texte du HUD ne donne de consigne d'itinéraire, aucune valeur
  de score n'apparaît pendant le roulage et aucun élément ne clignote.

## Assumptions

- Les données Lyon de l'énoncé sont versionnées dans `data/lyon/` et la zone MEL dans
  `data/lille/zfe-lille.json` (constitution, principe IV) ; la source et la licence de la zone MEL sont
  citées dans le README.
- La zone MEL est le contour de l'EPCI (établissement public de coopération intercommunale)
  Métropole européenne de Lille (95 communes), téléchargé sur geo.api.gouv.fr
  (`https://geo.api.gouv.fr/epcis/200093201?format=geojson&geometry=contour`), sous Licence Ouverte
  Etalab 2.0. C'est un périmètre approché : la ZFE réelle de la MEL a ses propres règles (véhicules,
  horaires), que la visionneuse ne traite pas.
- La charte GML style Forêt est fournie dans `assets/charte/` ; ses couleurs et celles du thème nuit du
  HUD sont fixées par la constitution (principe XII).
- Les formats d'entrée (zone, trace, accéléromètre) sont ceux que `GmlEdge.Core` sait lire ; le choix
  précis est fixé au plan, par Nicolas.
- La vitesse affichée vient de la trace, jamais d'un calcul (FR-003b).
- L'arrondi à 10 m de la distance est une mise en forme de l'affichage, pas une décision : il ne
  change ni l'état ni le niveau d'alerte donnés par le moteur.
- « Score du trajet : à l'arrêt » est une mention fixe ; la visionneuse n'affiche aucune valeur de
  score (hors périmètre, principe XI).
- Les seuils d'approche et de niveau d'alerte sont ceux du moteur ; la visionneuse ne les connaît pas.
- Le coin bas droit réservé à la webcam couvre au moins 25 % de la largeur et 30 % de la hauteur de
  l'écran.
- La page est vue sur un écran d'ordinateur en paysage (1920 × 1080 pour l'enregistrement) ; mobile et
  tablette sont hors périmètre.
- Hors périmètre (constitution, principe XI) : choix du fichier dans la page, saut à un point donné,
  export vidéo, mode hors ligne des tuiles, édition de la zone ou de la trace.
- Dépendances : le moteur `GmlEdge.Core` est la copie figée de `engine/GmlEdge.Core` (tag
  `v1.0-remise`), jamais modifiée dans ce dépôt (constitution, principe III) ; les options V2 (page
  simple, Leaflet copié) et V3 (tuiles en ligne) de la constitution restent à confirmer par Nicolas.
