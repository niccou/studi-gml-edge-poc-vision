# Contrat : ligne de commande de l'exporteur

Projet `src/GmlEdge.Replay`. Une commande produit `replay.json`, sert la page sur
`http://localhost:8080` et tente de l'ouvrir dans le navigateur (FR-018, principe VII, D4 = A).

## Syntaxe

```text
dotnet run --project src/GmlEdge.Replay -- --zone <fichier> --gps <fichier> [options]
```

| Option | Obligatoire | Défaut | Rôle |
|--------|-------------|--------|------|
| `--zone <fichier>` | oui | — | Zone ZFE au format du moteur |
| `--gps <fichier>` | oui | — | Trace GPS |
| `--accelerometer <fichier>` | non | absent | Mesures accéléromètre |
| `--output <fichier>` | non | `viewer/replay.json` | Fichier de rejeu écrit |
| `--level1-distance-m <m>` | non | 2000 | Distance d'approche du suivi de niveau 1 (Figure 3 : « ZFE 2,0 km ») |
| `--level2-distance-m <m>` | non | 500 | Distance d'approche du suivi de niveau 2 et de l'état ZFE (défaut de la CLI du POC) ; doit être inférieure au niveau 1 |
| `--threshold <m/s²>` | non | −2,5 | Seuil de freinage transmis au moteur |
| `--window-ms <ms>` | non | 300 | Fenêtre de moyenne glissante |
| `--refractory-ms <ms>` | non | 2000 | Période réfractaire |
| `--no-open` | non | — | Écrit le fichier sans ouvrir la page (tests, CI) |
| `--port <n>` | non | 8080 | Port du serveur local |

## Sortie console

- Succès : chemin du fichier écrit, résumé (points, durée, points par état, freinages dont ceux sans
  point, accéléromètre présent ou absent, distances d'approche des niveaux 1 et 2), puis adresse de la
  page (`http://localhost:8080/`) et « Ctrl+C pour arrêter ».
- Ouverture : commande de la variable d'environnement `BROWSER` si elle existe (VS Code la fournit
  dans le conteneur distant), sinon ouverture par le système ; un échec d'ouverture n'arrête pas le
  serveur.
- Erreur : une ligne `ERREUR : <fichier> : <problème>` sur la sortie d'erreur, par exemple
  `ERREUR : data/lyon/truck_gps.json : point 3 : heure absente`. Aucune trace d'exception.

## Codes de sortie

| Code | Sens |
|------|------|
| 0 | Fichier de rejeu écrit (et page servie jusqu'à Ctrl+C) |
| 1 | Fichier d'entrée absent ou invalide ; aucun fichier de rejeu écrit ni remplacé |
| 2 | Ligne de commande invalide (option inconnue, option obligatoire absente, valeur hors limites) |

## Cas d'erreur couverts par des tests (FR-006, FR-007)

Zone : absente, vide, JSON invalide, sommet invalide, moins de 3 sommets distincts.
Trace : absente, vide, JSON invalide, moins de 2 points, point aux coordonnées invalides, heure
absente, illisible ou qui recule.
Accéléromètre fourni : absent, en-tête faux, aucune ligne valide.
Pour chacun : message qui nomme le fichier et le problème, code 1, fichier de sortie inchangé.
