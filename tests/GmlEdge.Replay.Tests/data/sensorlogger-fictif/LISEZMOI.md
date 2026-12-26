# Export Sensor Logger fictif

Données inventées, aucun trajet réel (constitution, principe IV). Six positions sur le méridien
2,91026° E, au sud de la Métropole européenne de Lille (côté Douai), le 2026-12-20 à partir de
10:00:00 UTC, une toutes les 10 s ; distances au bord données par le moteur : 3 336 m, 1 334 m,
890 m, 334 m (dehors), puis 789 m et 1 378 m (dedans). Vitesse GPS en m/s ; la cinquième est vide.
Accéléromètre à 10 Hz, avec un freinage (`y` = −4 m/s²) de 31,0 à 31,5 s.

Fichiers convertis dans `../lille-approche/` (`gps.json`, `accel.csv` ; la fausse `zone.json` du convertisseur est supprimée, la zone vient de `data/lille/`) par :

```bash
dotnet run scripts/convertir-sensorlogger.cs -- tests/GmlEdge.Replay.Tests/data/sensorlogger-fictif tests/GmlEdge.Replay.Tests/data/lille-approche
```

(lancé avec `TZ=UTC` : le convertisseur écrit l'heure locale avec son décalage.)
