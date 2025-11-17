# Diagrams - PlantUML

Fichiers de diagrammes fournis :

- `context.puml` : diagramme de contexte (system context)
- `usecases.puml` : diagramme des cas d'utilisation

Comment rendre ces diagrammes :

1. VS Code (recommandé)
   - Installer l'extension `PlantUML` (ou `PlantUML Preview`).
   - Ouvrir le fichier `.puml` et utiliser la prévisualisation intégrée.

2. Ligne de commande (Java + PlantUML)
   - Installer Java (JRE) si nécessaire.
   - Télécharger `plantuml.jar` depuis <https://plantuml.com/download>
   - Exécuter :

```bash
java -jar plantuml.jar architecture/diagrams/context.puml
java -jar plantuml.jar architecture/diagrams/usecases.puml
```

Cela générera des fichiers PNG/SVG dans le même dossier.

3. Online
   - Copier-coller le contenu dans <https://plantuml.com/zh/online>

Remarques :

- Pour générer des rapports ou intégrer dans la documentation, préférer le format `svg`.
- Si tu veux que je génère des diagrammes additionnels (séquences, composants internes, déploiement), dis-moi lesquels et je les ajoute sous forme `.puml`.
