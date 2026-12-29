# Architecture du système d'énergie

Comment l'électricité circule entre les générateurs, les boules jaunes et les machines, et quel script fait quoi.

## 1. Vue d'ensemble

Tout se passe sur un tick, toutes les 0,1666 s (6 ticks par seconde, réglé dans les prefabs `Energy&Tick`). Sur un tick, dans cet ordre :

1. `PowerTickManager` lance `OnPowerTick` : les générateurs stockent leur production, les machines agissent si elles ont assez d'énergie.
2. `PowerTickManager` lance `OnPostPowerTick` : `EnergyManager` lit la position de tous les nœuds et appelle `EnergyTopology.Step()`.
3. Si un lien ou un nœud a changé, `EnergyManager` remplit à nouveau les `EnergyNetwork`.
4. Chaque `EnergyNetwork` déplace l'énergie du tick, en une fois (`Distribute()`).

Entre deux ticks, l'énergie ne bouge plus. Seul l'affichage continue : le dernier transfert est montré petit à petit, donc le joueur voit un flux continu.

| Script | Rôle |
|---|---|
| `PowerTickManager` | Le métronome. Garde le temps en trop d'un tick à l'autre (60 ticks en 10 s), avec au plus un tick de retard après un gel. |
| `EnergyManager` | La liste des nœuds, le déroulé du tick, le dessin des arcs. |
| `EnergyTopology` | Qui est relié à qui, dans quel réseau, à quelle distance d'un générateur. |
| `EnergyNetwork` | Le partage de l'énergie dans un groupe de nœuds reliés. |
| `ElectricArcs` | L'apparence des arcs, tous dans un seul maillage. |

## 2. Les nœuds

`IEnergyNode` est le contrat commun : position, rayons, `MaxStorage`, `CurrentEnergy` (la vraie réserve) et `LastTransfer` (énergie reçue ou donnée au dernier tick, pour l'affichage). Trois familles :

| Contrat | Exemple | Rôle dans la grille |
|---|---|---|
| `IEnergyProducer` | `GeneratorMachine` | Générateur : donne au plus `OutputTransferSpeed` par tick. |
| `IEnergyConsumer` | Red Materialisator, Clicker, Blue Oscillator | Consommateur : prend au plus `InputTransferSpeed` par tick. |
| `IEnergyStorage` (les deux à la fois) | `YellowBallBehavior` | Câble : prend, garde et rend l'énergie. |

Un nœud appelle `RegisterNode()` quand il s'active et `UnregisterNode()` quand il se désactive (détruit, ou rendu à la pool). C'est tout : il ne prévient pas quand il bouge ou quand le joueur le prend, l'`EnergyManager` le voit au tick suivant. Les rayons sont lus à l'enregistrement.

`UnregisterNode()` enlève tout de suite les liens et les arcs du nœud. Les réseaux suivent au tick, avant tout transfert, donc un nœud mort n'est jamais utilisé.

## 3. Les liens (`EnergyTopology`)

Seules les distances comptent : ni physique, ni collider. La règle est à un seul endroit, `CanLink()` :

- Le rayon de connexion d'un nœud doit toucher le corps de l'autre.
- Deux générateurs ne se relient pas, deux consommateurs non plus. Une boule jaune se relie à tout.
- Un consommateur ne se relie qu'à son voisin valide le plus proche.
- Une machine tenue par le joueur est détachée. Une boule jaune tenue par le joueur reste reliée : on peut promener l'énergie d'un réseau à l'autre.
- Un lien ne se fait pas si un générateur ou une boule jaune se trouve entre les deux nœuds, dans le cercle qui a le lien pour diamètre, et peut se relier aux deux (`HasRelay()`). L'énergie passe par ce nœud, donc les réseaux sont les mêmes qu'avec tous les liens, et aucun arc ne traverse une boule.
- Un lien casse 0,1 unité plus loin qu'il ne se forme, pour ne pas clignoter à la limite.

`Step()` ne fait presque rien si aucun nœud n'a bougé de plus de 0,02. Sinon il range les nœuds dans une grille de cases, cherche les voisins dans les cases qui se touchent, puis parcourt les liens pour numéroter les réseaux et compter la distance au générateur le plus proche. Il ne renvoie `true` que si les réseaux sont à remplir.

L'aperçu pendant un déplacement (`FindPreviewLinks()`) utilise la même recherche, en faisant comme si le joueur lâchait maintenant. Il montre donc exactement les liens du prochain dépôt.

## 4. Le partage (`EnergyNetwork.Distribute`)

1. **Offre et demande.** Chaque générateur offre `min(OutputTransferSpeed, réserve)`. Chaque machine demande `min(InputTransferSpeed, place libre)`.
2. **Phase A.** Les générateurs remplissent les câbles, du plus proche au plus loin.
3. **Phase B.** Ce qui reste va aux machines.
4. **Phase C.** S'il manque de l'énergie, les câbles la donnent, du plus loin au plus proche.
5. **Prorata.** S'il en manque encore, chaque machine reçoit la même part de sa demande. Les générateurs paient aussi au prorata.

Ce qui sort des générateurs et des câbles est égal à ce qui entre dans les câbles et les machines.

Le manque d'énergie ralentit aussi les machines (`Efficiency`, lu par `MachineEntity.NetworkEfficiency`). Avec un générateur qui produit 1 par tick et des Red Materialisators qui demandent 0,5 :

| Machines | Part reçue | Vitesse |
|---|---|---|
| 2 | 100 % | 100 % |
| 3 | 66,6 % | 50 % |
| 4 | 50 % | 5 % |
| plus | moins de 50 % | chute jusqu'à 1 % |

## 5. L'affichage

`PowerTickManager.Smooth(énergie, dernierTransfert)` donne la valeur à montrer. Les jauges des machines (`MachineEntity.ShownEnergy`) et la couleur des boules jaunes passent par là. Le gameplay et la sauvegarde lisent toujours `CurrentEnergy`.

Les arcs n'ont pas d'`Update` : `EnergyManager.LateUpdate` vide le maillage d'`ElectricArcs`, y ajoute les arcs à montrer, puis l'envoie à la carte graphique. Il le refait toutes les 0,04 s, et entre-temps seulement si un nœud ou un lien a changé. Le maillage ne contient que les deux bouts de chaque arc : `ElectricArc.shader` lui donne sa forme et la fait bouger à chaque image. Les liens hors de la caméra n'y sont pas.

- **Doré et tremblant** : le réseau a de l'énergie et sert une machine (elle se remplit ou elle est pleine).
- **Gris et droit** : le lien existe, mais rien ne circule. Il suit ses nœuds à chaque image.
- **Aperçu** : les arcs d'un nœud tenu par le joueur. Dorés si les deux côtés ont de l'énergie.

L'arc va d'un bord à l'autre des deux nœuds. Il part du côté d'où vient l'énergie : ses anneaux montrent le sens. De loin il perd ses détails, voir `CameraController.Simplicity`. Il devient transparent puis fin avec la distance. La couleur est dans les sommets du maillage, donc mille arcs coûtent un seul dessin.

## 6. Les machines (`MachineEntity`)

- `Awake` : cherche les composants. La physique peut appeler la machine entre `OnEnable` et `Start`.
- `OnEnable` / `OnDisable` : le seul endroit où la machine entre dans la grille et s'abonne aux ticks, ou en sort. Une machine sans `IEnergyConsumer` ni `IEnergyProducer` (Bumper, Multi Selector) ne fait ni l'un ni l'autre.
- `OnTickExecuted` : l'action de la machine, seulement si elle n'est pas tenue par le joueur.

**Ajouter une machine électrique :** hériter de `MachineEntity`, implémenter `IEnergyConsumer` ou `IEnergyProducer`, écrire l'action dans `OnTickExecuted`. Rien d'autre à brancher.

## 7. Déboguer

- `Enable Logs` sur l'`EnergyManager` allume les messages de toute l'électricité. Éteint, aucun texte n'est construit.
- Les gizmos de l'`EnergyManager` montrent les liens, avec une couleur par réseau.
- Tests : `Assets/_Project/Tests/Editor/EnergyTopologyTests`, `EnergyNetworkTests` et `EnergyManagerTests`.
