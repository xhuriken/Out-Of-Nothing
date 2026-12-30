# Compact : polish des VFX, des forces et de la BrownBall

Point de départ pour un nouveau chat, écrit le 2026-12-28, mis à jour le 2026-12-29 (onde de choc, piston, proximité). Tout le code est sur `main`. Le détail de ce qui a été fait est en haut de `DEVELOPMENT_LOG.md`.

## 1. Le but

Polish de trois choses : les VFX, l'équilibre des forces, la BrownBall.

Ce que l'utilisateur a demandé, avec ses mots :
- « pas forcement l'onde maron, mais la distortion oui, peut être plus grande même »
- « la boule marron met trop de temps a accelerer, c'est que proche du bord, c'est dommage »
- « au contact du mur et piston, elle est sensé rebondir loin »
- le mur : « c'est la zone qui a ce truc de rien peut toucher (multiplié par la puissance du brownball ça rebondit plus loin que les autres) »
- le piston : « c'est sensé être pareil pour les autres balles lancées a forte vélocité », et « que les marron rebondissent parfaitement pour faire 1 YLB par 1 YLB » (YLB = YellowBall)

C'est codé et testé. Personne n'a encore jugé le résultat en jouant : commencer par demander son avis en jeu.

## 2. Comment ça marche maintenant

**BrownBall** (`BrownBallBehavior`, prefab `BrownBall`)
- Le mur le plus proche la tire avec la même force partout. Aucun frein dans la chute (`Linear Damping` à 0), un frein seulement le long du mur.
- Le mur la renvoie toujours à 25. Elle ne s'arrête donc jamais toute seule.
- Son noyau penche vers le mur et continue sur sa lancée au choc.
- Elle garde son mur tant qu'un autre n'est pas plus proche de 4 unités : lancée plus loin que le milieu, elle retombe d'où elle vient.
- Elle tire le relief du fond vers elle et le traîne derrière elle (`GroundWeight`). Autour d'elle le fond est noir, seules les crêtes sortent en gris. Plus elle va vite, plus la trace s'allonge en queue de comète. C'est le fond lui-même qui se déforme, rien n'est posé par-dessus.

**Piston** (`PistonHead` pour le plateau, `PistonMachine` pour l'énergie)
- Pas de joint : le plateau suit un rail, avec un ressort écrit dans le script.
- En bas de course, il renvoie la boule à 110 % de sa vitesse d'arrivée, 25 au maximum. Le gain juste au-dessus de 1 avec un plafond garde la boucle à hauteur constante.
- Force d'un coup : poids x vitesse. Le piston encaisse les 20 premiers, puis chaque unité donne 1,7 d'énergie. Il faut 100 pour changer une RedBall en YellowBall. Une boule normale n'y arrive presque pas, même avec un Bumper.
- Sans RedBall dans la boîte, un coup ne donne pas d'énergie.
- `PistonElectricity` dessine le reste : quatre arcs, du bout des électrodes à la surface de la boule, seulement pendant un coup qui la charge, puis quelques étincelles à la sortie de la YellowBall.

**Onde de choc** (`Shockwaves`, `Shockwave.shader`, `Shockwave.mat`)
- Un choc fait onduler l'image. Contre un mur de la zone, il la casse aussi comme une vitre, avec des fissures de la couleur de la boule. Seules les explosions (YellowBall, WhiteBall) ont une lueur à elles.
- Une boule normale n'en fait que contre les murs de la zone. Avec `shocksEverything`, la BrownBall en fait partout, deux fois moins fort ailleurs que sur un mur.
- Force = vitesse du choc (de 6 à 25) x `shockwavePower` de la boule. Toutes les ondes sont dans un seul maillage.

**Fond et murs élastiques** (`ElasticGround`, `GroundWeight`, `ElasticGround.hlsl`)
- `GroundWeight` se pose sur un corps lourd : la BrownBall, la FirstBall, le Shop et le trou noir. Un `Pull` négatif repousse le sol (le Shop). `ElasticGround`, dans `BallPoolManager`, dessine tous les corps d'un coup dans une petite image de la vue (`GroundMap.shader`), que le fond lit. Le nombre de corps n'a pas de limite. Les chocs restent limités à seize.
- Aucun objet n'a son propre fond : un nouvel objet qui plie ou éclaire le sol prend un `GroundWeight`, jamais un shader à lui.
- Le fond (`TextureBackground.shadergraph`) et l'extérieur (`OutsideZone.shader`) se déforment eux-mêmes. `OutsideZone.shader` dessine aussi les murs.
- `GroundBeam` fait passer un rayon dans le sol (Balise), seize morceaux au plus à l'écran : de petites vagues courent vers l'antenne et les lignes du relief s'éclairent.
- Chaque choc contre un mur le fait plier, selon le poids et la vitesse de la boule. La collision ne change pas.

**Naissances** (`BallEntity.Appear`, `BlackHoleBirth`)
- Une seule règle pour tout le jeu : un petit point plein qui grandit et s'ouvre. Pas de flash, pas d'étincelles, pas de secousse.
- Boules : un point de leur couleur grandit et s'ouvre en anneau (0,45 s). Toutes pareilles. Une machine qui crée une boule appelle `Appear`.
- Trou noir : une ombre dans le shader du fond part des bords de l'écran et va au centre (3 s), le sol se fend sur un point noir mat (1,1 s), puis le point grandit pendant que l'attraction apparaît (3 s). Réglages sur `BlackHoleBirth`, dans le prefab.

**Visuels dans l'interface** (`EntityLook`)
- Le vrai prefab est le seul endroit qui contient un visuel. Le journal, le mode créatif, les emplacements du Shop et les aperçus de craft montrent une copie de ce prefab sans sa logique. Changer le prefab change toutes les icônes.
- Pour une nouvelle boule ou machine, il suffit de donner son vrai prefab (`previewPrefab` de l'`ItemData`, `resultPrefab` de la recette). Pas de prefab d'icône à fabriquer.
- Ce qu'un script éteint au repos doit être éteint dans le prefab, sinon l'icône le montre.

**Particules des boules** (`BallParticles`)
- Quatre systèmes partagés dans `BallPoolManager` (clic, duplication, flammes, fumée). Les boules n'en ont plus : les particules restent quand la boule meurt.

**Caméra** (`CameraShake`, `ShockProfile`, `CameraController.Proximity`)
- Une onde de force supérieure à 1 secoue l'image, à fond à partir de 2. L'effet est multiplié par la proximité : 1 au zoom maximum, 0 dès la vue normale. L'onde la suit aussi, et la cassure suit son carré : elle n'est à fond qu'au bout du rouge. C'est la partie rouge de la barre de zoom.
- C'est l'image qui bouge, jamais la caméra. Seul le choc le plus fort compte.

**Câbles d'énergie** (`EnergyTopology`, `ElectricArcs`, `ElectricArc.shader`)
- Un nœud ne se relie qu'à ceux qui l'entourent : l'énergie passe par la boule qui est entre deux autres, donc aucun câble n'en traverse une.
- Les anneaux vont du générateur vers les machines.

**Simplification de loin** (`CameraController.Simplicity`, `_Simplicity` dans les shaders)
- 0 jusqu'à la vue normale, 1 de loin. Tout détail trop petit pour se voir en dézoomant doit la lire.

**Zone** (`GameZone`, `OutsideZone.shader`)
- Un slider pour la taille, le ratio suit l'écran. Un monde sauvegardé garde ses dimensions.
- On dézoome plus loin que les murs. De près, la caméra va jusqu'aux bords de cette plus grande vue, donc zoomer dans un coin ne la fait pas glisser. Dehors, le relief du fond n'a plus que ses courbes de niveau, qui se perdent dans le vide.
- Un anneau part des murs tous les 32 ticks. Le sol scintille quand le trou noir mange, de plus en plus s'il n'arrête pas (`OutsideZone`).

## 3. Les réglages

| Effet | Où | Champ | Valeur |
|---|---|---|---|
| Chute de la BrownBall | prefab `BrownBall` | `_attractionForce` | 210 (masse 5, donc 42 d'accélération) |
| Frein le long du mur | prefab `BrownBall` | `_sidewaysDamping` | 3 |
| Renvoi du mur | prefab `BrownBall` | `_wallBounceSpeed` | 25 |
| Noyau | prefab `BrownBall` | `_maxCoreOffset`, `_coreStiffness`, `_coreDamping` | 0,07 / 500 / 14 |
| Renvoi du piston | prefab `PistonMachine` | `_bounciness`, `_maxThrowSpeed` | 1,1 / 25 |
| Ressort du piston | prefab `PistonMachine` | `_mass`, `_stiffness`, `_damping`, `_stroke` | 8 / 1100 / 45 / 0,95 |
| Énergie du piston | prefab `PistonMachine` | `_resistance`, `_energyPerForce`, `_maxStorage` | 20 / 1,7 / 100 |
| Sortie de la YellowBall | prefab `PistonMachine` | `_ejectionForce` | 10 |
| Électricité du piston | prefab `PistonMachine`, enfant `Electricity` | `_hitSparks`, `_ejectionSparks`, `_flashRadius`, `_kick` | 4 / 8 / 0,7 / 0,07 |
| Changement de mur | prefab `BrownBall` | `_wallChangeDistance` | 4 |
| Fond autour de la BrownBall | prefab `BrownBall`, `GroundWeight` | `_radius`, `_pull`, `_returnTime`, `_light`, `_lightStrength`, `_lightFade`, `_shade` | 1,2 / 0,9 / 0,28 / gris / 0,7 / 0,9 / 1 |
| Fond autour du trou noir | prefab `BlackHole`, `GroundWeight` | `_pull`, `_light`, `_lightStrength`, `_lightFade` | 1 / gris violet / 0,9 / 3,8 |
| Fond autour du Shop | prefab `Shop`, `GroundWeight` et `_groundOffset` du `Shop` | rayon, `_pull`, `_lightStrength`, `_lightFade` | 3,4 / -0,6 / 0,9 / 3,4 |
| Fond autour de la FirstBall | prefab `FirstBall`, `GroundWeight` | `_radius`, `_pull`, `_lightStrength`, `_lightFade` | 0,9 / 1,2 / 0,8 / 1,2 |
| Murs élastiques | prefab `BallPoolManager`, enfant `ElasticGround` | `_give`, `_maxDepth`, `_minRadius`, `_extraRadius`, `_frequency`, `_duration` | 0,006 / 0,7 / 1 / 2 / 4 / 0,6 |
| Dézoom | `CameraController` | `_maxDezoomScale` | 1,6 |
| Zoom du craft | prefab `CraftingManager` | `_zoom`, `_zoomDuration` | 1,2 (20 % de plus que la vue normale) / 0,5 |
| Extérieur | `OutsideZone.mat` | `_Scale`, `_LinesPerHill`, `_LinesPerUnit`, `_Pulse`, `_Birth`, `_Reach`, `_GrainSize` | 5 / 7 / 0,35 / 0,8 / 1,5 / 0,75 / 0,5 |
| Anneaux et scintillement | prefab `ZONE`, enfant `Outside` | `_ticksPerRing`, `_glitterPerMeal`, `_glitterFade` | 32 / 0,16 / 1,5 |
| Taille de l'onde | `BrownBallSO` | `shockwavePower` | 1,6 (1 pour les autres) |
| Onde, commun | prefab `BallPoolManager` | `_radius`, `_duration`, `_minImpactSpeed`, `_maxImpactSpeed` | 2,4 / 0,6 / 6 / 25 |
| Cassure | `Shockwave.mat` | `_Shatter`, `_Softness`, `_Bend`, `_Dispersion`, `_Gain`, `_CrackLight`, `_Glow` | 0,05 / 0,12 / 0,08 / 0,05 / 0,4 / 0,3 / 1,2 |
| Shake | prefab `BallPoolManager` | `_reach`, `_frequency`, `_shockDuration` | 0,04 / 10 / 0,4 |
| Couleurs et gonflement | `ShockProfile` | aberration, distorsion | 0,6 / -18 |
| Explosion YellowBall | `YellowBallBehavior` | `_fuseDuration`, `_blastRadius`, `_blastForce`, `_blastWave` | 0,35 / 3 / 16 / 1,5 |
| Clics YellowBall | `YellowBallBehavior` | `_clickBurst`, `_clickKick`, `_clickShake`, `_tremble`, `_calmDelay`, `_calmDuration` | 0,6 / 9 / 0,16 / 0,05 / 1 / 0,4 |
| Éclairs de la YellowBall | prefab `BallPoolManager`, enfant `ElectricBursts` | `_boltCount`, `_boltLength`, `_sparkCount`, `_sparkSpeed`, `_flashSize` | 12 / 2,8 / 60 / 13 / 6 |
| Allure des arcs | `ElectricArc.mat` | `_StrikeRate`, `_StrikeLight`, `_Drift`, `_Core`, `_Glow` | 0,9 / 0,75 / 1 / 0,11 / 0,3 |
| Anneaux des câbles | `ElectricArc.mat` | `_RingSpeed`, `_RingGap`, `_RingLength`, `_RingThickness` | 2,6 / 1,3 / 0,16 / 1,1 |
| Bouts des câbles | prefab `ElectricArcs`, et `ElectricArc.mat` | `_endThickness`, `_EndLength` | 2,6 / 0,5 |
| Simplification de loin | `CameraController` | `_simpleViewScale` | 3 |
| Distorsion des éclairs | `ElectricArcBend.mat` | `_Width`, `_Bend`, `_Gain` | 2,4 / 0,3 / 2,5 |
| Onde de la WhiteBall | `WhiteBallBehavior` | `_blastWave` | 3 |

## 4. Les forces, côte à côte

| Quoi | Vitesse donnée |
|---|---|
| Mur, boule qui arrive à moins de 5 | 15 |
| Mur, boule plus rapide | la même qu'à l'arrivée |
| Mur, BrownBall | 25 |
| Piston | 110 % de l'arrivée, 25 au maximum |
| Bumper (`_repulsionForce`) | 22 |
| Limite de toute boule libre (`_maxBallSpeed` de `BallSystem`) | 25 |

Les boules normales ont une masse de 1 et un frein de 3. La BrownBall a une masse de 5 et un frein de 0.

Mesuré par les tests :
- BrownBall : 0,7 s du milieu de la zone (35,5 x 20) au mur. Elle remonte à 7,7 à chaque rebond, contre 3,8 pour une RedBall lancée à 16.
- Piston : une RedBall à 15 donne 0, poussée par un Bumper de 0 à 3. Une BrownBall qui tombe de 3,5 donne 23, de 8 remplit tout : un rebond, une YellowBall. De 8, elle enfonce le plateau à 97 % et remonte à 11,4 du mur.

## 5. À regarder en premier

1. **Le shake et l'onde de la BrownBall.** Ils ne partent plus qu'en zoom rouge, mais à chaque rebond, toutes les 1,2 s environ. À juger de près.
2. **L'électricité du piston.** Elle se voit à tous les zooms. À juger en jeu, surtout avec plusieurs pistons.
3. **La production du piston.** Une YellowBall toutes les 1,1 s par piston tant qu'il a des RedBall. Peut-être trop.
4. **Un piston loin du mur.** Dans une zone de 20 de haut, posé à plus de 2 du mur, il peut encore renvoyer la BrownBall assez loin pour qu'elle parte vers le mur d'en face. Pas testé.
5. **BrownBall contre les autres machines.** Elle reste plaquée dessus sans rebondir.
6. **Jamais regardé en jeu** : le shake de la YellowBall, de la WhiteBall et de la fin du monde, et le Bumper qu'on traverse dans un tas de boules.

Idées déjà notées, pas faites : flash de bloom sur les explosions, slider Shake dans les Settings, petite distorsion à la duplication, fond en dithering.

## 6. À faire à la main dans Unity

- `DevLog.0.0.7` avait des changements non sauvés dans l'éditeur au moment de ce compact. La version sur `main` est celle du disque.
- Dans `DevLog.0.0.7`, sélectionner `CraftingManager`, clic droit sur `Recipes`, Revert. Sans ça, pas de recette du piston, donc pas de YellowBall.
- Le piston n'est pas encore dans le Codex du jeu.

## 7. Règles de travail

- Commits au format `type(scope): summary`, 72 caractères au plus, en anglais. Jamais de ligne « Co-Authored-By: Claude ».
- Pas de « code scotch » : quand on change une façon de faire, on enlève l'ancienne en entier. Pas de flag, pas de solution provisoire.
- C# : Allman, 4 espaces, `_camelCase` en privé, `/// <summary>`, commentaires en anglais simple. Ne pas supprimer les commentaires existants.
- La vitesse d'une boule passe par `BallPhysicsPassport` (`BallEntity.Throw` pour la lancer). Une boule n'a pas son propre `FixedUpdate`, tout passe par `BallSystem`. On ne fait pas `Destroy` sur une boule, on la rend à `BallPoolManager`.
- Garder la Render Queue et le Z Test par défaut des Shapes, sinon chaque forme devient un dessin de plus.
- Garder `com.unity.pipeline` en 1.1.0 : la 1.2.0 ne compile pas sur Unity 6000.3.
- Chaque changement se note dans `DEVELOPMENT_LOG.md`.
- Ne pas écrire dans une scène ouverte dans l'éditeur de l'utilisateur.

**Tests** : l'éditeur ouvert bloque le projet, donc on teste dans une copie (`Assets`, `Packages`, `ProjectSettings`, `Library`), aussi pour ne pas toucher à la save.

```
Unity.exe -batchmode -projectPath <copie> -runTests -testPlatform EditMode -testFilter "PistonTests;BallImpactTests;CameraShakeTests" -testResults out.xml -logFile out.log
```

Unity 6000.3.10f1. La suite entière prend environ 10 minutes : pendant le réglage, lancer seulement les tests touchés, et la suite entière une fois à la fin. Ne pas lancer deux Unity en même temps s'il reste moins de 4 Go de mémoire libre. Pour juger un VFX sans l'éditeur, un test temporaire peut rendre la caméra dans une image à quelques instants du choc.

## 8. Le board

Tableau « Out Of Nothing » (`a92e3e67-4986-479f-b328-096f98323f21`), règles dans `AGENTS.md`. Les cartes s'écrivent en phrases courtes et naturelles, avec « on ».

| Carte | ID |
|---|---|
| BrownBall | `341969c1-fd66-4fd2-9f5f-da925c0e2b09` |
| Piston | `5a734eb8-8f3d-44e6-8597-d76f0311ef0e` |
| YellowBall | `8e1691bc-2d51-46f6-aa51-cd64a1efb2a4` |
| Caméra immersive | `6e7875a3-6cf7-4fda-8725-4f35bb93a44f` |
| Physics | `fcafe905-fc76-43b0-a8e4-929389112f55` |
| Visuel | `f730e624-5e58-4b4f-b1b3-bd620885682d` |
| Bugs de drag entre boules et machines | `c493e845-8975-448d-83ff-bead96dde466` |

Sur la carte BrownBall, la tâche du feeling de poids et de magnétisme n'est pas cochée : c'est l'utilisateur qui décide.
