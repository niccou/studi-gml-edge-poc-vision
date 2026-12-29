# Journal des prompts

Journal de l'usage de l'IA (intelligence artificielle) sur ce dépôt, tenu en application du
principe X de la constitution. Une entrée par échange significatif.

## 2026-12-26 — Rédaction de la constitution

- **Tâche** : créer la constitution du projet (`.specify/memory/constitution.md`).
- **Outil et version** : Claude Code 2.1.358, modèle Claude Opus 5.5 (`claude-opus-5-5`),
  commande Spec Kit `/speckit-constitution` (Spec Kit 1.5.2.dev0).
- **Demande** : transformer en constitution les 11 principes non négociables et les règles
  de gouvernance rédigés par Nicolas (auteur humain, visionneuse sans règle métier, dépôt du
  POC (preuve de concept) intouché, aucune trace GPS (*Global Positioning System*)
  personnelle, zéro plantage, tests d'abord, démonstration au clavier, simplicité, une PR
  (*pull request*, demande de fusion) par lot, traçabilité de l'IA, budget d'une
  demi-journée).
- **Résultat** : constitution 1.0.0 avec 11 principes, une section « Contraintes
  techniques », une section « Flux de travail et contrôle qualité » et la gouvernance.
  Les options conseillées V1 (sous-module Git), V2 (HTML + JavaScript simple, Leaflet copié)
  et V3 (tuiles OpenStreetMap en ligne) sont écrites « à confirmer par Nicolas », sans être
  transformées en règles fermes.
- **Décision de Nicolas** : texte accepté ; rapport de synchronisation retiré avant le
  commit ; commit `4d5c22b` sur la branche `docs/constitution`. V1, V2 et V3 restent à
  confirmer.

## 2026-12-26 — Amendement de la constitution (2.0.0) et rangement des données

- **Tâche** : amender la constitution (`.specify/memory/constitution.md`), ignorer
  `data-perso/` dans Git et ranger les données fournies.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`),
  commande Spec Kit `/speckit-constitution`.
- **Demande** : remplacer le principe III (moteur `GmlEdge.Core` copié et figé dans
  `engine/` depuis le tag `v1.0-remise`, contrôle SHA-256 (*Secure Hash Algorithm*) par la
  CI (intégration continue)) ; lister les données commitées (`data/lyon/`, `data/lille/`) ;
  ajouter un principe de charte graphique GML « Forêt » pour la page et un thème nuit pour le
  HUD (affichage tête haute, *Head-Up Display*) ; ajouter `data-perso/` au `.gitignore` ;
  déplacer les fichiers Lyon et Lille dans leurs sous-dossiers.
- **Résultat** : constitution 2.0.0 (MAJEUR : principe III redéfini ; principes II et IV
  précisés ; principe XII ajouté ; contrôle de la somme de contrôle de `engine/` ajouté au
  flux de travail). `.gitignore` .NET créé par Nicolas, ligne `data-perso/` ajoutée.
  Données déplacées dans `data/lyon/` et `data/lille/`.
- **Décision de Nicolas** : amendement et rangement demandés par Nicolas ; rapport de
  synchronisation retiré avant le commit ; commit et push demandés sur la branche
  `001-visionneuse-replay`.

## 2026-12-26 — Spec de la visionneuse réécrite, version du moteur et CI

- **Tâche** : réécrire de zéro la spec `specs/001-visionneuse-replay/spec.md`, écrire
  `engine/VERSION.md` et ajouter la CI (intégration continue).
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`),
  commande Spec Kit `/speckit-specify`.
- **Demande** : spec de la visionneuse (exporteur + page de rejeu) ; lever 3 questions
  (mouvement du marqueur, texte d'approche, rendu du niveau d'alerte) ; remettre les mentions fixes
  du HUD et les couleurs (charte Forêt, thème nuit) ; fiche de version du moteur ; contrôles CI de
  la somme de contrôle de `engine/` et de `data-perso/` ; `.gitattributes` pour figer les fins de
  ligne de `engine/`.
- **Résultat** : spec sans marqueur ouvert (FR-009, FR-010, FR-010b, FR-010c, FR-016, FR-016b,
  SC-008) ; `engine/VERSION.md` (tag `v1.0-remise`, commit `a726591b…`, somme SHA-256 du dossier) ;
  copie vérifiée identique au tag ; `scripts/engine-checksum.sh` et `.github/workflows/ci.yml`
  (2 contrôles), testés en réussite et en échec.
- **Décision de Nicolas** : réponses Q1 A, Q2 A, Q3 A ; les deux cas limites ajoutés par l'agent
  sont acceptés ; commit en 2 lots et push demandés, sans fusion.

## 2026-12-26 — Plan de la visionneuse et décisions D1 à D6

- **Tâche** : produire le plan (`specs/001-visionneuse-replay/plan.md`, `research.md`,
  `data-model.md`, `contracts/`, `quickstart.md`) et noter les choix ouverts dans
  `docs/decisions-en-attente.md`.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`),
  commande Spec Kit `/speckit-plan`.
- **Demande** : plan de la spec 001 à partir du moteur figé `engine/GmlEdge.Core`.
- **Résultat** : lecture du moteur et essai sur les données (Lyon : point 3 en approche à 451 m,
  point 4 dans la zone ; zone MEL lue entière, 2 832 sommets). Le moteur n'a ni niveau d'alerte, ni
  vitesse, ni lien freinage → point : 6 décisions décrites (D1 à D6) avec options, coût, risque et
  effet sur la vidéo. Spec mise à jour (FR-003 à FR-003d, FR-005, FR-010, FR-012, FR-018).
- **Décision de Nicolas** : D1 B avec 2 000 m et 500 m ; D2 A ; D3 A ; D4 A (`localhost:8080`) ;
  D5 A ; D6 A pour l'unité, conversion par son script C# copié dans
  `scripts/convertir-sensorlogger.cs` (ajout du seul champ `speed`) ; badge qui suit le niveau et
  format des distances validés ; commit et push demandés, puis `/speckit-tasks`.

## 2026-12-26 — Tâches de la visionneuse, convertisseur Sensor Logger, D7

- **Tâche** : générer `specs/001-visionneuse-replay/tasks.md` ; ajouter `speed` au convertisseur
  `scripts/convertir-sensorlogger.cs` (code de Nicolas) ; trancher D7.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`),
  commande Spec Kit `/speckit-tasks`.
- **Demande** : tâches par user story, tests d'abord ; champ `speed` (m/s) seul ajout au
  convertisseur ; puis heure datée pour placer les freinages (D7).
- **Résultat** : 49 tâches (Setup 6, Foundational 8, US1 16, US2 4, US3 7, US4 5, Polish 3).
  Convertisseur : `speed` (m/s, `null` si non numérique) et `timestamp` en ISO 8601 avec fuseau ;
  vérifié dans `engine/` (sans le modifier) que `timestamp` n'est que du texte d'affichage ;
  horloges GPS et accéléromètre identiques sur un faux export.
- **Décision de Nicolas** : D7 A, simplifié en ISO dans `timestamp` puisque le moteur l'accepte ;
  commit et push, puis `/speckit-analyze` et `/speckit-implement` (MVP d'abord, une PR par étape).

## 2026-12-26 — Analyse croisée (spec, plan, tâches) et corrections

- **Tâche** : `/speckit-analyze` sur `specs/001-visionneuse-replay`, puis corrections.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`),
  commande Spec Kit `/speckit-analyze`.
- **Demande** : vérifier la cohérence avant la réalisation.
- **Résultat** : 11 constats, 1 critique (deux cas d'erreur de la page sans test, principe V),
  couverture des exigences 100 %. Corrections : messages d'erreur de la page dans
  `replay-model.js`, testés (T043) ; citations du modèle de données dans les tâches ; ouverture de la
  page par `$BROWSER` puis le système ; SC-005, FR-004, contrat console, test « aucun score » ;
  cadrage zone + trajet ; source et licence de la zone MEL.
- **Décision de Nicolas** : toutes les corrections acceptées ; U1 cadrage zone + trajet ; I2 gardé
  comme filet de sécurité ; U2 : contour de l'EPCI MEL (95 communes) de geo.api.gouv.fr, Licence
  Ouverte Etalab 2.0, périmètre approché à signaler dans le README.

## 2026-12-26 — Réalisation, étape 1 : Setup et Foundational (T001 à T014)

- **Tâche** : `/speckit-implement`, phases 1 et 2 de `specs/001-visionneuse-replay/tasks.md`.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`),
  commande Spec Kit `/speckit-implement`.
- **Demande** : MVP (Setup, Foundational, US1, US2), une PR par étape, PR empilées.
- **Résultat** : solution `GmlEdge.Replay.slnx` (exporteur, tests xUnit, moteur figé référencé) ;
  Leaflet 1.9.4 copié (paquet npm, intégrité vérifiée) ; `viewer/replay.json` ignoré par Git ;
  port 8080 transféré ; job CI de tests ; tests écrits d'abord puis `TraceTime`, `ReplayWriter`,
  `CommandLine`, `ReplayModel` : 24 tests exporteur et 1 test page au vert ; `engine/` inchangé.
- **Décision de Nicolas** : à relire dans la PR de cette étape.

## 2026-12-26 — Réalisation, étape 2 : US1 et US2 (T015 à T034)

- **Tâche** : `/speckit-implement`, phases 3 et 4 de `specs/001-visionneuse-replay/tasks.md`.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`),
  commande Spec Kit `/speckit-implement`.
- **Demande** : MVP, deuxième PR empilée (US1 rejeu avec HUD, US2 pilotage clavier).
- **Résultat** : tests écrits d'abord (référence Lyon, format, rattachement des freinages, serveur
  local, HUD, horloge, journal, clavier), puis `ReplayBuilder`, `BrakingPlacement`, `LocalServer`,
  `Program`, page (`index.html`, `page.css`, `hud.css`, `replay-model.js`, `app.js`) ; 53 tests
  exporteur et 24 tests page au vert ; `engine/` inchangé. Page non vue dans un navigateur par
  l'agent (aucun navigateur dans le conteneur) : contrôle visuel à faire par Nicolas.
- **Décision de Nicolas** : à relire dans la PR de cette étape.

## 2026-12-26 — Revue de la PR étape 2 : correctifs et D8

- **Tâche** : retours de Nicolas sur la PR « Visionneuse, étape 2 ».
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`).
- **Demande** : (1) bloquant : `[hidden] { display: none !important; }` dans `page.css`, le cadre
  `.message` en `display: flex` masquait la carte ; test qui échoue si `#message` est visible au
  chargement d'un rejeu valide ; (2) console « présent » au lieu de « present » ; (3) noter en D8 la
  proposition « trace en pointillé + rond à chaque point GPS ».
- **Résultat** : règle ajoutée ; `viewer/tests/page-layout.test.mjs` (contrôle statique, pas de
  navigateur dans le conteneur ni la CI) vérifié en échec sans la règle et au vert avec ; console
  corrigée (la valeur `present` du fichier, fixée par le contrat, ne change pas) ; D8 écrite avec
  3 options, rien codé.
- **Décision de Nicolas** : D8 à trancher.

## 2026-12-26 — D8 tranchée : trace et ronds aux points GPS

- **Tâche** : appliquer la décision D8 de Nicolas dans la PR étape 2 (tâches T050, T051 ajoutées).
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`).
- **Demande** : D8 = B : trace en trait fin pointillé gris ; rond gris aux points non atteints ;
  chaque point atteint prend la couleur du badge de son niveau et la garde ; R remet tout en gris.
- **Résultat** : test d'abord (`pointTone`, 4 tests), puis `badgeTone`/`pointTone` dans
  `replay-model.js` et le dessin dans `app.js` ; contrat `viewer-ui.md` § Trace. Choix de l'agent,
  à relire : gris `#6f6f6f` (« discret » du thème nuit) ; un rond ne se colore qu'une fois le rejeu
  lancé (horloge > 0), sinon le premier point serait vert au chargement et juste après R.
- **Décision de Nicolas** : D8 = B (ci-dessus).

## 2026-12-26 — Réalisation, étape 3 : US3 sans T041 (T035 à T039)

- **Tâche** : `/speckit-implement`, phase 5 de `tasks.md`, trois PR empilées US3, US4, finitions
  (sans T041 ni T048), sans fusion ; arrêt seulement sur une décision non tranchée.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`).
- **Résultat** : export Sensor Logger fictif (positions au sud de la MEL choisies avec le moteur à
  3 336, 1 334, 890, 334 m dehors puis 789 et 1 378 m dedans ; un freinage à 31 s) passé dans
  `scripts/convertir-sensorlogger.cs` ; tests Lille (2 832 sommets, niveaux 0 à 3, freinage au
  point 4), vitesse (× 3,6, `null` si absente, non numérique ou négative), `brakingMarks` ; lecture
  de `speed` par rang (`TraceSpeed`) ; correctif : un freinage au premier point entre au journal ;
  copie des fichiers de test sous `testdata/` réparée. 59 tests exporteur, 35 tests page.
- **Arrêt** : aspect de la marque de freinage non fixé → D9 ouverte, dessin non codé (principe I).
- **Décision de Nicolas** : D9 à trancher.

## 2026-12-26 — Réalisation, étape 4 : US4 messages d'erreur (T042 à T046)

- **Tâche** : `/speckit-implement`, phase 6 de `tasks.md`, PR empilée sur l'étape 3.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`).
- **Résultat** : logique de `Program.cs` déplacée dans `Exporter` (testée sans lancer de processus) ;
  17 cas d'erreur d'entrée (un fichier par cas dans `data/invalid/`, dont une zone GeoJSON
  `MultiPolygon`) : une ligne `ERREUR : <fichier> : <problème>`, code 1, sortie inchangée, aucune
  trace d'exception ; code 2 pour la ligne de commande. Page : `validateReplay` (règles de
  contracts/replay-format.md), `loadErrorMessage`, `tileErrorBanner`, aucun texte d'erreur dans
  `app.js` ; CI : les fichiers écrits par l'exporteur (Lyon, Lille fictif) passent la validation de
  la page. 78 tests exporteur, 48 tests page.
- **Décision de Nicolas** : aucune nouvelle ; D9 toujours en attente.

## 2026-12-26 — Réalisation, étape 5 : finitions (T047, T049)

- **Tâche** : `/speckit-implement`, phase 7 de `tasks.md` sauf T048 (déroulé du guide sur une machine
  propre, fait par Nicolas sur son PC) ; PR empilée sur l'étape 4.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`).
- **Résultat** : `README.md` en français (prérequis, commande unique Lyon et Lille, port 8080 et
  transfert depuis le conteneur, options, touches, niveaux et réglages du moteur, vitesse en m/s →
  km/h, règle de placement des freinages, source et licence de la zone MEL, avertissement « périmètre
  approché », convertisseur Sensor Logger, moteur figé et somme de contrôle) ; chemins de la trace
  Lille alignés dans `quickstart.md` (`data-perso/douai-lille/gps.json`, sortie du convertisseur).
- **Restent** : D9 (aspect de la marque de freinage, dessin de T039) ; T041 (vrai trajet du
  2026-12-29) ; T048 (Nicolas).
- **Décision de Nicolas** : aucune nouvelle.

## 2026-12-26 — D9 tranchée : marque de freinage ; en-tête du convertisseur

- **Tâche** : appliquer D9 dans la PR étape 3 (T039) et corriger l'en-tête du convertisseur.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`).
- **Demande** : D9 = A, anneau `#16352a` de 9 px autour du rond du point, effacé par R ; dans
  `scripts/convertir-sensorlogger.cs`, « à garder hors du dépôt » devient « les fichiers produits
  restent dans data-perso/, jamais commités » (ce sont les données qu'il faut garder hors du dépôt).
- **Résultat** : anneaux dessinés depuis `brakingMarks` (déjà testé), ajoutés au point atteint,
  retirés sur R ; contrôle statique dans `page-layout.test.mjs` ; contrat `viewer-ui.md` complété ;
  changements reportés sur les branches des étapes 4 et 5.
- **Décision de Nicolas** : D9 = A (ci-dessus).

## 2026-12-26 — Publication GitHub Pages (FR-020, T052 à T056)

- **Tâche** : nouvelle fonctionnalité décidée par Nicolas : publier la visionneuse sur GitHub Pages.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`).
- **Demande** : workflow `pages.yml` sur push de `main` (exporteur `--no-open` pour Lyon et le Lille
  fictif vers `replays/`, copie de `viewer/` et `assets/charte/`, `actions/deploy-pages`) ; choix du
  rejeu par `?replay=lyon|lille-fictif` (défaut : `replay.json` local, puis Lyon) ; chemins relatifs ;
  garde-fou : échec si un fichier de `data-perso/` est dans l'artefact ; README avec lien et « la trace
  réelle n'est jamais publiée » ; Pages activé seulement avec l'accord de Nicolas.
- **Résultat** : FR-020 et phase 8 ajoutées à la spec et aux tâches ; tests d'abord pour
  `replaySources` et les chemins relatifs ; `scripts/pages-site.sh` (copie des seuls fichiers suivis
  par Git, liste attendue, empreintes comparées à `data-perso/`) et son auto-test (`selftest`),
  lancés aussi par la CI des PR (job `pages-site`) ;
  vérifié en local : un fichier planté et une copie dans `data-perso/` font échouer le garde-fou.
- **Décision de Nicolas** : Pages activé par Nicolas lui-même (source « GitHub Actions ») pendant le
  travail ; l'agent a donc retiré la condition `PAGES_ENABLED` prévue, le déploiement suit chaque push
  sur `main`.

## 2026-12-26 — Lisibilité du HUD en vidéo (FR-016b, T057 et T058)

- **Tâche** : rendre lisibles en vidéo les mentions du HUD.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`).
- **Demande** : « calcul embarqué » et « Score du trajet : à l'arrêt » en `#a0a0a0` (contraste ≥ 7:1
  sur `#121417`) et à 1 rem minimum, toujours plus petites et plus pâles que la vitesse et le badge ;
  même règle pour l'unité « km/h » si elle est sous 1 rem ; mettre à jour FR-016b et le test de page.
- **Résultat** : tests d'abord dans `page-layout.test.mjs` (couleur, contraste calculé : 7,06:1,
  taille, hiérarchie, aucune taille sous 1 rem) ; `.mention` passée de `#6f6f6f` à 0,85 rem à
  `#a0a0a0` à 1 rem ; « km/h » est dans le texte de la vitesse (3 rem), rien à changer ;
  FR-016b et `contracts/viewer-ui.md` mis à jour. Le gris `#6f6f6f` reste celui de la trace et des
  ronds (D8).
- **Point signalé à Nicolas** : la constitution (principe XII) citait « texte discret `#6f6f6f` »
  pour tout le HUD.
- **Décision de Nicolas** : amender la constitution. Principe XII complété (mentions en `#a0a0a0`,
  1 rem minimum, aucun texte du HUD sous 1 rem) ; version 2.0.0 → 2.1.0. L'agent avait proposé un
  CORRECTIF, mais la règle de versionnement de la constitution réserve le CORRECTIF aux
  formulations sans effet sur les règles : une couleur et une taille imposées sont une règle
  étendue, donc MINEUR.

## 2026-12-26 — Rejeu Lyon simulé à 1 Hz (FR-020, T059 à T061)

- **Tâche** : ajouter et publier la trace Lyon simulée à 1 Hz fournie par Nicolas.
- **Outil et version** : Claude Code, modèle Claude Opus 5.5 (`claude-opus-5-5`).
- **Demande** : `data/lyon-simule/` (trace simulée par Claude, 582 points, 90 puis 50 km/h) avec un
  README « Trace simulée… ce ne sont pas des données réelles » ; test de référence (niveaux
  0 → 1 → 2 → 3 aux rangs 134, 204, 243) ; commande et conseil « en x20 » dans le README ; publication
  `?replay=lyon-1hz` ; pas de second camion ; signaler un ralentissement avant d'optimiser.
- **Résultat** : rangs et distances confirmés par le moteur (1 992 m, 491 m, entrée à 7,6 m ; avec
  les 5 points de l'énoncé, entrée détectée 2 281 m après le bord) ; test de référence C#, test
  `replaySources`, site Pages à 3 rejeux (garde-fou et auto-test verts). Aucun ralentissement
  mesuré dans la logique de la page (environ 0,02 ms par image en x20) ; le dessin des 582 ronds
  par Leaflet n'a pas pu être mesuré sans navigateur, rien n'a été optimisé.
- **Point signalé à Nicolas** : le fichier livré s'appelle `truck_gps_1hz_simule.json` (et non
  `truck_gps_1hz.json`) ; le nom livré a été gardé.

## 2026-12-29 — Légende des touches dans l'en-tête

- **Tâche** : afficher à l'écran les touches de la page pendant la vidéo (FR-014b).
- **Outil et version** : Claude Code, modèle Claude Opus 5.6 (`claude-opus-5-6`).
- **Demande** : une légende pour les commandes et les options possibles de la démo.
- **Résultat** : légende en HTML et CSS dans l'en-tête (Espace ; 1, 2, 3 ; R), sans JavaScript ;
  FR-014b ajoutée à la spec et au contrat de la page. `engine/` n'est pas touché.
- **Décision de Nicolas** : Claude peut modifier ce dépôt, qui est un plus et ne fait pas partie du
  rendu demandé.

## 2026-12-29 — Zone réelle de la ZFE de Lyon

- **Tâche** : rejouer Lyon avec le périmètre officiel, à côté de la zone simplifiée (FR-020).
- **Outil et version** : Claude Code, modèle Claude Opus 5.6 (`claude-opus-5-6`).
- **Demande** : une version réelle de la ZFE de Lyon à côté de la zone simplifiée.
- **Résultat** : `data/lyon-reel/zfe-lyon.json` (750 sommets, données ouvertes de la Métropole de Lyon),
  rejeu `?replay=lyon-reel` avec la trace simulée, test de référence C#. `engine/` et `data/lyon/` ne
  sont pas touchés.
- **Point signalé à Nicolas** : la trace simulée ne suit pas les routes ; elle entre 3 fois dans la zone
  réelle et en sort 2 fois.

## 2026-12-29 — Carte déplaçable

- **Tâche** : pouvoir déplacer la carte après un zoom (FR-008b).
- **Outil et version** : Claude Code, modèle Claude Opus 5.6 (`claude-opus-5-6`).
- **Demande** : « on ne peut pas déplacer la carte quand on zoom ».
- **Résultat** : cliquer-glisser activé dans Leaflet ; la molette reste désactivée et le clavier ne
  change pas.
