# Fruit Ninja VR — Partie 2

## Projet source

- Version Unity : `6000.0.56f1`
- Scènes de démarrage : `Assets/Scenes/MainMenu.unity`, puis `Assets/Scenes/PlayScene.unity`
- Réalisation : individuelle
- Dépendance ajoutée : `com.unity.addressables` `2.7.6`

Le projet remis comprend `Assets` (avec les fichiers `.meta`), `Packages` et `ProjectSettings`. Le dossier `Library` est recréé par Unity à l’ouverture.

## Contenu de la partie 2

- Pools séparés par prefab pour les fruits, les bombes et les deux effets complets.
- Deux instances préchauffées par type; les pools de projectiles conservent jusqu’à 12 objets inactifs et les pools d’effets jusqu’à 6. Une instance supplémentaire est créée seulement si le pool est vide.
- Réinitialisation des transformations, vitesses, collisions, rendu, état de résolution et systèmes de particules lors de la réutilisation.
- Groupes Addressables `FX_PCVR`, `FX_Quest`, `Prefabs_PCVR` et `Prefabs_Quest`. Les scripts de build n’incluent que les groupes correspondant à leur cible.
- Variantes Apple : rendu PCVR avec ombres et probes; variante Quest en URP simplifié, sans ombres ni probes. Le prefab conserve le même comportement de jeu.

## Générer les contenus et applications

1. Ouvrir ce projet avec Unity `6000.0.56f1` et laisser les packages se résoudre.
2. Dans Unity, choisir **Fruit Ninja VR > Part 2 > Configure Addressables and Variants**. Cette étape crée les groupes, les variantes et les adresses si elles ne sont pas déjà présentes.
3. Pour Windows, choisir **Fruit Ninja VR > Part 2 > Build PCVR**.
4. Pour Quest, choisir **Fruit Ninja VR > Part 2 > Build Quest APK**. La cible est Android ARM64, le backend IL2CPP, et la sortie est un APK.

Les menus reconstruisent le contenu Addressables avant l’application. Le chargement runtime est asynchrone; le handle reste conservé tant que les instances liées existent. Au retour au menu, le pool de jeu est détruit avant la libération des handles correspondants.

## Sorties de build générées localement

- PCVR : `build/Part2/Windows/FruitNinjaVR_PCWindows.exe` et son dossier de données.
- Archive PCVR : `build/Part2/FruitNinjaVR_PCWindows.zip`.
- Quest : `build/Part2/Quest/FruitNinjaVR_Quest.apk`.
- Ces fichiers sont générés localement et ne sont pas inclus dans le dépôt source. Les rapports sont remis séparément.

Ces sorties Part 2 sont séparées des builds de référence Part 1.

## Vérifications et remise

La génération confirme la compilation et l’empaquetage. Aucun casque Quest n’était connecté pendant la remise de cette partie : l’APK Part 2 n’a donc pas été installé ni testé sur le casque. Le test PCVR, les captures Unity Profiler et les mesures comparatives restent à réaliser et sont signalés dans le rapport.

Le projet source est publié dans le dépôt GitHub [Projet_Fruit_ninja_VR_suite](https://github.com/NazBr/Projet_Fruit_ninja_VR_suite/tree/codex/partie-2-sources), sur la branche `codex/partie-2-sources`. Les rapports restent hors de ce dépôt.
