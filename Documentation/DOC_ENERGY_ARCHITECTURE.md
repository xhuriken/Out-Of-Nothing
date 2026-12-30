# Architecture du système d'énergie

Comment l'électricité circule entre les générateurs, les boules jaunes et les machines, et quel script fait quoi.

## 1. Vue d'ensemble

L'énergie voyage par **éclairs** entiers de 4 unités (`EnergyNetwork.SparkEnergy`). Un éclair met 2 ticks à arriver, quelle que soit la longueur de la ligne. Les réserves et les prix des machines sont des multiples de 4 : une barre jaune sur une machine vaut un éclair.

Tout se passe sur un tick, toutes les 0,1666 s (6 ticks par seconde, réglé dans les prefabs `Energy&Tick`). 4 ticks font un temps, 4 temps font une mesure. Sur un tick, toujours dans cet ordre :

1. `OnPrePowerTick`, **arrivées** : les éclairs partis 2 ticks plus tôt remplissent leur cible (`SparkFlights.Land`).
2. `OnPowerTick`, **frappes** : les machines qui ont fini leur élan paient et frappent, les machines hors tempo paient leur coût.
3. `OnPostPowerTick`, **départs** : `EnergyManager` lit la position de tous les nœuds, appelle `EnergyTopology.Step()`, remplit à nouveau les `EnergyNetwork` si un lien ou un nœud a changé, puis chaque réseau lance ses éclairs (`Launch`).
4. `OnTickEnd`, **élans** : les machines qui auront assez d'énergie pour leur prochaine frappe commencent leur élan. Elles comptent les éclairs déjà en route.

L'ordre compte : la centrifugeuse a un élan de 2 temps et ses derniers éclairs partent un temps avant sa frappe. Si l'élan était décidé avant les départs, elle les verrait un tick trop tard et raterait une mesure sur deux.

| Script | Rôle |
|---|---|
| `PowerTickManager` | Le métronome et l'ordre du tick. Garde le temps en trop d'un tick à l'autre (60 ticks en 10 s), avec au plus un tick de retard après un gel. |
| `EnergyManager` | La liste des nœuds, le déroulé du tick, le trajet des éclairs, le dessin des arcs. |
| `EnergyTopology` | Qui est relié à qui, dans quel réseau, à quelle distance d'un générateur, et par où passe un éclair. |
| `EnergyNetwork` | À qui va chaque éclair dans un groupe de nœuds reliés. |
| `SparkFlights` | Les éclairs en route. |
| `ElectricLinks`, `ElectricArcs` | L'apparence des liens, tous dans un seul maillage. |

## 2. Les nœuds

`IEnergyNode` est le contrat commun : position, rayons, `MaxStorage`, `CurrentEnergy` (la vraie réserve) et `Port`, un `SparkPort` qui reste sur le nœud toute sa vie : énergie en route, tour de service, moment du dernier éclair reçu ou de passage. Trois familles :

| Contrat | Exemple | Rôle dans la grille |
|---|---|---|
| `IEnergyProducer` | `GeneratorMachine` | Lance `SparksPerBeat` éclairs sur chaque temps : 1, 2 ou 4, donc 4, 8 ou 16 par mesure. |
| `IEnergyConsumer` | Red Materialisator, Clicker, Blue Oscillator | Prend un éclair si `AcceptsSparks` et s'il a la place, en comptant ceux en route. |
| `IEnergyStorage` (les deux à la fois) | `YellowBallBehavior`, `BatteryMachine` | Câble : garde les éclairs dont aucune machine ne veut et les rend quand les générateurs ne suffisent pas. |

Un nœud appelle `RegisterNode()` quand il s'active et `UnregisterNode()` quand il se désactive (détruit, ou rendu à la pool). C'est tout : il ne prévient pas quand il bouge ou quand le joueur le prend, l'`EnergyManager` le voit au tick suivant. Les rayons sont lus à l'enregistrement.

`UnregisterNode()` enlève tout de suite les liens et les arcs du nœud, et perd les éclairs en route vers lui. Les réseaux suivent au tick, avant tout transfert, donc un nœud mort n'est jamais utilisé.

## 3. Les liens (`EnergyTopology`)

Seules les distances comptent : ni physique, ni collider. La règle est à un seul endroit, `CanLink()` :

- Le rayon de connexion d'un nœud doit toucher le corps de l'autre.
- Deux générateurs ne se relient pas, deux consommateurs non plus. Une boule jaune se relie à tout.
- Un consommateur ne se relie qu'à son voisin valide le plus proche.
- Une machine tenue par le joueur est détachée. Une boule jaune tenue par le joueur reste reliée : on peut promener l'énergie d'un réseau à l'autre.
- Un lien ne se fait pas si un générateur ou une boule jaune se trouve entre les deux nœuds, dans le cercle qui a le lien pour diamètre, et peut se relier aux deux (`HasRelay()`). L'énergie passe par ce nœud, donc les réseaux sont les mêmes qu'avec tous les liens, et aucun arc ne traverse une boule.
- Un lien casse 0,1 unité plus loin qu'il ne se forme, pour ne pas clignoter à la limite.

`Step()` ne fait presque rien si aucun nœud n'a bougé de plus de 0,02. Sinon il range les nœuds dans une grille de cases, cherche les voisins dans les cases qui se touchent, puis parcourt les liens pour numéroter les réseaux et compter la distance au générateur le plus proche. Il ne renvoie `true` que si les réseaux sont à remplir. `FindPath()` donne la suite des nœuds entre la source et la cible d'un éclair, par le chemin le plus court.

L'aperçu pendant un déplacement (`FindPreviewLinks()`) utilise la même recherche, en faisant comme si le joueur lâchait maintenant. Il montre donc exactement les liens du prochain dépôt.

## 4. À qui va un éclair (`EnergyNetwork.Launch`)

1. **Les générateurs** lancent sur chaque temps, chacun 1, 2 ou 4 éclairs. Un générateur 16 fait exactement comme quatre petits côte à côte. Avec des départs entre les temps, les derniers éclairs de la mesure arriveraient après la frappe. L'éclair va à la machine la plus proche d'un générateur (`DistanceToSource`, en nombre de liens) qui a encore de la place.
2. **À la même distance, chacune son tour** : celle qui attend depuis le plus longtemps (`SparkPort.LastTurn`). S'il n'y en a pas assez, elles frappent toutes moins souvent et aucune ne s'éteint.
3. **Aucune machine preneuse** : l'éclair va dans le câble le plus proche qui a de la place, boule jaune ou batterie. Sinon le générateur garde son éclair, rien ne s'accumule.
4. **Les câbles n'apportent que ce que les générateurs ne peuvent pas apporter à temps.** Tant que le courant suffit, une boule jaune ou une batterie garde ses éclairs. Sinon, du plus loin au plus proche : chaque batterie rend un éclair par temps (`GivesAlone`), les boules jaunes d'un réseau en rendent un par temps à elles toutes.

Pour le savoir, `FindLateMachine()` regarde les quatre temps qui viennent. Chaque machine dit l'énergie qu'il lui faut (`IEnergyConsumer.GetNeed(beats)`) : le prix de ses frappes sur le temps, la moitié de sa réserve pour les autres, toute sa réserve pour le Défibrillateur. Une machine est en retard si les générateurs, qui servent d'abord les plus proches, n'ont pas assez de temps pour elle. Une boule grise veut donc dire : ici, le courant ne suffit pas, ou il n'y a aucune marge pour la remplir.

Une machine garde ce qu'elle a reçu. Pas pleine à son temps, elle rate sa frappe et continue de se remplir. Avec un générateur (4 éclairs par mesure) :

| Montage | Frappes par mesure |
|---|---|
| 2 rouges en ligne | 1 et 1 |
| 3 rouges en ligne | 1, 1 et 0 |
| rouge puis bleue | 1 et 0,5 |
| 2 bleues à la même distance | 0,5 et 0,5 |
| centrifugeuse | 0,5 |

Le tableau complet est dans `EnergyNetworkTests`.

## 5. L'affichage

Tout ce qui se voit se compte en temps (`PowerTickManager.BeatTime`), donc tout reste calé sur la musique.

- **Jauges** (`BeatGauge`) : une barre par éclair (`MachineEntity.Bars`) : du prix pour une machine sur le temps, de la réserve pour les autres et les batteries, de la mesure pour un générateur. Chaque éclair qui part éteint une barre du générateur, chaque éclair reçu en allume une sur la machine. Le générateur est de nouveau plein un demi-temps avant la mesure. Une machine sur le temps qui n'a pas son prix et ne reçoit plus rien depuis deux mesures est éteinte. Les 4 places des boules verte et de feu ne bougent pas.
- **Arcs** : `EnergyManager.LateUpdate` vide le maillage d'`ElectricArcs`, y ajoute les arcs à montrer, puis l'envoie à la carte graphique. Il le refait toutes les 0,04 s, et entre-temps seulement si un nœud, un lien ou un éclair a changé. Le maillage ne contient que les deux bouts de chaque arc et l'heure de départ de ses trois derniers éclairs : `ElectricArc.shader` fait le reste à chaque image. Les liens hors de la caméra n'y sont pas.

L'état est propre à chaque lien :

- **Sombre** : le lien sert, un éclair y est passé depuis moins de deux mesures.
- **Impulsion claire** : un éclair passe. Chaque boule jaune s'éclaire à son passage.
- **Gris** : aucun éclair depuis deux mesures.
- **Aperçu** : les arcs d'un nœud tenu par le joueur. Jaune sombre si les deux côtés auraient du courant, gris sinon.

L'arc va d'un bord à l'autre des deux nœuds. De loin il perd ses détails, voir `CameraController.Simplicity`. Il devient transparent puis fin avec la distance. La couleur est dans les sommets du maillage, donc mille arcs coûtent un seul dessin.

## 6. Les machines (`MachineEntity`)

- `Awake` : cherche les composants. La physique peut appeler la machine entre `OnEnable` et `Start`.
- `OnEnable` / `OnDisable` : le seul endroit où la machine entre dans la grille et s'abonne aux ticks, ou en sort. Une machine sans `IEnergyConsumer` ni `IEnergyProducer` (Bumper, Multi Selector) ne fait ni l'un ni l'autre.
- `IsPowered` : vrai avec de l'énergie en réserve ou un éclair reçu depuis moins de deux mesures. Une machine lente ne s'éteint pas.
- `OnTickExecuted` : l'action de la machine, seulement si elle n'est pas tenue par le joueur.

**Ajouter une machine électrique :** hériter de `MachineEntity`, implémenter `IEnergyConsumer` ou `IEnergyProducer`, écrire l'action dans `OnTickExecuted`. Les réserves et les prix sont des multiples de 4, sinon la machine peut rester bloquée : pas assez pour agir, et pas la place pour un éclair. Une machine qui frappe sur le temps hérite plutôt de `GridMachine`.

## 7. Déboguer

- `Enable Logs` sur l'`EnergyManager` allume les messages de toute l'électricité. Éteint, aucun texte n'est construit.
- Les gizmos de l'`EnergyManager` montrent les liens, avec une couleur par réseau.
- Tests : `Assets/_Project/Tests/Editor/EnergyTopologyTests`, `EnergyNetworkTests` et `EnergyManagerTests`.
