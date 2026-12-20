# TP04 — Avatar, IK et répétition gestuelle

## État du projet

La scène `Assets/Scenes/PlayScene.unity` contient maintenant l’avatar Humanoid, l’animation Idle, les deux contraintes d’IK des bras et le système de guide fantôme. Le modèle et les assets TP04 sont intégrés au projet Unity.

## Travail configuré dans Unity

- `Assets/FruitNinja/Avatar/Models/Idle.fbx` est importé avec un rig Humanoid et un Avatar créé depuis ce modèle. Le clip `Idle` est en boucle.
- `AC_PlayerAvatar.controller` contient le calque `Base Idle` et les calques `Main gauche` et `Main droite`. Les mains utilisent les masques gauche/droit et un Blend Tree 1D chacun, piloté par `GripL` ou `GripR` entre `Hand_Open` (0) et `Hand_Grip` (1).
- `InputActionManager` du joueur référence les actions XRI de préhension; `AvatarAnimatorParameters` reçoit les actions Select Value gauche et droite.
- La racine `PlayerAvatar` est placée à l’origine et comporte `AvatarBodyDriver`, `RigBuilder` et `Rig_Corps`. Les `TwoBoneIKConstraint` des deux bras prennent les poignets comme extrémités, avec des cibles parentes des contrôleurs XR et poids de position, rotation et coude à 1. Le délai de calibration du joueur est de 5 s.
- `GhostAvatar` comporte le même Animator et le rig, le shader `M_Ghost`, la couche `Ghost` et le mode de culling `Cull Completely`. Ses proxies de tête et de mains sont dans `GhostRig`.
- `GestureRecorder` est relié à la caméra, aux contrôleurs, au joueur et à l’Animator. `GesturePlayer` est relié aux mêmes références et à `GhostAvatar`.
- Le package Animation Rigging et les Renderer Features `GhostPrepass` PC et Mobile sont configurés.
- `Geste_Demo_Synthetique.asset` est assigné à `GesturePlayer`. C’est un exemple fabriqué pour vérifier les données et le raccordement des composants; ce n’est pas une capture du casque.

Les captures de l’Inspector et de l’Animator sont dans `Rapport/figures/TP04_Constraint_IK.jpg`, `TP04_Animator_BlendTree.jpg` et `TP04_Ghost_Config.jpg`.

## À terminer avec Quest Link et le Quest 2

1. Démarrer la scène avec le casque, vérifier que les bras et les poignets suivent correctement les contrôleurs, puis corriger les offsets des cibles et l’orientation des mains si nécessaire.
2. Laisser passer le délai de calibration et tenir les bras à l’horizontale lorsque le journal le demande. Remplacer les données d’exemple du rapport par les valeurs réellement observées.
3. Depuis le composant `GestureRecorder`, lancer `Enregistrer un geste`, effectuer un mouvement représentatif, puis vérifier sa relecture par le ghost. Remplacer `Geste_Demo_Synthetique.asset` par le clip réel.
4. Mesurer CPU, GPU, animation et draw calls sur le build Quest avec les outils indiqués dans le rapport. Aucun chiffre de performance n’a été mesuré ici.

La scène et les assets ont été sauvegardés depuis Unity. La Console montrait zéro erreur et quatre avertissements CS0618 dans les scripts de build existants, liés à des API `PlayerSettings` obsolètes. Les essais dans le casque et les mesures de performance restent à faire.
