# Fruit Ninja VR — Partie 3

## Éléments ajoutés au projet

- `M_Bomb_Readable` et `M_Bomb_Unlit` proposent deux rendus de bombe à comparer dans le casque. Le rendu lisible combine un liseré Fresnel, un effet de proximité et une pulsation. `M_Bonus_Readable` est préparé pour un éventuel fruit bonus.
- Les bombes utilisent le layer `Bomb`. Les deux sabres détectent `Sliceable` et `Bomb`. Les renderers URP PC et Mobile ajoutent un passage `Render Objects` après les opaques, avec un test de profondeur `Greater`, sans écriture de profondeur et un matériau de silhouette X-Ray.
- La texture `T_Noise_Tileable_256.png` est importée en linéaire et avec répétition. `Dissolve.shader` l'emploie pour découper les morceaux en 0,4 s avec un bord lumineux. `DissolveShader.shadergraph` fourni est également conservé dans les sources, avec ses noms de paramètres harmonisés.
- `DissolvablePiece` prend en charge les mises à jour `MaterialInstance` et `PropertyBlock`. La stratégie MaterialInstance est celle sélectionnée par défaut. Les morceaux utilisent un pool préchauffé et y retournent à la fin de l'animation.

## Vérification requise dans Unity

Le projet n'a pas été ouvert ni recompilé dans l'éditeur Unity pour cette préparation. À la prochaine ouverture, vérifier l'import des shaders et des assets, l'absence d'erreurs de compilation, puis le rendu X-Ray dans les deux profils URP et l'animation de dissolution en jeu sur PCVR et Quest. Les essais casque et les mesures de mémoire/performance restent à réaliser.
