# Fruit Ninja VR

Projet Unity VR inspiré de Fruit Ninja, avec une version PCVR et une version autonome pour Meta Quest. Le joueur coupe les fruits avec les sabres; les bombes et les fruits manqués appliquent les règles de vie du mode choisi.

## Environnement

- Unity Editor : `6000.0.56f1`
- Pipeline : URP (`17.0.4`)
- XR : OpenXR (`1.15.1`) et XR Interaction Toolkit (`3.2.1`)
- Addressables : `2.7.6`
- Identifiant Android : `com.fruitninjavr.quest`
- Quest : Android, ARM64, IL2CPP, minimum API 32, cible API 34

Installer avec Unity Hub la version exacte de l’éditeur et les modules Android Build Support, Android SDK & NDK Tools et OpenJDK. Les autres packages sont déclarés dans `Packages/manifest.json`.

## Ouvrir et lancer le projet

1. Ajouter le dossier racine `PRJ-UnityVR` dans Unity Hub et l’ouvrir avec Unity `6000.0.56f1`.
2. Attendre la résolution des packages et l’import des assets.
3. La scène de démarrage est `Assets/Scenes/MainMenu.unity`. Elle est en première position dans les scènes de build. La scène de jeu est `Assets/Scenes/PlayScene.unity`.
4. Cliquer sur **Play** pour lancer le jeu dans l’éditeur. Pour une expérience VR, connecter un casque compatible et sélectionner le runtime OpenXR correspondant.

## Construire pour Meta Quest

Le projet utilise des groupes Addressables distincts pour PCVR et Quest (`FX_PCVR`, `FX_Quest`, `Prefabs_PCVR`, `Prefabs_Quest`). Construire le contenu Addressables après avoir sélectionné la cible Android, puis construire le Player Android avec les deux scènes de build. Choisir un APK, pas un Android App Bundle.

Les paramètres Android attendus sont IL2CPP, ARM64 uniquement, minimum API 32 et cible API 34. Le fichier produit pour le projet est `build/Quest/FruitNinjaVR_Quest.apk`.

Pour l’installer par ADB sur un Quest configuré en mode développeur et autorisant le débogage USB :

```powershell
adb install -r .\build\Quest\FruitNinjaVR_Quest.apk
```

Lancer ensuite l’application depuis la bibliothèque du casque, dans **Sources inconnues**. Un essai avec Quest Link ne remplace pas un lancement autonome.

## Construire pour PCVR

Sélectionner **Windows, Mac, Linux** puis **Windows x86-64** dans les profils de build Unity. Vérifier OpenXR et le runtime actif du PC, construire le Player avec les scènes de build, puis lancer l’exécutable avec le casque connecté.

## Organisation principale

- `Assets/Scenes` : menu, partie et scènes de test
- `Assets/Scripts` : gameplay, score, spawn, pooling et effets
- `Assets/AddressableContent` : variantes PCVR et Quest
- `Assets/AddressableAssetsData` : groupes, profils et réglages Addressables
- `Assets/Prefabs` : objets et éléments de scène
- `Packages` : dépendances Unity
- `ProjectSettings` : réglages du projet et des plateformes

## Gameplay et optimisation

Le score est ajouté lors de la coupe et l’interface est actualisée périodiquement uniquement si sa valeur a changé. Les fruits et les bombes sont réutilisés depuis des pools; la partie limite à huit projectiles actifs et un nettoyage périodique restitue les objets tombés sous la zone de jeu. Les effets de jus et d’explosion utilisent des variantes Addressables et sont rendus au pool après leur durée de vie. Le système de découpe et la dissolution des morceaux restent séparés de la gestion des effets.

## Livrables présents

- APK Quest : `build/Quest/FruitNinjaVR_Quest.apk`
- Sources Unity : `Assets`, `Packages` et `ProjectSettings`
- Rapport TP05 : `Rapport/Rapport_Fruit_Ninja_VR_Partie_5.pdf`
- Archive source TP05 : `Livrables/TP05/PRJ-UnityVR_TP05_Sources.zip`
