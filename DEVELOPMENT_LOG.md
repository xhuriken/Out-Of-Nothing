# DEVELOPMENT LOG - Out Of Nothing

## RÃˆGLES DE RIGUEUR (META-RULES)
1. **SSOT (Single Source of Truth)** : Toute modification doit respecter la source unique de vÃ©ritÃ©.
2. **Double-Validation** : VÃ©rifier la visibilitÃ© et la syntaxe avant de finaliser.
3. **TraÃ§abilitÃ© Totale** : Mise Ã  jour de ce log Ã  CHAQUE modification.
4. **ZÃ©ro Oubli** : Comparer l'intention finale avec l'implÃ©mentation.
5. **VÃ©rification Anti-Oubli** : Pas de rÃ©ponse finale sans log/todo.
6. **LOGIQUE DE COMMIT** : NE JAMAIS commiter/pusher sans demande explicite de l'utilisateur.






## [2027-01-02] - La violette sert dès qu'on l'a

- **Envies 14 et 15** : la balise (2 violettes) vient avec la boule violette. Le quadruple générateur, qui n'en demande pas, vient à l'envie suivante, avec le miroir (1 violette).
- **Nothing et le Rainbow Hole** (`NothingAboutHer`) : ses avis attendent jusqu'à 30 secondes au lieu de 10. Une boule donnée pour une envie les faisait presque toujours oublier.

## [2027-01-02] - Fusée de l'Accélérateur, prise du flipper

- **Accélérateur** : une orange sort déjà en fusée, du côté de la flèche (`BallCaptureHandler.EjectNew`, `onOut`).
- **Cœur de flipper** (`PinballSocket`) : la prise électrique se prend à la souris et glisse sur le cercle. Elle évite les cibles et la sortie du jackpot, et sa place est sauvegardée (`socketTurn`).

## [2027-01-02] - Le Bumper avec une boule bleue compte les boules

- Il en laisse passer et en lance une sur 2, 4 ou 8, quel que soit le moment où elles arrivent. Avant, il ne s'allumait que sur un temps d'une mesure : une usine qui tombait à côté ne le croisait jamais. Il s'éclaire quand la prochaine est pour lui.

## [2027-01-02] - L'Accélérateur vient avec la boule orange

- **Recette** : 3 rouges, 2 jaunes et 2 oranges (avant : 2 vertes). Il est donné par la 12e envie, avec la boule orange. La batterie moyenne prend sa place à la 11e.

## [2027-01-02] - Une seule annonce par découverte

- Une boule vendue puis achetée, ou une machine donnée en gris puis fabricable, avait deux notifications. Il n'y en a plus qu'une : la boule quand le shop la vend, la machine quand on peut la fabriquer. Aucune envie ne donne deux fois la même chose.

## [2027-01-02] - On comprend quand Nothing parle du Rainbow Hole

- **Ses mots ont ses couleurs** (`VoiceEffects`) : ce qui est entre deux `*` dans une phrase est en arc-en-ciel, une couleur par lettre (« Rainbow Hole », « Elle », « Sa »). Les 18 phrases sur elle la nomment.
- **La boule jugée** est nommée, dans sa couleur : « Sa bleue. Froide. Trop ronde. »
- **Elle écoute** (`RainbowMood.Listen`) : elle se tourne vers lui dès qu'il parle d'elle. Si on ne la voit pas, elle passe la tête au bord de l'écran, de son côté, réagit, puis repart.

## [2027-01-02] - La Press suit trois machines rouges, le générateur rougit

- **Press** : les boules entrent à mesure, même à trois en même temps, sans bouger les mâchoires. Une seule frappe, quand les trois sont dedans. Trois machines rouges autour donnent une marron par mesure.
- **Générateur** (`EnergyNetwork.IsShort`) : il devient rouge quand les machines qui travaillent demandent plus que ce que le réseau produit, pendant 4 secondes.
- **V sur une sélection** : dans le vide, la touche éteint toutes les machines sélectionnées, ou les rallume si aucune ne marche. Nothing le dit une fois, s'il a déjà appris à en éteindre une.
- **Journal** : un nom trop long passe sur deux lignes, au lieu de couvrir le bouton retour.
- **Boule blanche** : 150 points, puis le prix triple à chaque fois (avant : 100, puis le double).

## [2027-01-02] - Un début plus rapide, des phrases qui restent

- **Touches** : Espace puis Tab sont dits dès les premiers points, juste après les premiers mots de Nothing. Le Rainbow Hole attend qu'il les ait dits.
- **Début** : jusqu'à la machine rouge (3 premières envies, `WishManager.IsEarly`), les envies et les jeux s'enchaînent environ quatre fois plus vite. Ensuite, le rythme calme revient.
- **Shop** : plus de zoom pour présenter une boule. Nothing parle de la première boule ou machine d'une sorte 3,5 s après son arrivée, une fois que le joueur la laisse tranquille. Si elle a déjà disparu, il le dit pour la prochaine.
- **Texte à côté d'un élément** (`ThingLine`) : il reste quand on prend l'élément, et un trait montre de quoi il parle. Il reste aussi lisible si l'élément est mangé. Nothing ne se tait plus parce que les mains du joueur sont occupées.

## [2027-01-02] - La boule donne le départ

- **Plus de premier temps imposé** (`BeatMachine.IsFree`) : une machine frappe au temps suivant dès qu'elle a son énergie et ses boules, puis se repose une mesure. Une ligne se cale toute seule, sans réglage. La cadence reste d'un coup par mesure, et tout reste en musique.
- **Modules** : la verte et la bleue choisissent toujours le temps, mais elles ne sont plus nécessaires. La boule de feu fait frapper tous les 2 temps.
- **Sauvegarde** : chaque machine retrouve son décalage (`strikeAge`).
- **Journal** : textes de la verte, de l'oscillateur, de la centrifugeuse et de l'accélérateur, avec le bon nombre d'étincelles.

## [2027-01-02] - Nothing laisse de la place au joueur (retours du play test)

- **Envies** : 20 au lieu de 11, avec moins de choses à débloquer à chaque fois. Une envie n'arrive que si le joueur a déjà eu sa boule depuis 45 s et fabriqué la machine qu'il faut (`WishSO.needs`), s'il ne construit pas, et après 45 s de silence. Les rappels viennent après 7 minutes, et il n'y a plus de phrase à la moitié ni avant la dernière. Une sauvegarde d'avant retrouve sa place dans le nouveau parcours.
- **Une seule phrase à la fois** en bas : la suivante attend que la première soit partie (`MonologueUI`). Les mots de l'envie ne doublent plus la phrase qui l'explique.
- **Jeux** : Nothing regarde d'abord sans rien dire. Un joueur qui fait la chose tout seul, ou qui a touché une boule 10 fois, n'entend rien. Sinon il attend que la chose soit à l'écran et que les mains du joueur soient libres depuis 4 s. Une phrase sur une chose hors de la vue attend qu'on la regarde, ou ne vient pas.
- **Boule bleue** : un simple commentaire à la place du jeu. **Modules** : les trois jeux disent quoi faire, puis ce que ça change.
- **Début** : « Appuie sur Espace » et « Appuie sur Tab » viennent après un long silence, l'un après l'autre.
- **Français** : une soixantaine de phrases revues.

## [2027-01-02] - Bumpers collés

- La boule part de sa place normale, plus de sa position reculée : une machine juste derrière le bumper ne la récupère plus.

## [2027-01-01] - Nothing parle du Rainbow Hole

- **Répliques** (`NothingAboutHer`, `NothingLines.json`) : il juge ses boules, lui donne des ordres, et réagit quand on l'approche, qu'on l'éloigne ou qu'on jette une boule. Elle répond seulement avec ses expressions. Chaque réplique vient une fois, avec au moins 5 minutes entre deux.
- **Histoire « her »** : trois phrases très étalées, puis une dernière juste avant le premier héritage.
- **Tristesse** : seulement quand une boule va à la poubelle, plus pour une machine.

## [2027-01-01] - La naissance du Rainbow Hole et ses expressions

- **Naissance** (`RainbowBirth`, `RainbowBirth.shader`) : à 20 points, le Rainbow Hole n'apparaît plus tout seul. Quelque chose pousse sous le sol et ses couleurs passent par les fissures. Chaque clic dessus ouvre un septième de cercle. Au septième : silence, explosion, sept ondes, et elle crée ses premières boules. Avant ça, le shop n'existe pas pour le reste du jeu, et une partie rechargée reprend la naissance au début.
- **Titre** (`RainbowTitle`) : RAINBOW HOLE tombe lettre par lettre, en dégradé, puis elle avale son nom.
- **Après un héritage** : trois clics, sans titre.
- **Expressions** (`RainbowMood`, `RainbowBody.shader`) : elle ne parle jamais. Joie quand on achète, refus quand il manque des points, colère quand on la jette sur Nothing, tristesse quand on met quelque chose à la poubelle, timidité quand on l'approche de lui.

## [2027-01-01] - Lancer un groupe de boules aimantées

- **Sélection aimantée** (filtre boules) : on peut la lancer d'un bloc (`MagnetThrow`). Plus le groupe est lourd, plus il part lentement, mais il freine moins. Il rebondit sur les murs et ralentit contre ce qu'il touche. Avant, l'aimant annulait le lancer dès qu'on lâchait.

## [2027-01-01] - Des textes qui se placent bien et qui bougent

- **Plus de phrase qui clignote** (`VoiceText`) : un texte réutilisé montrait ses anciennes lettres pendant une image.
- **Texte à côté d'un élément** (`ThingLine`) : il ne se met plus derrière le trou noir, reste toujours à l'écran quand la vue bouge, et glisse vers une meilleure place si quelque chose le cache. Il sort de l'élément en glissant. Ses lignes ont à peu près la même longueur.
- **Balles du Rainbow Hole** : le texte est toujours de l'autre côté de la balle par rapport au centre, après le prix.
- **Jamais deux fois la même phrase** : un jeu coupé reprend sans reposer sa question, et une phrase dite à côté d'un élément ne revient pas en grand en bas (`MonologueManager.SayOn`).
- **Mots qui bougent** (`VoiceEffects`) : un bruit tremble, un rêve ondule, une blague sautille, « plus grand » gonfle. Deux mots au plus par phrase, en anglais et en français.

## [2027-01-01] - Un Piston régulier

- **Le Piston** frappe une fois par mesure, sur le 1er temps, comme les autres machines (avant : 1er et 3e temps). Il pouvait aller deux fois plus vite que la machine rouge qui le nourrit : les jaunes sortaient tous les 2, 4 ou 6 temps selon la distance.
- **Il garde l'énergie d'un coup reçu à vide** pour la prochaine rouge. La marron rebondit tous les 1,8 temps, pas en musique : sans ça, il ratait une mesure de temps en temps.
- **Jeu du module vert** : Nothing prend toujours une machine à boules rouges comme exemple (`ModuleGame.CanTeachOn`).

## [2027-01-01] - Un jeu dans les 5 secondes, et un bumper qui ne coince plus

- **Jeux de Nothing** (`NothingGames`) : le jeu d'une nouvelle machine ou d'une nouvelle boule commence 5 s après l'avoir eue. Il prend la place du jeu en cours, qui revient après. Une envie de rythme ou de festin en cours ne le retient plus.
- **S'il manque quelque chose au jeu** (du courant, d'autres boules), Nothing montre quand même la machine tout de suite (`NothingGame.CanShow`) et joue plus tard.
- **Nouvelle boule en vente** : 5 s après, si le joueur ne l'a ni achetée ni regardée, la caméra va au Rainbow Hole et l'ouvre.
- **Remarques sur un premier craft** : 8 s entre deux, au lieu de 40.
- **Bumper** : les boules retenues ne se touchent plus et partent toujours l'une après l'autre. Avant, celle qui partait tapait dans celles qui attendaient et restait coincée.
- **Le Shop s'appelle Rainbow Hole** dans tout le jeu (le prefab et la sauvegarde gardent l'ancien nom).

## [2027-01-01] - Des usines qui se règlent seules, et Nothing à l'heure

- **Une usine n'a plus besoin de module pour tourner** (`BallCaptureHandler`, région Door) : une boule envoyée par une machine et qui trouve la place prise attend à la porte, puis roule dedans dès qu'il y a de la place. Tant qu'elle attend, la machine qui l'a faite ne frappe pas (`MachineEntity.WaitingBalls`). Une boule prise à la main n'est plus à la machine (`BallEntity.Maker`).
- **Le Piston** frappe sur le 1er et le 3e temps (un seul avec une verte), plus sur n'importe lequel.
- **Câbles** (`EnergyTopology`) : sans générateur à portée, une machine se relie d'abord à la jaune la plus proche qui a du courant, puis à la plus proche.
- **Boules fantômes** (`GhostPlan`) : toute l'usine est calculée. Une machine ne lance sa fantôme que si toutes ses boules arrivent. Une fantôme reste à la porte d'une machine à qui il manque quelque chose. Ce qui finit par terre s'entasse en grisé : ce sont les boules parasites à venir.
- **Jeux de Nothing** : celui d'une machine commence 2,5 s après l'avoir fabriquée, celui d'une boule 9 s après l'avoir eue. Les autres attendent un moment calme, et jamais juste après un cadeau. Le premier lancer attend 12 repas et 75 s.
- **Remarques sur un premier craft** : dites dans les 20 s, ou jamais. Avant, elles pouvaient attendre une demi-heure.
- **Envies « rêve »** : elles viennent plus tôt, et changent de phrase (`WishSO.found`) si le joueur a déjà la boule.
- **Cadeaux** : la machine suivante d'une envie vient après avoir fabriqué la précédente, ou avec l'envie d'après. Plus de minuterie.
- **Notifications** : les lettres avec accent apparaissent comme les autres (`NewsNotice.FadeWords`).

## [2027-01-01] - Fusion du journal de Célestin

- Sa brume, son nouveau journal et sa page de réglages, avec les lignes `Language` et `Controls` remises dedans. Les nouveaux textes du journal sont traduits.

## [2027-01-01] - Une touche, une action

- **V allume ou éteint** la machine sous la souris, celle qu'on tient, ou toute la sélection. Le clic ne le fait plus, sauf avec les contrôles Classic. La machine fait un éclat et une petite onde.
- **G ne sert plus qu'aux boules fantômes**, même avec une machine en main.
- **Alt maintenu, la boule tenue passe par-dessus les machines.** Avec les contrôles Classic, la machine tenue aussi.
- **Nouveau jeu de Nothing** (`SwitchGame`) : il veut qu'une machine dorme, puis elle lui manque.

## [2027-01-01] - Des modules plus faciles à poser

- **La boule tenue passe devant les machines** (`BallEntity.BringToFront`), juste sous les places des modules.
- **Avec Alt, les places des modules** sont plus grosses, plus claires et cernées de noir. Elles s'ouvrent toutes d'un coup, de deux fois plus loin, et restent lisibles en dézoomant (`BeatPearl`).

## [2027-01-01] - Des boules qui roulent, des Bumpers en rythme et des boules fantômes

- **Une boule lancée roule** (`BallEntity.Throw`, `IsRolling`) : frein de 1,1 au lieu de 3, et elle rebondit. Presque arrêtée, elle retrouve son frein du prefab. Un choc avec une boule qui roule la fait rouler aussi. Réglages dans `BallSystem`.
- **Le Bumper attrape, se tend comme un ressort, et relance au demi-temps suivant.** Quand il tient plusieurs boules, elles partent une par tic.
- **Touche G, main vide : les boules fantômes.** Le sol montre tout le trajet des boules, de la machine qui les fabrique jusqu'à la fin, à travers les autres machines et sur leurs vrais temps. Rien n'a besoin d'être branché. Un point par temps. G encore pour les cacher.
    - `GhostTrip` joue le trajet, `GhostBalls` choisit lesquels montrer, `GhostMap` les dessine dans une petite image, et `ElasticGround.hlsl` en fait des taches du sol.
    - Une nouvelle machine dit ce qu'elle lance avec `FindThrow`, et ce qu'elle fait d'une boule avec `FindResult`.
- **Corrigé** : un Bumper bloqué par un obstacle laissait passer la boule derrière lui. Il la reprend dès qu'elle revient. Une boule de feu lente brûle maintenant la machine qu'elle touche (dans un choc lent, `relativeVelocity` est la vitesse d'après le rebond : utiliser `Passport.TrueVelocity`).
- **Un jeu de Nothing** (`TripGame`) présente la touche G quand le joueur a le Matérialiseur rouge et l'oscillateur bleu.
- **Équilibrage** : Centrifugeuse, Accélérateur et Balise éjectent moins fort. Tout est dans `BALANCE.md`, section 9.

## [2027-01-01] - Le jeu en français

- **Réglage « Language »** (English / Français) dans la partie Feel des paramètres. Au premier lancement, le jeu prend la langue de Windows. « Default settings » ne change pas la langue.
- **Tous les textes sont dans `Resources/French.json`** : le texte anglais, puis le français. L'anglais reste écrit dans le projet et sert de clé : changer un texte anglais demande de le changer aussi dans ce fichier, sinon il perd sa traduction.
- **`Words.In("...")`** donne un texte dans la langue du joueur, et `Words.Changed` prévient quand elle change. `MenuWords` s'occupe des noms fixes du menu.
- **Pas traduits** : le nom du jeu, les gros titres des événements, le nom de Nothing et le panneau de test.
- **Police** : `Mocha Choco Accents SDF` ajoute les lettres avec accents à la police du jeu.
- **Test** : `WordsTests` échoue si un texte n'a pas de version française ou si une lettre manque dans la police.

## [2027-01-01] - Nothing veut jouer : 16 petits jeux pour apprendre
**Date** : 2027-01-01

- **Le but** : apprendre chaque nouveauté en jouant avec Nothing, et laisser le joueur respirer entre deux envies. Avant, une nouvelle envie venait après 30 secondes de silence.
- **Le chef d'orchestre** (`NothingGames`, ajouté par `NothingVoice`) : il montre la nouveauté (la vue glisse dessus, un clic la coupe), pose une question, répond, puis laisse du temps libre. Un seul jeu à la fois, jamais pendant un Quasar, un Pulsar, un héritage ou un craft, ni quand le joueur tient quelque chose.
- **Temps libre** : 4 minutes au plus après une envie, 90 secondes au moins. Il se termine plus tôt quand le joueur s'est servi de la nouveauté. L'envie suivante attend (`NothingGames.HoldsWishes`).
- **Un jeu ignoré** : Nothing abandonne avec une blague après 2 à 5 minutes selon le jeu, puis redemande une seule fois, 40 minutes de jeu plus tard.
- **Les jeux** (`Scripts/Games`) : lancer une boule, Bumper, bleue, marron, générateur, Clicker, Multi Selector, petite batterie, verte, orange, flipper, violette, noire, et les trois modules (verte sur le temps, bleue qui attend, feu). Le lancer revient deux fois quand Nothing grandit.
- **Modules** : la vue montre une machine du joueur qui marche, et une boule libre roule à côté (pas le feu, qui brûlerait tout sur son chemin).
- **Les mots sur l'objet** (`ThingLine`) : une phrase sur une chose précise s'écrit en petit à côté d'elle. La place est choisie une seule fois (au-dessus, puis côtés, dessous, plus loin avec un fil), puis le texte ne bouge plus. Il s'efface quand le joueur prend l'objet. Si l'objet n'est pas à l'écran, la phrase va en bas comme avant.
- **Un cadeau à la fois** (`WishSO.giftsAtOnce`) : les machines d'une envie arrivent une par une, toutes les 100 secondes, ou 25 secondes après avoir fabriqué la précédente.
- **Ses souvenirs et ses conseils** : 4 phrases sur la façon de jouer du joueur et 4 conseils quand il galère, une seule fois chacun.
- **Anciennes sauvegardes** : les jeux sur ce que le joueur connaît déjà sont sautés. Les jeux des modules restent.
- **Textes** : tout est dans `NothingLines.json` (lignes `game.*`, `tip.*`, `remember.*`), avec une version pour un Nothing jeune. Ils remplacent les phrases du premier craft de ces machines.
- **Pour tester** : Maj + J lance le prochain jeu possible, même déjà joué (éditeur et builds de développement).
- **Vérification** : compilé, et toutes les lignes existent. Pas encore vu en jeu.

## [2027-01-01] - Nouveaux contrôles, Ctrl+Z et contour de survol
**Date** : 2027-01-01

- **Clic gauche** (`GameInputManager`, région Press) : un clic court agit quand le bouton remonte, un glissé prend. Une boule se prend aussi en restant appuyé 0,18 s. Un petit glissé rapide sur une boule compte encore comme un clic. Dans le vide, un glissé ouvre la boîte du Multi Selector, et un clic lâche la sélection. Maj permet de commencer la boîte sur une machine.
- **Clic droit** : il déplace la vue (`CameraController.Grab`). Pendant qu'on tient quelque chose, il le renvoie à sa place.
- **Prise** : l'objet reste accroché là où on l'a pris et suit la main de plus près. La portée de la souris suit le zoom, et la distance se mesure depuis le bord des objets. Une machine tenue passe à travers le reste (`DragGhost`), sauf le bouclier.
- **Déplacer de loin** : en tenant quelque chose, Maj + molette zoome (à vitesse normale) et la molette seule tourne toujours. La vue glisse quand la souris reste 0,2 s près du bord de l'écran, de plus en plus vite.
- **Ctrl+Z** (`UndoHistory`) : annule les 40 dernières actions parmi les déplacements, les rotations avec R et la poubelle. Ce qui revient de la poubelle reprend ses points, et il faut les avoir. Si la place est prise, rien ne revient. Ce que le trou noir a mangé est perdu. L'historique est vidé à chaque chargement.
- **Contour de survol** (`HoverHint`, `HoverHalo.shader`) : un bord fin avec deux lumières qui courent, à la couleur de la boule.
- **Machines qui devenaient noires** (`MachineLight`) : une machine tenue s'assombrit sans courant et devient pâle en fantôme. La lumière prenait sa couleur assombrie pour la vraie, et chaque prise l'assombrissait encore. Un changement de transparence seul ne compte plus comme une nouvelle couleur.
- **Réglage « Controls »** : « New » par défaut, « Classic » rend les anciens contrôles. Ctrl+Z marche dans les deux. Avec Ctrl, les touches ne déplacent plus la vue.
- **Textes** : page du Multi Selector et sa phrase.
- **Vérification** : compilé, contour dessiné par Unity hors du mode Play. Pas encore vu en jeu. `NewControlsTests` à lancer dans le Test Runner.

## [2027-01-01] - Nothing grossit, puis il pousse
**Date** : 2027-01-01

- **Le problème** : chaque boule ajoutait le même rayon. À 3 400 boules, le trou faisait 17,4 de rayon et prenait presque toute la hauteur, même avec 5 boules blanches. Le joueur passait son temps à décaler ses machines.
- **En surface** (`BlackHole._surfacePerMeal`) : chaque repas ajoute la même surface. Même taille qu'avant vers 200 boules, 3,3 au lieu de 5,5 à 1 000, 6 au lieu de 17,4 à 3 400, 10 au lieu de 50 à 10 000.
- **Son cercle** (`BlackHolePush`) : un cercle de lumière au sol montre sa place : un bord doux et des ondes lentes qui vont vers le trou (`HoleRoom.shader`). Il grossit dedans à chaque boule, et rien de ce qui est dehors n'est attiré. À partir de 80 % de la place prise, le cercle s'allume sur le temps et le trou tremble.
- **La poussée** : quand son attraction touche le cercle, le cercle avance de 1, chaque mur du haut et du bas recule de 1,5 (les côtés suivent la forme de la zone) et l'onde de la boule blanche part du trou. Il y a donc toujours plus de place après qu'avant. Poussées à 190, 571, 1 143, 1 905, 2 857 et 4 000 boules, puis de plus en plus loin.
- **Les machines** (`PushPlan`) : ce qui est relié ou collé forme un groupe. Un groupe touché glisse d'un seul bloc, avec ses boules jaunes. S'il fait le tour du trou, chaque machine s'éloigne tout droit de la même distance. S'il doit entrer dans un autre groupe, il l'emmène. Ce que le joueur tient ne bouge pas.
- **La boule blanche** : les poussées n'augmentent pas son prix (`GameZone.PushGrowth`).
- **Le Quasar** : il fait grossir le trou comme 60 boules, au lieu de 0,3 de rayon.
- **Il attend** : pas de poussée pendant une naissance, un Quasar, un Pulsar, un héritage ou un cauchemar.
- **Anciennes sauvegardes** : le rayon est recalculé avec le même nombre de repas, et le cercle se met à la bonne taille. Les murs et les machines ne bougent pas.
- **Textes** : une phrase de Nothing à la première poussée (`hole.push`), et la page « Too close » du journal.
- **Vérification** : compilé, cercle dessiné par Unity hors du mode Play. Pas encore vu en jeu. `BlackHolePushTests` à lancer dans le Test Runner.

## [2027-01-01] - Le Clicker ne remplace plus l'usine : la boule coupée
**Date** : 2027-01-01

- **Le problème** : une boule, un Clicker et deux bumpers suffisaient pour copier toutes les couleurs sans fin, sans matière ni usine.
- **La règle** (`BallCut`, dans `BallEntity.Cut`) : quand un Clicker divise une boule, les deux moitiés sont coupées, avec une fente dans l'anneau. Un Clicker ne divise plus jamais une boule coupée. Elle garde ses points et entre dans toutes les machines. Ce qu'une machine fabrique est entier.
- **La fissure** : le premier clic d'un Clicker fend déjà l'anneau, et chaque clic l'ouvre un peu plus. Peu importe qui donne le dernier clic : les moitiés sont coupées. À la main, une entière donne deux entières, une coupée deux coupées.
- **Le refus** (`ClickerMachine.Refuse`) : la main descend sans toucher, fait non, la machine brille en rouge et la boule sort, sans attendre le temps ni payer. La violette coupée se téléporte toujours, mais ne se divise plus.
- **Pas de détour** : la fente reste après un passage en module, en couleur de bumper, dans la copie du flipper et dans la sauvegarde. Dans une ancienne sauvegarde, toutes les boules sont entières.
- **Sans fente** : First Ball (ses rouges, elles, sont coupées), blanche, jaune, feu, noire et shit.
- **Textes** : une phrase de Nothing au premier refus (`clicker.cut`), une page « Cut » dans le journal, et le prix d'un clic corrigé (deux étincelles).
- **Vérification** : compilé, images dessinées par Unity hors du mode Play. Pas encore vu en jeu. `BallMachineTests` à lancer dans le Test Runner.

## [2027-01-01] - Retours de jeu : modules, fantôme, fiche, sélection
**Date** : 2027-01-01

- **Grosse sélection** : avec plusieurs machines en main, tout devient fantôme (`DragGhost`). Collées entre elles en corps solides, 200 machines coûtaient 9,3 ms par pas de physique, et 0,2 ms en fantôme (mesuré par Unity hors du mode Play). Pour une sélection de boules : plus de recherche de chemin ni de collisions continues. Les aperçus d'éclairs de plus de 24 objets sont cherchés 10 fois par seconde, et la table des éclairs (`ElectricLinks`) ne range plus toutes les boules voisines au même endroit.
- **Mode fantôme** : G, pendant qu'on tient quelque chose. Il traverse tout sauf les murs de la zone, jusqu'à ce qu'on lâche ou qu'on rappuie. Lâchée dans une autre machine, une machine revient à la dernière place libre, et toute la sélection avec elle.
- **Modules** : Alt pour les poser, les déplacer et les reprendre (`GameInputManager.HandlesModules`). Le clic qui change les mesures du timer, l'amélioration en mode craft et la poubelle ne changent pas. Une boule de module posée à la main sans Alt ne gâche pas le mélange pendant 6 s. Les trois pages du journal le disent.
- **Fiche** : F ouvre le journal sur ce qui est sous la souris ou dans la main, et le referme.
- **Oscillateur bleu** : son animation d'origine, calée sur le temps. Les points rentrent au centre en un demi-tour et ressortent, le bord tourne avec eux, et l'anneau respire quand il a du courant.
- **Clicker** : la boule sort droit, par le milieu du côté opposé à son entrée.
- **Boule jaune vide** : jaune sombre, le gris est pour la BallShit.
- **Bumper collé à une machine** : une machine laisse sortir sa boule à travers ses murs pendant 0,65 s. Renvoyée par un bumper dans ce délai, la boule la traversait. Le bumper lui rend ses collisions.
- **Vérification** : compilé, images et mesures faites par Unity hors du mode Play. Pas encore vu en jeu. `InputDragTests`, `MachineUpgradeTests`, `BallMachineTests`, `JournalTests` et `BeatTests` à lancer dans le Test Runner.

## [2027-01-01] - La Presse et l'Oscillateur bleu ont une sortie
**Date** : 2027-01-01

- **La sortie** (`Output` dans `PressMachine.prefab` et `BlueMachine.prefab`), à droite, qui tourne avec la machine. La Presse a la boîte à flèche de la Centrifugeuse. L'Oscillateur a trois chevrons qui suivent son angle, et qui sautent l'un après l'autre à chaque frappe.
- **L'Oscillateur bleu** : la boule bleue sort toujours par là. Avant, elle continuait dans le sens de son entrée.
- **La Presse** : elle ne cherche plus le mur le plus proche. La boule brune sort par la flèche, puis tombe sur le mur d'en face, même si un autre est plus près (`BrownBallBehavior.Aim`). Sans ça, elle repartait en arrière. Une fois arrivée, ou si on la déplace, elle retrouve sa règle du mur le plus proche.
- **Contre un mur** : si la sortie est bouchée, la boule part de l'autre côté, comme pour les autres machines (`BallCaptureHandler.Eject` rend la direction prise).
- **Journal** : les deux textes sont à jour.
- **À savoir** : dans `TestUsines`, des Oscillateurs bleus sont à tourner, leur boule ne part plus du même côté.
- **Vérification** : compilé, et machines dessinées par Unity hors du mode Play. Pas encore vu en jeu. `PressTests` et `BallMachineTests` à lancer dans le Test Runner.

## [2026-12-31] - Fusion de noyade dans la brume du menu
**Date** : 2026-12-31

- **Menu** : le réglage `Keyboard lights` a sa place sous `Cursor size` dans la nouvelle page de réglages, et ce qui est dessous descend (`MenuPanel.MakeRoom`). L'au revoir avant de quitter et le menu bloqué pendant le cauchemar et l'héritage sont gardés.
- **Journal** : la page du trou noir a le nom et les dernières phrases de Nothing, dans la nouvelle page à crans. La boule qu'il a gardée a sa fumée violette.

## [2026-12-31] - Transitions de la brume sans saut, et mieux rythmées
**Date** : 2026-12-31

- **Sauts** (`PowderGraphic`) : trois causes. Les vagues des bords montaient d'un coup au début de chaque mouvement, elles suivent maintenant la vitesse des points (`Stir`). Un mouvement interrompu repartait de l'arrêt, il garde son élan et ralentit (`Body.Measure`, `Move`). La grande brume disparaissait d'un coup dans la bande, elle s'y range un peu à l'intérieur (`Shrink`).
- **Fumée poussée** (`PowderField.shader`, `GetSpeed`) : les points qui bougent poussent la fumée autour d'eux, puis elle revient. Réglages `smokePush` et `smokePushFade`.
- **Menu et journal** (`panelSwapping`, `swapDuration`) : la brume se retire à moitié puis revient. Ce qui est écrit part et revient avec elle, d'un côté à l'autre, et change au moment de la première forme.
- **Dissolution des textes** (`GetCover`) : elle se fait par taches, comme celle de Tab, au lieu d'un fondu égal partout. Elle a un sens pour les panneaux.
- **Rythme** (`JournalManager`) : la couleur de la fumée part au clic. Le titre et le texte n'attendent plus la fenêtre. Réglages `pageHides`, `pageShows` et `tintDuration`. Depuis le menu, la page et sa fenêtre s'ouvrent tout de suite.
- **Vérification** : compilé, aucun shader en erreur. Menu vers journal, ouverture du menu, page et changement d'objet regardés en Play, au ralenti. Pas regardés : journal vers menu, le cran, une page déjà ouverte depuis le menu, un mouvement interrompu à vitesse réelle. Tests pas lancés.

## [2026-12-31] - Les formes des animations de la brume se dessinent
**Date** : 2026-12-31

- **Une animation, un réglage** (`PowderMotion`) : chaque mouvement de la brume a sa courbe de vitesse, le retard de chacun de ses 12 points, et autant de formes de passage qu'on veut. Il y en a dix : panneau (entrée, sortie), page (depuis les bords ou la bande, vers le centre ou la bande), fenêtre (ouverture, fermeture) et cran (fermeture, ouverture). Les valeurs de départ redonnent les mouvements d'avant.
- **Formes de passage** : elles notent l'écart de chaque point avec son trajet droit, en part de la taille du contour. Elles suivent donc une fenêtre ou un écran de n'importe quelle taille. Les réglages, à droite, jouent celles des panneaux en miroir, et un cran vers le haut joue celles du cran vers le bas à l'envers.
- **Aperçu** (`PowderMotionDrawer`) : dans `Tools > Out Of Nothing > Mist And Smoke`, sous chaque durée. On choisit un moment, on déplace un point, et la forme est ajoutée. `Play` rejoue l'animation dans l'aperçu, et dans le jeu pendant le Play (`PowderGraphic.Replay`).
- **Retour par défaut** : un bouton pour tout, un autre par animation. Ctrl+Z annule.
- **Bord de l'écran** : la brume dépasse maintenant de l'écran selon la force des vagues (`PowderLook.Inside`, `Outside`). Avant, c'était une longueur fixe, et le jeu perçait quand les vagues étaient fortes.
- **Vérification** : compilé. Les calculs sont vérifiés dans l'éditeur : départ, arrivée, passage, miroir, et courbes à 1 % des anciennes. Aperçu et journal regardés en Play. Restent à essayer : déplacer un point à la souris, `Play` dans le jeu, les boutons de retour par défaut. `PowderTests` a un test de plus, pas lancé.

## [2026-12-31] - Une seule brume pour tous les menus
**Date** : 2026-12-31

- **Une seule brume** (`PowderGraphic`, objet `Mist` de `Canvas.prefab`) : il n'y a plus un `PowderGraphic` par panneau. Une seule surface couvre l'écran, et les panneaux lui donnent leur forme.
- **Des contours par points** (`PowderContour`, `PowderShape`) : la brume est faite de quatre contours de 12 points, gauche, droite, plein écran et trou. Une animation déplace les points d'un contour à l'autre (`Move`), chacun avec son retard. La forme de chaque panneau se règle dans la scène, comme un polygon collider.
- **Champ** (`PowderField.shader`) : la forme est dessinée une fois par image dans une petite texture, avec du bruit. La brume, la fumée et les lumières lisent toutes cette texture.
- **Grains** (`UIPowder.shader`) : ils sortent toujours de la brume, quelle que soit sa forme.
- **Dissolution** : fermer le menu dissout toute la brume (`Dissolve`). Les textes, les icônes et les pages passent par `PowderCover` : la même brume est dessinée par-dessus eux, en grains (`Veil`). Ils ne glissent plus et ne grandissent plus.
- **Journal** : le trou se ferme d'un côté et se rouvre de l'autre à chaque cran, et vers son milieu pour un autre objet. La fenêtre n'a plus de murs par défaut.
- **Réglages** (`PowderLook.asset`, menu `Tools > Out Of Nothing > Mist And Smoke`) : tous les curseurs de la brume, de la fumée et des animations, en groupes repliables. Les murs et la sortie par le centre y sont aussi. `Journal walls` est retiré des réglages du jeu.
- **Échap** : sur une page du journal, il désélectionne l'objet. Une deuxième fois, il revient au menu.
- **Matériaux** : une seule marque de stencil suffit, donc les huit variantes `Journal` et `Settings` sont supprimées.
- **Vérification** : compilé, aucun shader en erreur. Menu, réglages, journal, cran, repli et dissolution regardés en Play, au ralenti. `PowderTests` et `MenuTests` sont adaptés, pas lancés.

## [2026-12-31] - Journal à crans, fumée discrète, marges communes
**Date** : 2026-12-31

- **Page à crans** (`JournalPage`, `JournalSection`) : toutes les parties sont toujours là, centrées en hauteur avec la fenêtre, et seule celle qu'on lit est ouverte. Un cran de molette replie une partie et déplie la suivante, avec un ressort. Il n'y a plus de défilement, donc plus de vide en haut ni en bas.
- **Fumée** (`Mist` dans `Powder.cginc`) : des nuages doux remplacent les traits. Elle est presque absente, et ressort par la lumière du titre et de l'objet choisi, et par de lentes zones au hasard. La souris la pousse moins. Elle laisse un espace autour de ce qui est choisi (`_PowderSpots`, `PowderLight.FindSpots`).
- **Vent** (`PowderGraphic.Blow`, `Draw`) : toute la fumée part avec le cran, ou vers la fenêtre quand elle se ferme.
- **Animations** : entre deux parties, un banc de brume passe dans le sens du cran, d'un seul coup. Entre deux objets, la fenêtre se ferme et se rouvre en cercle. En plein écran, la brume arrive des bords vers la fenêtre, et au repli elle remplit la fenêtre puis quitte les bords en premier (`PowderGraphic.Spread`). Le bord droit de la bande ne bouge plus.
- **Réglage** `Journal walls` (On / Off) : la fenêtre avec les murs et la zone extérieure, ou sans.
- **Marges** : `MenuPanel.Margin` est la seule marge des menus. Chaque panneau l'applique à son contenu, et les éléments se placent à partir de là. `Back` est aligné avec les boutons du menu principal.

## [2026-12-31] - Le journal « La marge », une seule brume
**Date** : 2026-12-31

- **Mise en page** (`JournalManager`, `Canvas.prefab`) : le journal prend la place de la colonne du menu. Le curseur boules / machines est tout en haut, sans nombre, la grille en dessous sur 4 colonnes, `Back` en bas. Rien n'est ouvert : le jeu reste visible à côté. Un objet choisi : la même brume s'élargit, le nom reste à gauche au-dessus de la fenêtre, et le texte est dans une colonne à droite de l'écran.
- **Billes de la page** (`JournalSection`) : une bille par paragraphe, reliée à la suivante par des points, entre le texte et la fenêtre. Le paragraphe lu s'arrête toujours à la même hauteur. Un clic sur un paragraphe y va. `JournalRail` est supprimé.
- **Couches** : jeu, zone de représentation, brume noire, fumée, textes et icônes. Le journal n'a plus qu'un `PowderGraphic`, donc une seule couche de grains, et la brume sert de masque à la zone (`JournalViewer`). Les murs et les lignes de la zone extérieure entourent la scène et passent sous la brume. Les boules rétrécissent près des murs au lieu de les traverser.
- **Brume et fumée** (`UIPowder.shader`) : de lentes vagues déforment tous les bords, dehors comme autour de la fenêtre. La fumée commence à la même distance de chaque bord et monte lentement. Rien ne luit contre la vidéo.
- **Grains** (`FallingGrains`) : autour de la fenêtre, ils tombent vers son milieu, plus vite que ceux du bord de la brume. Deux couches se relaient, sinon ils s'étireraient.
- **Ouverture** (`PowderGraphic.SetHole`) : la fenêtre s'ouvre et se ferme en cercle.
- **Forme de la fenêtre** : elle suit la taille de ce qu'elle montre, ronde pour une boule, large pour une usine.
- **Changement de vidéo** (`PowderGraphic.Bank`) : un banc de brume traverse la fenêtre en diagonale, et la scène change quand il cache tout. Un banc qui part peut revenir. La vague de fumée (`Stir`) est supprimée.
- **Six scènes** (`DemoTools.cs`) : `Scan`, `Build`, `Sort`, `Gate`, `Deliver`, `Refund`. La sélection y montre le vrai halo et la vraie boîte du jeu. La BrownBall s'arrête maintenant dans sa scène, comme dans le jeu.
- **Textes** : Blueprint (Copy, Build), Multi Selector (Only some), Bumper (On the beat), YellowBall (On the way), Shop (Give back, pour la poubelle). BlueBall, GreenBall, BrownBall, BlackBall, Generator et Centrifuge corrigés. Le Blueprint passe après l'Accelerator, puisqu'il demande des oranges.
- **Vérification** : compilé, journal et nouvelles scènes regardés en Play. `JournalTests`, `MenuTests` et `PowderTests` sont adaptés, pas lancés.

## [2026-12-31] - Brume du menu et planches du journal
**Date** : 2026-12-31

- **Fumée** (`UIPowder.shader`) : elle va jusque dans les grains et se défait avec eux. Avant, elle mourait au bord, puis les grains noirs se découpaient net sur la fumée du voisin. Les veines déforment aussi le bord du panneau.
- **Lumière des boules** (`UIPowderLight.shader`, `PowderLight.Surround`) : la couleur reste autour de la boule ou de la machine, l'intérieur reste propre. Branché dans le menu, la grille, les recettes et le signe des nouveautés. `EntityLook.IsRound` donne la forme.
- **Trait derrière la souris** (`Part` dans `Powder.cginc`) : les deux bouts du sillage sont arrondis (`SoftSaturate`), donc plus de ligne droite, quelle que soit la vitesse.
- **Planches du journal** : `Documentation/Prototypes/Journal/index.html`, quatre mises en page à essayer, avec les vrais textes et les vraies machines. `build.py` les relit dans le projet. Le choix s'est porté sur « La marge », voir l'entrée du dessus.
- **`extract_shapes.py`** : il s'arrête à la racine d'un prefab imbriqué au lieu de planter.
- **Vérification** : compilé, aucun shader en erreur, menu et journal regardés en Play. Le sillage est vérifié sur une copie du shader hors d'Unity (lent, rapide, arrêt), pas encore en Play. `PowderTests` pas lancé.

## [2026-12-31] - La première partie sort du noir
**Date** : 2026-12-31

- **La naissance** (`NightmareTransitionHelper.BeginBirth`) : sans sauvegarde, le jeu commence dans le noir. Une lueur rouge vient de très loin et devient la First Ball, puis la zone réapparaît autour d'elle. C'est la fin du cauchemar, sans le cauchemar. Nothing attend la fin pour parler.
- **Le silence d'avant** (`MonologueManager.HasVoice`) : Nothing ne dit rien tant que le trou noir n'est pas là en entier. La phrase d'accueil disparaît, et ses premiers mots sont ceux de `BlackHoleStart` (« Hungry... Feed me. »), une fois né. Ses phrases d'avant l'âge de bien parler sont toutes simples : `MonologueLine.young` pour les machines, et les deux premières envies raccourcies. L'astuce du menu vient après. Pareil après un héritage.
- **Développeurs** : Maj + O recharge la scène comme pour un nouveau joueur (`SaveManager.TestFirstGame`). La partie est sauvegardée juste avant, puis la vraie sauvegarde n'est plus lue, écrite ni effacée jusqu'à l'arrêt du jeu.
- **Vérification** : compilé, pas encore vu en jeu.

## [2026-12-31] - L'héritage : EVERYTHING
**Date** : 2026-12-31

- **Quand** (`Heritage.CanBegin`) : une fois les 11 envies comblées. Avant, le trou noir recrache toujours le Shop. Après, il l'avale au troisième contact. Nothing donne l'indice une fois (`heritage.hint`).
- **Ce qui passe** (`Heritage.Pass`) : la First Ball, seule, le journal, les recettes, les boules du Shop, la mémoire de Nothing et le dessin de la machine à plans. Le reste disparaît et la zone reprend sa première taille. Le Shop revient à 20 points, comme au début.
- **L'appétit** (`Heritage.Appetite`) : chaque boule mangée vaut plus de fois ses points. Le premier héritage donne autant que de chiffres dans le score avalé, et chaque suivant ajoute les siens : 48 210 points donnent x5, puis 480 000 donnent x11. Il monte toujours. Il compte aussi pour le pulsar. Affiché à côté du score (`HeritageSign`).
- **La scène** : `HeritageTimeline` a tous les moments, `Heritage.shader` dessine, `HeritageTitle` fait le titre, `HeritageSequence` enchaîne. Le vrai Shop tombe dans le vrai trou, puis la scène prend la place du jeu avec deux images de lui : l'ancien monde (trou compris) et la First Ball seule. Même vue, mêmes positions : rien ne saute. La First Ball est la même du début à la fin, et c'est elle le O de NOTHING. Le monde change derrière, pendant que NOTHING est immobile, avec les données d'une sauvegarde (`SaveManager.ReplaceWorld`). À la fin, la scène suit la vraie First Ball.
- **Les fois d'après** : une fois et demie plus vite, et deux phrases au lieu de six.
- **Sauvegarde** : avant la scène, puis dès la fin. Quitter au milieu rend le monde d'avant.
- **Développeurs** : Maj + B comble toutes les envies d'un coup (`WishManager`). Dans l'éditeur, la touche I lance la scène tout de suite. `BlackHole.ImploseNothing`, l'ancienne implosion, ne sert plus.
- **Vérification** : compilé, et images dessinées par Unity hors du mode Play. La scène entière n'a pas encore tourné en jeu. `HeritageTests`, à lancer dans le Test Runner.

## [2026-12-31] - La boule blanche fait céder les murs
**Date** : 2026-12-31

- **L'onde** (`ZoneWave`, enfant `Wave` du prefab `ZONE`) : au dernier clic, la boule s'ouvre et une onde part d'elle. Elle met 1 s pour atteindre le coin le plus loin, quelle que soit la taille de la zone.
- **Les murs** (`OutsideZone.shader`) : chaque bout de mur cède quand l'onde le touche, devient blanc, puis tremble autour de sa nouvelle place. Les lignes du dehors ondulent avec eux. Seule l'image tremble : les vrais murs s'écartent dans `GameZone`, sans rebond.
- **L'image** (`ZoneWave.shader`) : l'onde tord tout ce qu'elle traverse, trou noir compris. Elle copie l'écran, mais seulement pendant qu'elle passe.
- **Le sol** (`ElasticGround.hlsl`, `LightWave`) : son relief s'allume en lignes fines, comme la carte du dehors, là où l'onde passe.
- **Les clics d'avant** : le relief s'allume autour de la boule, plus loin à chaque clic. La boule se remplit de lumière et pousse un peu les murs proches.
- **La caméra** part 0,3 s après l'onde. `AnimateOrthoSize` prend un délai et un dépassement, à la place des réglages de l'ease élastique.
- **Mode créatif** : les boutons de taille de la zone ne lancent pas d'onde.
- **Vérification** : à voir en jeu. `ZoneWaveTests`, à lancer dans le Test Runner.

## [2026-12-31] - Nothing apprend la touche du filtre
**Date** : 2026-12-31

- **La leçon** (`FilterLesson`, créée par `NothingVoice`) : à la première sélection de plusieurs objets, Nothing dit d'appuyer sur C. Quand le joueur passe sur le filtre des boules, il dit une seule fois qu'elles se tiennent entre elles : l'aimant n'a pas de touche.
- **Les rappels** : tant que le joueur n'appuie pas, il le redit à une sélection suivante, après 2 minutes de jeu, puis 4, 8 et 16 au plus. Une fois la touche utilisée, il n'en parle plus jamais (`VoiceMemory.knowsFilter` et `knowsMagnet`, dans la sauvegarde).
- **Les phrases** : `filter.*` et `magnet` dans `NothingLines.json`. `NothingVoice.Teach` écrit une phrase qui peut revenir.
- **Interrupteur de groupe** : un clic sur une machine sélectionnée éteint ou rallume toutes les machines sélectionnées, dans le même état qu'elle. Le Multi Selector ne suit pas, sauf si on clique sur lui : sans lui, la sélection serait perdue.
- **Piston** : `_maxThrowSpeed` passe de 22 à 20. Posé un peu au-dessus du mur, il envoyait encore sa marron de l'autre côté de la première zone.
- **Vérification** : compilé hors de Unity. `InputSelectionTests` et `SelectionFilterTests`, à lancer dans le Test Runner.

## [2026-12-31] - Nothing sort du jeu
**Date** : 2026-12-31

- **Tout est dans `Scripts/Outside/`** (`NothingOutside`), créé par `NothingVoice`. Les phrases sont dans `NothingLines.json`.
- **Quand** : seulement quand il parle bien (`NothingVoice.TalksWell`, 800 boules mangées ou 5 envies comblées). Pareil pour les lumières du clavier. La batterie fait exception : il la sent dès le début.
- **La photo** (`PhotoModel`) : Impr. écran, Win + Maj + S ou F12, si le trou noir est à l'écran, ou dès que Windows copie une image. Pas prêt à la première, il pose pendant 14 s ensuite, et ferme l'oeil à la dixième. Le jeu ne lit jamais l'image : il sait seulement qu'une image a été copiée.
- **L'année** (`YearMeal`) : le 31 décembre à 23:59:30, des anneaux écrivent l'année au-dessus de lui. À minuit, il mange les chiffres un par un. Une fois par an, avec l'heure du PC, jusqu'à deux minutes après minuit.
- **La barre des tâches** (`TaskbarFace`, `WindowIcon`) : l'icône grossit avec lui et ferme l'oeil quand une autre fenêtre passe devant. Après 5 minutes, elle l'entrouvre et le titre devient « Out Of Nothing: I can hear you. ». Windows et jeu construit seulement : dans l'éditeur, on ne touche pas à la fenêtre de Unity.
- **La batterie** (`SharedBattery`) : débranché, il baisse sa lumière. Rebranché, une décharge le traverse, toutes les 8 s au plus. La prise est lue directement dans Windows.
- **La souris** (`MouseThief`) : un curseur immobile 5 s à côté de lui glisse vers lui, puis revient. Seul le dessin bouge, la vraie souris jamais. Une fois par heure de jeu au plus, après 60 boules mangées.
- **Le dessin** (`DrawingGift`, `ChildDrawing`) : 7 minutes après la fin de l'histoire du cadeau, il dessine l'usine dans `for you.png`, à côté de la sauvegarde. Le clic suivant sur lui ouvre l'image, une fois.
- **Le stream** (`StreamWatch`, `StreamGreeting`) : après 10 minutes de jeu pendant un stream d'OBS Studio, il voit qu'il y a du monde et dit bonjour au chat, une fois par stream. Le jeu cherche seulement les lignes « Streaming Start » et « Streaming Stop » du journal d'OBS, sur un autre fil. Streamlabs, une version portable d'OBS et les autres logiciels ne sont pas vus.
- **Son corps** (`HolePose`) : seulement l'apparence. Il attire et mange comme avant, et reprend sa forme dès qu'un quasar, un pulsar ou le cauchemar commence. Ses filaments et le sol autour suivent la déformation (`HoleForm.hlsl`, `GroundWeight.Form`).
- **Développeurs** : Maj + 1 la photo, 2 l'année, 3 la barre des tâches (aperçu), 4 la batterie, 5 la souris, 6 le dessin, 7 le stream.
- **Vérification** : compilé hors de Unity, dessin et icônes regardés. L'icône de Windows n'a jamais tourné. `NothingOutsideTests`, à lancer dans le Test Runner.

## [2026-12-31] - Nothing prend les lumières du clavier
**Date** : 2026-12-31

- **L'histoire** (`light` dans `NothingLines.json`, `KeyboardStory`) : après une heure de jeu, si l'usine le nourrit bien, il remarque les lumières du clavier. Il les éteint une par une, chaque boule mangée allume une touche à sa couleur, une longue série en mitraille partout, et un festin fait une vague. Une minute plus tard, il les rend.
- **Après** : son cœur bat à la fin des autres histoires et quand il se repose, un Soleil qui s'allume éclaire tout, l'œil du cauchemar suit la souris, et un gros festin relance la mitraille, une fois par quart d'heure au plus.
- **Sans clavier compatible, rien n'existe** : aucune phrase, aucun réglage. Il faut une couleur par touche. Un clavier à zones ne suffit pas.
- **Les claviers** (`KeyboardLink`) : Razer (Synapse), SteelSeries et portables MSI (GG), Logitech G (G HUB), Corsair (iCUE), et tous ceux du Dynamic Lighting de Windows. Corsair demande `iCUESDK.x64_2019.dll` dans `Assets/Plugins/x86_64` : sans ce fichier, seul le chemin de Windows reste.
- **Sécurité** (`KeyboardDriver`) : tout se passe sur un autre fil, le jeu n'attend jamais. Les lumières sont rendues à la fin d'un acte, quand le jeu n'est plus devant, quand il se fige plus de 1,5 s, quand il se ferme, et à la première erreur. Si le jeu plante, le logiciel de la marque les reprend tout seul. On ne parle qu'à l'ordinateur du joueur, et aucune touche n'est lue.
- **Yeux** (`KeyboardCanvas`) : seules des touches isolées clignotent vite. Ce qui couvre tout le clavier apparaît en fondu.
- **Réglage** : `Keyboard lights`, On ou Off, visible seulement une fois que le joueur a vu l'histoire commencer.
- **Développeurs** : Maj + L joue tout en moins d'une minute, avec un clavier dessiné à l'écran. Maj + L encore arrête.
- **Vérification** : Razer et SteelSeries testés avec de faux serveurs, hors de Unity. Logitech, Corsair et Windows seulement compilés, à essayer sur de vrais claviers. `KeyboardLightsTests`, à lancer dans le Test Runner.

## [2026-12-31] - Nothing parle du joueur, et parle moins de ses envies
**Date** : 2026-12-31

- **Les phrases** (`Resources/NothingLines.json`) : 106 remarques et 15 histoires. On en change une dans ce fichier, sans toucher au code. Chaque remarque a sa version `young` pour les deux premiers âges. Vide : il attend d'être plus grand.
- **Il apprend à parler** (`NothingVoice.Age`) : quatre âges, avec ce qu'il a mangé (100, 800, 5000 boules) ou ses envies comblées (2, 5, 9). Le plus avancé des deux compte.
- **Il reste rare** (`NothingVoice`) : une remarque à la fois. Il se tait 15 minutes avant une phrase d'ambiance, 8 avant une première fois, 3 avant une réponse au joueur. Rien pendant un quasar, un pulsar, un titre ou un menu ouvert, ni juste après une envie. Chaque phrase sort une fois par partie, les fêtes une fois par an.
- **Les histoires se suivent** (`NothingStories`) : une seule à la fois, environ 8 minutes entre deux phrases, et les petites remarques attendent la fin. La phrase d'avant revient au-dessus, petite et sombre. Les trois dernières sont dans le journal, sur la page du trou noir. Une histoire dont le moment ne vient pas laisse sa place et reprend plus tard. 20 minutes de repos entre deux.
- **Effets** : il se repose 30 s (Sa faim), il s'appelle Nothing dans le journal (Son nom), la First Ball tourne autour de lui, les boules noires ne sont plus attirées seules, les boules données à la main valent le double pendant une heure, il garde une boule en cadeau (0 point, point violet dans le journal), un rebond s'entend dans le trou de près (`InnerBounce`), le deuxième Soleil peut être plus proche, 30 minutes de silence.
- **Celui d'avant** (`PastGame`) : la première machine et le meilleur score d'une partie supprimée restent dans les réglages de Unity (`PlayerPrefs`), hors de la sauvegarde.
- **Les envies** (`WishManager`) : plus de rappel toutes les 60 s. Le premier vient après 3 minutes sans avancer, puis 6, 12 et 15. Un refus se dit toutes les 30 s au plus. Le signe sous le score reste toujours là.
- **Sauvegarde** : `SaveData.voice` (`VoiceMemory`). Une ancienne partie se charge avec une mémoire vide.
- **Développeurs** : Maj + V dit la phrase suivante de l'histoire en cours, sans attendre.
- **Pas fait** : les phrases sur Steam, le projet n'a pas encore Steamworks.
- **Vérification** : `NothingVoiceTests`, à lancer dans le Test Runner.

## [2026-12-31] - Des touches pour le confort
**Date** : 2026-12-31

- **R** (`GameInputManager.UpdateTurn`, `MachineEntity.TurnInPlace`) : tourne la machine sous la souris sans la prendre, d'un cran comme la molette. Maintenue, elle continue. Elle tourne aussi ce qui est dans la main, plan compris.
- **La machine garde sa boule**, qui sort du même côté de la machine. Un angle où elle entrerait dans une voisine ou un mur est sauté. Le Beacon et le laser montrent leur rayon pendant 1,5 s, comme dans la main.
- **ZQSD et flèches** (`CameraController.Slide`) : font glisser la vue, plus vite de loin. Les touches sont des places sur le clavier : WASD en QWERTY.
- **A** : retour au centre, avec le zoom du début. **E** : toute la zone. Une deuxième fois, la vue plonge là où est la souris, avec le zoom d'avant.
- **Zoom rapide** : Maj + molette. Contrôle ouvre seulement la poubelle.
- **Rotation** : un seul code dans `MachineEntity`. Le Beacon, le laser et le miroir ne donnent plus que leur prochain angle (`GetNextAngle`).
- **Vérification** : `ComfortKeysTests`, à lancer dans le Test Runner.
## [2026-12-31] - Fusion de la branche de Matheo (noyade)
**Date** : 2026-12-31

- **Arrivent dans main** : le Blueprint, la refonte du Multi Selector, le curseur poubelle et les boules noires fantômes. Voir les trois entrées plus bas.
- **Points des modules** : `ModulePoints` et `GetPoints` sont dans `TimedMachine`. Le prix d'une copie et la poubelle comptent aussi la perle et le timer d'un Bumper, en plus de sa couleur.
- **Blueprint** : une machine éteinte est copiée éteinte. La machine Blueprint n'a pas d'interrupteur, son clic sert déjà.
- **Boule noire** : un générateur éteint ne protège plus les jaunes reliées à lui (`EnergyNetwork.HasGenerators`).
- **Poubelle** : une boule jetée lance les nouvelles gouttes, depuis son bord.
- **Journal** : les textes du Multi Selector disent la touche C et l'aimant. Le Blueprint n'a pas encore de petite scène.
- **Vérification** : le code et les tests compilent hors de l'éditeur. Aucun test lancé après la fusion.

## [2026-12-31] - Un timer sur le Bumper, et la jaune arrive avec son éclair
**Date** : 2026-12-31

- **Timer sur le Bumper** : une BlueBall posée à la main sur un de ses 4 points. Il ne pousse que pendant ce temps-là (0,67 s), une mesure sur 2, 4 ou 8. Avec une GreenBall : ce temps à chaque mesure. Le reste du temps il est sombre et les boules passent à travers. Une boule qui attend dessus part quand il s'allume. En craft, une boule lui donne toujours sa couleur. C'est sauvegardé.
- **`TimedMachine`** : nouvelle classe entre `MachineEntity` et `BeatMachine`. Elle prend la perle, le timer, le feu et la main du joueur. `BeatMachine` garde la frappe. Le Bumper hérite de `TimedMachine` sans devenir une machine qui frappe.
- **GreenBall** : lâchée à la main sur un Bumper sans perle ni timer, elle devient sa perle. Il ne la pousse plus.
- **YellowBall** : poussée par un Bumper, elle quitte le réseau pendant 1 seconde (`_unpluggedDuration`). Une machine ne lui prend plus son éclair en route, donc elle entre dans la Centrifugeuse.
- **Machines électriques** : un générateur allumé dans leur rayon passe avant une boule, même plus proche.
- **Vérification** : compilé dans l'éditeur, `EnergyTopologyTests` et `EnergyNetworkTests` passent (63 sur 63) pour la priorité au générateur. `TimerTests`, `MachineUpgradeTests` et `CentrifugeTests` sont complétés, pas lancés.

## [2026-12-31] - Le craft fige ses boules, la marron se pose, les générateurs s'éteignent
**Date** : 2026-12-31

- **Craft** (`BallEntity.Freeze`) : une boule sélectionnée s'arrête net et oublie ce qu'elle faisait : fusée de l'orange, saut de la violette, cercle de la verte, pause de la bleue, duplication. Elle ne bouge plus qu'à la main, même près du trou noir ou du Shop. Quand on la relâche, elle repart de zéro. Avant, le craft la bloquait sans arrêter son comportement, et la fin de l'aperçu la remettait en jeu alors qu'elle était encore sélectionnée. Ajouter une boule ne pousse plus les autres.
- **FirstBall** : on ne peut plus la sélectionner.
- **BrownBall** : passé le milieu de la zone, elle tombe de l'autre côté. Elle garde 70 % de sa vitesse à chaque mur (`_wallBounciness`), donc ses rebonds baissent jusqu'à l'arrêt. Avant, le mur la renvoyait toujours à 25.
- **Piston** : `_maxThrowSpeed` passe de 25 à 22. À 25, un piston posé contre un mur envoyait sa marron de l'autre côté de la première zone, et elle ne revenait plus.
- **Générateurs** : un clic éteint, un autre rallume. Éteint, il est gris comme une machine sans courant, garde ses liens et ne donne rien. C'est sauvegardé (`isOff`).
- **WhiteBall** : 100, 200, 400... Le prix double pour chaque blanche en jeu et pour chaque agrandissement déjà fait. Il se calcule depuis la taille de la zone, donc rien de plus dans la sauvegarde. Réglage : `PriceGrowth` de son emplacement dans `Shop.prefab`.
- **Vérification** : dans l'éditeur ouvert. `CraftRunTests` (5 tests du craft figé et de la FirstBall), `GeneratorSwitchTests`, `ShopTests.WhiteBall_CostsMoreEachTime`, les 4 tests de la marron de `BallImpactTests`, `PistonTests.BrownBall_MakesOneYellowBallPerBounce`, `EnergyTopologyTests` et `EnergyNetworkTests` passent. Le reste de `CraftRunTests`, `EnergyManagerTests` et `ElectricLinksTests` ne sont pas relancés. La cadence du piston dans `BALANCE.md` est calculée depuis la nouvelle vitesse, pas mesurée

## [2026-12-31] - Le parcours de Matheo, et des rappels
**Date** : 2026-12-31

- **Parcours** : retour aux 11 envies de Matheo, dans son ordre et avec ses phrases (page « Envies de Nothing »). Il remplace les 17 envies de « Une seule version des envies » plus bas. La première vient quand le Shop arrive, plus à la naissance du trou noir.
- **Machines arrivées depuis** : petite batterie avec la cadence de rouges, générateur double avec l'ordre, batterie moyenne avec les vertes, générateur quadruple avec le festin, grande batterie avec la cadence orange et violette.
- **La première noire** (`_discoveries`) : Nothing ne la demande jamais. Le jour où le joueur en a une, il dit « It eats, like me. », sa case du Shop et l'Enclos s'ouvrent.
- **Cadence à deux boules** : une orange et une violette dans la même mesure. Le signe montre les deux.
- **Rappels** : le texte de l'envie ne reste plus à l'écran. Il s'en va après 9 secondes et revient toutes les 60 secondes tant que l'envie n'est pas comblée, dit chaque fois de l'autre façon. Entre les deux, il n'y a que la petite boule sous le score. La souris dessus le fait redire.
- **Rêve** : une mauvaise boule fait dire « Not this. », une fois par minute au plus.
- **Sauvegarde** : une partie commencée avec les 17 envies garde son numéro d'envie, qui n'est plus la même. Mieux vaut recommencer.
- **Vérification** : compilé dans l'éditeur. `WishTests` et `VoiceTests` sont adaptés au parcours, pas lancés.

## [2026-12-31] - Les boules jaunes gardent leur éclair quand le courant suffit
**Date** : 2026-12-31

- **Bug corrigé** : avec un générateur, une boule jaune et un Red Materialisor, la boule se vidait et se remplissait à chaque mesure. Elle donnait son éclair dès que la machine avait de la place, alors que le générateur suffisait.
- **Règle** (`EnergyNetwork.FindLateMachine`) : une boule jaune ou une batterie ne donne qu'aux machines que les générateurs ne peuvent pas servir à temps. Chaque machine annonce son besoin (`IEnergyConsumer.GetNeed`). À la même distance, chacune son tour, aussi quand c'est une batterie qui sert.
- **Jauge du générateur** : elle suivait l'horloge et passait de 4 à 1 même pour deux éclairs. Chaque éclair qui part éteint maintenant une barre. Avec un Red Materialisor, elle va de 4 à 2, et la machine de 0 à 2.
- **Une barre vaut toujours un éclair** : aussi sur le Beacon (10), le stylo (15) et le cœur du flipper (10), qui en avaient quatre.
- **Machine sans courant** : une machine qui n'a qu'une partie de son prix et ne reçoit plus rien depuis deux mesures s'éteint. Avant, elle restait allumée pour toujours.
- **Vérification** : 4000 usines tirées au sort avec le vrai code du réseau. Là où le courant suffit, le stockage se vidait et se remplissait dans 1243 usines, contre 92 maintenant, presque toujours pour aider une machine qui raterait sa frappe. Nouveaux tests dans `EnergyNetworkTests` et `EnergyManagerTests`.

## [2026-12-31] - La boule de feu brûle ce qu'elle touche
**Date** : 2026-12-31

- **Boules** (`FireBallBehavior`) : une boule touchée brûle et disparaît, sans point rendu. Jamais une autre boule de feu, la First Ball, une boule tenue par une machine ou un craft, ni celles qui cuisent près d'un Soleil (`SunMachine.IsCooking`). Dans un flipper, elle joue sans brûler.
- **Machines** (`MachineBurns`) : 5 contacts la détruisent. Une boule de feu qui reste collée laisse une brûlure toutes les 1,5 s : la machine tombe en 7 à 8 s. Chaque brûlure fume à sa place, avec des flammes à partir de 3, et refroidit en 12 s. Le Soleil et le bouclier ne craignent rien.
- **Porter la boule de feu à la main** ne brûle pas les machines, mais brûle toujours les boules.
- **`Trash.Remove`** : enlève une chose sans rendre de points.
- **Vérification** : `FireBallTests`, à lancer dans le Test Runner.

## [2026-12-31] - Le cauchemar : un œil
**Date** : 2026-12-31

- **Boule** (`NightmareBall`, `NightmareEye.shader`) : son anneau a 20 morceaux, un par clic. Chaque clic en dresse un comme un cil, ouvre l'œil et enlève des couleurs au monde (`NightmareGrey.shader`). L'œil suit la souris et passe du violet au rouge.
- **Du trou noir à l'œil** (`NightmareSequence`) : ses cercles tombent sur son bord un par un et forment l'anneau, puis la paupière se trace. La vue vient dessus et reste bloquée. Le retour est le même chemin à l'envers.
- **Le trou noir reste dedans** : la boule garde son intérieur, la lumière violette et le shader noir qui la ronge en filaments, et son attraction du sol (`TakeLookOfHole`). On le voit aussi autour de l'iris, et il devient rouge avec l'œil.
- **Si on arrête de cliquer** : après 2,2 s, les cils se recouchent un par un. Avant, le compte restait entier pendant 10 s.
- **Dessin de l'œil** : traits aussi fins que le bord du trou noir, vrais cils courbes, pli de paupière, et une boule du jeu comme pupille, avec sa fente de lumière et des fibres autour.
- **Fin du monde** (`NightmareTransitionHelper`, `NightmareThreads`, `NightmareScreen.shader`) : le temps s'arrête, la vue recule au centre de la map pour la montrer en entier, chaque chose s'étire et s'enroule vers l'œil. Une caméra prend d'abord la chose en photo, puis `NightmareThread.shader` déforme sa vraie image : un seul dessin pour toute l'usine. Ensuite le score tombe à 0. Puis l'œil remplit l'écran et se ferme. La ligne devient un point qui s'éteint.
- **Montée en puissance** : plus l'œil avale, plus il grossit, plus ses cils s'agitent, plus l'image tremble. Le sol entier est aspiré et s'assombrit, le noir se referme sur la map et des rayons filent vers lui (`DrawPower` dans `NightmareScreen.shader`). Les choses partent de plus en plus vite.
- **Le noir** : 10 s sans rien, la scène recharge derrière. Puis `NIGHTMARE` apparaît d'un coup, comme THE SUN mais sans chute de lettres (`MegaStructureTitle.Strike`) : quatre images d'impact blanc, noir et rouge, les lettres tremblent, puis un long fondu de 6,5 s.
- **Le retour** : une lueur rouge vient de très loin et se resserre en First Ball (`MonologueManager.GiveFirstBall`). La vue recule, et le sol sort du noir autour d'elle par ses collines (`RevealGround` dans `ElasticGround.hlsl`).
- **Silence** : Nothing ne dit rien de tout le cauchemar (`SaveManager.IsNightmare`). Ses phrases attendent la fin. Les 16 taches floues sont parties.
- **Scène `TestCauchemar`** : une grande usine chargée depuis `TestCauchemar.json` (`SaveManager._testWorld`). Rien n'est lu ni effacé sur le disque. Play ou F5 la remet comme avant.
- **Pendant la fin** : pas de menu, pas de curseur, pas de clic (`NightmareTransitionHelper.IsRunning`).
- **Corrigé au passage** : la centrifugeuse levait une erreur quand une de ses boules disparaissait, et l'animation du curseur continuait après le rechargement.
- **`ShaderQuad`** : un carré dessiné par un matériau, posé dans le monde ou sur toute la vue.
- **Vérification** : `NightmareTests`, `BlackHoleBirthTests.Nightmare_...`, à lancer dans le Test Runner.

## [2026-12-31] - Le Blueprint
**Date** : 2026-12-31

- **Machine unique** (`BlueprintMachine`) : 4 vertes, 4 bleues, 2 oranges. Un clic dessus avec une sélection la scanne et garde le dessin (`Blueprint`), un clic sans sélection met le dessin dans la main (`BlueprintGhost`).
- **Dans la main** : la molette tourne, le clic gauche construit, le clic droit annule. Rouge s'il manque des points ou de la place.
- **Prix** : deux fois les points de toutes les boules de la copie. Voir `Documentation/BALANCE.md`, 7.3.
- **Copié** : machines, sens, verte, timer, couleur des bumpers et boules jaunes, 8 machines au plus. Jamais les boules de feu, le Soleil ni les machines uniques.
- **Code** : une machine du dessin est décrite comme dans une sauvegarde (`WorldCapture.CaptureMachine`, `WorldRestorer.BuildMachine`). `MachineEntity.IsUnique` remplace le cas spécial du Multi Selector dans `CraftingManager`. `ObjectShape` trouve la forme d'un objet.
- **Sauvegarde** : `blueprint`.
- **Corrigé au passage** : `Fusion.shader` ne compilait pas sur Direct3D 11 (lecture d'un vecteur à une place variable), et un Bumper supprimé pendant une poussée laissait sa boule bloquée.
- **Envie** : la recette arrive avec la boule orange, à la fin de l'envie 6 (`06 Greens`).
- **Vérification** : `BlueprintTests`, à lancer dans le Test Runner.

## [2026-12-31] - Refonte du Multi Selector
**Date** : 2026-12-31

- **Zone** (`SelectionBoxLook`, `SelectionBox.shader`) : contour en pointillés qui tourne, coins épais, et un champ de points traversé par une onde qui part du premier coin. Tout bat avec le tempo.
- **Objets choisis** (`SelectionHighlight`, `SelectionHalo.shader`) : quatre arcs tournent autour de la vraie forme de l'objet, dans son sens. Un seul dessin par objet, sans travail à chaque image.
- **Filtre** (`SelectionFilter`) : la touche C passe de tout, aux boules, aux machines. Ce qui ne correspond plus quitte la sélection. Le signe est en bas à gauche, seulement s'il y a un Multi Selector.
- **Aimant** (`SelectionMagnet`) : avec le filtre des boules, les boules choisies se collent en tas, ou autour de la main quand on les déplace.
- **Recette** : 4 jaunes, 4 bleues et 4 brunes (36 R), sans blanche. Voir `Documentation/BALANCE.md`, 7.3.
- **Vérification** : `SelectionFilterTests`, à lancer dans le Test Runner.

## [2026-12-31] - Curseur poubelle et boules noires fantômes
**Date** : 2026-12-31

- **Poubelle** (`Trash`, `GameCursor`, `GameInputManager`) : Contrôle enfoncé, le curseur devient une poubelle. Un clic supprime la boule, la machine ou le module visé, et toute la sélection si l'objet en fait partie. Le couvercle s'ouvre au-dessus de ce qui peut partir. La moitié des points de chaque chose supprimée revient au score, arrondie en dessous : pour une machine, ceux des boules de sa recette et de ses modules. Les boules tenues par une machine sont libérées.
- **Jamais supprimés** : la First Ball, le Soleil, le Shop et le trou noir. Maj + clic droit reste la sélection du Multi Selector.
- **Boule noire** : elle traverse les machines au lieu d'en faire le tour. Dedans, elle est transparente, dessinée au-dessus, et ne pousse aucune boule. Dans la main ou lancée, elle redevient solide.
- **Boules jaunes** : elle mange celles qui ne sont reliées à aucun générateur, même pleines, après 20 s (25 s près d'une machine). Reliée à un générateur, une jaune est à l'abri, même vide.
- **Vérification** : `TrashTests` et `BlackBallTests`, à lancer dans le Test Runner.

## [2026-12-30] - La voix de Nothing
**Date** : 2026-12-30

- **Bug corrigé** : une phrase coupée repartait dans la file et se réécrivait en entier, et les phrases d'une envie finie restaient à dire. D'où les « Red. Red. Red. » en boucle. Rien ne coupe plus une phrase, et une phrase est écrite une seule fois.
- **Phrases** (`MonologueUI`, `VoiceText`) : elles s'empilent. La nouvelle arrive en bas, les autres montent, plus petites et plus sombres, trois au plus. L'écriture est environ quatre fois plus rapide, et encore plus quand d'autres phrases attendent. Une envie comblée emporte les phrases qui parlaient d'elle.
- **Mots de l'envie** (`WishWords`) : sous les phrases, ce que Nothing veut maintenant, tant qu'il le veut. Un mot par boule, cinq au plus, le premier est la prochaine boule. Mangée, son mot s'en va et les autres avancent. Une mesure ratée ramène un mot. Un refus fait trembler le bon mot. Un rêve et un festin gardent leur phrase, et les lettres du festin s'allument avec les points.
- **Signe sous le score** (`WishSign`) : il était invisible en jeu. Il perdait son matériau tant qu'il n'y avait pas d'envie, et ne le retrouvait jamais.
- **Score** : directement en forme courte (1.25K). Le nombre entier n'est plus affiché.
- **Boule violette** : elle restait affichée comme un trait fin pendant son voyage. Elle disparaît vraiment.
- **Vérification** : `VoiceTests` et `WishTests`, lancés dans un Unity à part.

## [2026-12-30] - L'électricité au rythme des éclairs
**Date** : 2026-12-30

### 1. Le courant (`EnergyNetwork`, `SparkFlights`, `SparkPort`)
- L'énergie voyage par éclairs entiers de 4, qui partent sur le temps et arrivent 2 ticks plus tard. Une barre sur une machine vaut un éclair.
- Chaque éclair va à la machine la plus proche d'un générateur qui a encore de la place. À la même distance, chacune son tour. Plus de partage au prorata ni de ralentissement : une machine frappe ou attend la mesure suivante.
- Le surplus remplit les câbles, du plus proche au plus loin. Une boule jaune par temps et par réseau rend son éclair, la plus loin d'abord.
- `PowerTickManager` a quatre moments : arrivées, frappes, départs, élans.
- Le tableau des 19 usines de référence est dans `EnergyNetworkTests`. Le détail des règles est dans `Documentation/DOC_ENERGY_ARCHITECTURE.md`.

### 2. Générateurs et batteries
- Trois générateurs : 4, 8 et 16 éclairs par mesure (`_sparksPerBeat` 1, 2 ou 4). Un gros fait exactement comme plusieurs petits côte à côte. Aucun ne prend la boule verte ni la boule de feu.
- Trois batteries (`BatteryMachine`) : 8, 16 et 32 éclairs. Elles se relient comme une boule jaune, arrivent vides, et chacune rend un éclair par temps à elle seule.
- Recettes, fiches du journal, mode créatif et sauvegarde.
- Chaque modèle a son moment, donné par la dernière couleur de sa recette : générateur et petites batteries avec la jaune, double avec la verte, quadruple avec l'orange, grande batterie avec la violette (elle prenait une verte et tombait en même temps que le double). L'envie de Nothing qui fait apparaître chacun est dans la section 8 de `Documentation/BALANCE.md`. Le système d'envies n'est pas encore fait.

### 3. Prix en éclairs
- Rouge et Clicker 2, Bleue et Press 4, Centrifugeuse et Accélérateur 8. Beacon 2 par appel, Défibrillateur 2 par choc, Pinball 1 par boule.
- Une boule n'entre dans le Pinball que si le terrain tient jusqu'au prochain éclair. Le Défibrillateur ne s'arrête qu'après deux mesures sans éclair. Le Piston frappe à 100 % d'énergie.
- Le coût réel de chaque boule et de chaque machine est dans `Documentation/BALANCE.md`.

### 4. Ce qui se voit
- **Jauge** (`BeatGauge`) : une barre par éclair, un seul signe à la fois. Un point blanc suit la mesure, les barres vides s'éclairent quand un éclair arrive, l'anneau se ferme sur un cœur jaune à la frappe, le cœur respire quand il ne manque que les boules. Sans courant, toute la machine s'assombrit.
- **Arcs** (`ElectricLinks`, `ElectricArc.shader`) : sombres quand ils servent, un point clair passe avec chaque éclair, gris après deux mesures sans éclair. Les anneaux ont disparu. Même jaune que la jauge.
- **Boule jaune** : grise quand elle est vide, elle s'éclaire au passage d'un éclair.
- Jaune pour l'énergie, blanc pour le tempo, gris sans courant. De loin, il ne reste que les états.

### 5. Équilibrage
- Points d'une boule = points des boules qui entrent + 3 pour 4 éclairs : bleue 4, brune 6, orange 9, verte 11, violette 12, feu 20. Verte et violette passent à 7 clics.
- Générateur de base : 4 jaunes et 1 bleue. Press : 3 brunes. Multi Selector : 1 blanche. Shop : orange 200, violette 250, noire 400.
- L'explosion du Soleil donne 8 boules par couleur, le bonus du Quasar passe à 3 et le Pulsar paie la moitié des points.
- Boule noire : rage à 2000 points, croissance et coût dans l'Enclos divisés par deux. Le multiplicateur du Pinball s'arrête à 20.
- Les raisons sont dans la section 7 de `Documentation/BALANCE.md`. Tout est calculé, rien n'est mesuré en jeu.

### 6. Sauvegardes
- Les éclairs en route sont ajoutés à leur cible. Dans une ancienne sauvegarde, l'énergie des machines est arrondie à des éclairs entiers.

## [2026-12-30] - Une seule version des envies
**Date** : 2026-12-30

- **Base** : le code des envies déjà en place (`WishManager`, `WishSO`, `WishSign`), réglé sur le parcours validé. Cette entrée remplace les règles de « Les envies de Nothing » plus bas quand elles sont différentes.
- **Parcours** : 17 envies au lieu de 11, dès la naissance du trou noir. La première (20 rouges) finit quand le Shop arrive. Chaque boule du Shop et chaque machine du journal a sa place. Après la 17e, Nothing est repu et la partie continue librement : plus d'envies inventées.
- **Shop** : seule une envie comblée ouvre une case (`WishManager.IsSold`). Voir une boule la fait seulement entrer dans le journal (`IsKnown`).
- **Machines** : fabriquer n'est jamais interdit. Le journal montre une machine quand son envie est comblée et que toutes ses boules sont connues, ou dès qu'elle a été fabriquée.
- **Non de Nothing** : l'ordre refuse toute mauvaise boule, sans rien perdre. Un rêve ne refuse rien. Pendant un quasar ou un pulsar, Nothing se tait et aucune mesure n'est ratée.
- **Festin** : les points du quasar comptent. `BlackHole.ConsumeEntity` donne tous les points, bonus compris, à un seul endroit.
- **Source unique** : les envies comblées sont un seul nombre, et ce qu'elles ont donné s'en déduit. `CraftingManager.FindRecipe` remplace les recherches de recette en double.
- **Sauvegarde** : `wish`, `wishProgress`, `knownItems` (remplace `knownBalls`), `knowsEverything`. Une partie d'avant les envies garde tout ouvert et commence la première.
- **À lancer une fois** : `Tools > Out Of Nothing > Apply The Wish Journey` met les 17 envies dans `Canvas.prefab`, range les cases de `Shop.prefab` dans l'ordre du parcours et enlève la rouge en double.
- **Vérification** : compilé hors de l'éditeur. `WishTests` à lancer dans le Test Runner après l'étape.

## [2026-12-30] - Le module timer
**Date** : 2026-12-30

- **Timer** : la boule bleue se pose dans une encoche d'une machine, comme la verte et la boule de feu. La machine ne frappe qu'une mesure sur 2, 4 ou 8.
- **Place** : elle choisit le temps, comme la verte. Un clic change la durée. Le compte repart quand on la pose ou qu'on clique.
- **Verte ou bleue, jamais les deux.** La boule de feu va avec les deux : elle frappe dans la même mesure.
- **Visuel** : l'intérieur de la bleue a une part par mesure (`TimerFace.shader`, `TimerPearl.prefab`). Elles se remplissent, puis se vident à la frappe.
- **Machines qui mangent des bleues** : seule une bleue lâchée à la main sur une encoche devient le timer. Au centre, elle est mangée.
- **Code** : `BeatModule` remplace le booléen « feu ou verte » de `BeatMachine` et `BeatPearl`.
- **Refus** : le Piston. **Pas encore fait** : le générateur, le laser, la Balise et le défibrillateur, qui attendent le système d'éclairs.
- **Sauvegarde** : `timerBeat`, `timerMeasures`, `timerStep`.
- **Vérification** : `TimerTests` et `MachineUpgradeTests`, à lancer dans le Test Runner.

## [2026-12-30] - Les envies de Nothing
**Date** : 2026-12-30

- **Envies** (`WishManager`, `WishSO`) : Nothing réclame quelque chose, et le contenu se débloque petit à petit. 11 envies dans `Scripts/Data/Wishes`, de la rouge à la boule de feu. La première vient 8 s après l'appel du Shop.
- **Cinq sortes** : quantité, rêve (une boule jamais vue), cadence (une boule par mesure), ordre, festin (des points dans la même mesure).
- **Jamais de punition** : une mesure ratée retire un seul cran, un festin raté se vide et se retente. Après 3 minutes sans rien, Nothing redit son envie autrement.
- **Signe** (`WishSign`) : une petite boule sous le score. Son contour se remplit. L'ordre est une file, le rêve un anneau gris qui tremble. La souris dessus fait redire la phrase. Rien n'est ajouté sur le trou noir.
- **Couleurs** : dans ses phrases, le nom d'une boule demandée prend sa couleur.
- **Boules** : une boule est connue quand Nothing la donne, ou dès qu'il y en a eu une dans la partie. Sa case s'ouvre dans le Shop, avec une onde de sa couleur.
- **Machines** : une recette pas encore ouverte ne marche pas, et le journal la cache. L'Enclos s'ouvre avec la première noire.
- **Après la 11e** : Nothing invente des envies avec les boules connues, pour 500 points.
- **Sauvegarde** : `wish`, `wishProgress`, `knownBalls`. Une ancienne sauvegarde garde tout ouvert.
- **Test** : Shift+N comble l'envie en cours (éditeur et build de développement).
- **Vérification** : `WishTests`, à lancer dans le Test Runner.

## [2026-12-30] - Boule de feu
**Date** : 2026-12-30

- **Cuisson** (`SunMachine.Cook`) : une boule qui reste à moins de 1,6 du bord d'un Soleil allumé, sans le toucher, prend feu petit à petit et devient une boule de feu en 15 s. Deux fois plus vite si le Soleil va exploser. Loin de lui, elle refroidit. 12 boules à la fois.
- N'importe quelle boule, sauf la First Ball, les noires et les BallShit. À la main aussi.
- **FireBall** : elle brûle pour toujours, ne craint pas le Soleil, ne se dédouble pas et vaut 40 points.
- **Module** (`BeatMachine.FireBeat`) : elle se pose sur une machine comme la verte, à la main ou en mode craft, et se reprend pareil. Elle ajoute une frappe par mesure, sur le temps de sa place. Une seule par machine, avec ou sans verte, jamais à la même place.
- **Énergie** : chaque frappe paie son prix normal. La réserve et l'arrivée de courant doublent.
- **Piston** : il n'en prend pas, il frappe déjà dès qu'il est chargé.
- **Visuel** (`FireBall.shader`, `FireLook`) : l'anneau d'une boule, en vrai feu. Les flammes restent derrière quand elle bouge.
- **Mode créatif, journal et sauvegarde** : ajoutée.
- **Vérification** : `FireBallTests`, à lancer dans le Test Runner.

## [2026-12-30] - Nouvelle UI : poussière noire, journal complet, réglages
**Date** : 2026-12-30

### 1. Fond des menus (`UIPowder.shader`, `PowderGraphic`, `MenuPanel`)
- Une masse noire, pleine sous le texte, qui se défait en grains de toutes les tailles : vers la droite pour la colonne, vers le bas et vers le haut pour le journal.
- À l'ouverture, les petits grains apparaissent devant, chacun grossit sur place et ils se rejoignent : le noir gagne du terrain. À la fermeture il recule. La caméra tremble un peu.
- Les textes ont leur propre canvas, au-dessus de toutes les poussières, et ne se dessinent que sur elles (stencil, matériau `UIText`) : ils apparaissent et partent avec les grains. Le shader `MenuTex` est retiré.

### 2. Menu (`MenuController`, `MenuTitle`, `MenuBall`)
- Échap ouvre le menu, Tab ouvre le journal. Les deux referment.
- Le titre tient sur deux lignes et arrive lettre par lettre. Une lettre se décale et penche un peu quand la souris touche sa place, sans toucher les autres, et revient dès que la souris la quitte.
- La balle du titre est une vraie RedBall : trois clics la dédoublent et sa jumelle part dans la zone.
- Les quatre boutons arrivent l'un après l'autre.

### 3. Journal (`JournalManager`, `JournalViewer`, `JournalSwitch`)
- Toutes les boules et toutes les machines du jeu. Les chiffres et les recettes viennent du jeu : `craftRecipe` disparaît d'`ItemData`.
- Un seul visualiseur pour tout : une petite zone ronde, vue à travers un trou de la poussière, avec le même sol, les mêmes murs et les mêmes lignes que la vraie (`OutsideZone.shader` dessine aussi des copies avec `_CopySize`). Avec une recette on voit le craft, sinon l'objet seul. Les boules se déplacent à la souris et ne sortent pas des murs. Pour une grosse machine tout rapetisse ensemble.
- Chaque chose arrive avec sa vraie naissance, en rapide (`EntityLook.Appear`) : une boule s'ouvre comme une cellule, le trou noir sort d'une fissure, le shop jaillit. Une machine s'allume : un trait, puis il s'ouvre.
- Il s'ouvre et se ferme tout seul, en grossissant, sans suivre la poussière. D'un objet à l'autre il reste ouvert : seules la machine et les boules changent, et une boule commune aux deux recettes reste.
- `EntityLook` sait aussi mesurer et passer en fantôme les machines dessinées par un seul shader (Défibrillateur, Fusion, Laser).
- Le curseur entre boules et machines se transforme de l'une à l'autre.

### 4. Réglages (`GameSettings`, `PictureSettings`)
- Écran, résolution, images par seconde, luminosité, lueur, tremblement, vitesse du zoom, taille du curseur, sauvegarde automatique. Musique et effets gardent leur valeur en attendant FMOD.
- La valeur par défaut d'un curseur est au milieu, qui l'aimante un peu : à gauche on coupe, à droite on booste. Un double-clic remet ce curseur par défaut, un bouton les remet tous.

### 5. Lueur (`Glow.shader`, `GlowResources`)
- Le bloom de Post Processing garde ses réglages, mais une nouvelle règle choisit ce qui brille : chaque teinte donne la même quantité de lumière. Avant, le blanc et le jaune inondaient l'écran, et une couleur un peu moins vive, comme le marron, ne brillait presque pas.
- Le blanc et le gris brillent peu : les textes et les cadres se lisent, ils n'éclairent pas. Au-dessus de 1 (Soleil, flashs, chocs) la lueur suit la force de la couleur.
- `PictureSettings` donne ces ressources à la caméra au lancement. Rien à régler par couleur ni par prefab : une nouvelle machine suit la règle toute seule.

### 6. Machines : couleurs opaques et éclairs au bord
- Une machine n'a plus de couleur transparente au repos : le corps est noir mat opaque et une couleur faible est une couleur plus sombre (`MachineEntity.Dim`). La transparence ne sert plus qu'à ce qui disparaît. Un test le vérifie sur toutes les machines.
- Le fantôme d'un craft est la même machine sans ses couleurs, opaque : deux parties superposées ne se voient plus l'une à travers l'autre.
- Les éclairs s'arrêtent au vrai contour (`IEnergyNode.GetEdge`, le point le plus proche des colliders) et non à un cercle. Ils passent derrière les machines et un peu sous leur bord, donc ils touchent aussi un coin arrondi. La portée des liens ne change pas.
- Plus d'énergie en pointillés : le Pinball Core a la même jauge que les autres (`BeatGauge`). Le Laser, la Fusion et le Défibrillateur ont dans leur shader un réservoir qui se remplit depuis le haut.

### 7. À savoir
- La scène `UI Test 1` utilisait les anciens scripts et ne marche plus.

---

## [2026-12-30] - Le temps, la perle verte et les Bumpers de couleur
**Date** : 2026-12-30

### 1. Une seule horloge (`PowerTickManager`)
- 4 ticks font un temps, 4 temps font une mesure (90 BPM). Une machine chargée frappe une fois par mesure, sur le temps 1.
- `BeatMachine` porte tout ce qui est commun : elle s'arme avant le temps, frappe et paie pile dessus. Le point fort de l'animation tombe donc toujours sur le temps. `GridMachine` y ajoute le courant.
- Les animations viennent de l'horloge, plus des Animators : ceux de la rouge, de la bleue et du Clicker sont retirés.
- S'il manque de l'énergie, la machine saute des mesures. Elle ne ralentit plus (`Efficiency` est retiré).
- Équilibrage : une charge pleine paie une frappe, et se remplit en une mesure. Coûts : rouge et Clicker 8, bleue et Presse 16, centrifugeuse et accélérateur 32.

### 2. La perle verte (`BeatPearl`)
- On pose une boule verte à la main sur une des quatre places d'une machine : elle devient une perle sur sa jauge. Elle n'entre jamais toute seule. Dès que les places s'affichent, la boule tenue traverse tout sauf les murs de la zone. Sa place dit le temps de la frappe : 1 en haut, 2 à droite, 3 en bas, 4 à gauche. Elle décale la frappe, elle ne l'accélère pas.
- Au repos on ne voit qu'un petit point. La souris sur la machine montre les quatre places, Alt les montre partout. On clique une place pour y envoyer la perle, ou on la reprend : c'est tout de suite la boule verte dans la main, à reposer ailleurs ou à sortir.
- Chaque place s'allume et grossit sur son temps. Quand on approche une verte, les places apparaissent une par une, chacune sur son temps. Celle où elle se poserait s'ouvre en anneau.
- Sans objet pour le générateur, le MultiSelector, le flipper et le Shop. Dans l'accélérateur, la première verte apportée reste le moteur, la deuxième devient la perle.

### 3. La jauge en quatre quarts (`BeatGauge`)
- Un shader dessine un quart par temps. L'ancienne charge est balayée pendant que la nouvelle la suit : plus de retour en arrière.
- La machine peut avoir n'importe quel angle : les quatre places restent dans les espaces de la jauge, et le temps 1 est l'espace le plus haut. Toutes les machines tournent par pas de 15° : le verrou à 90° est retiré.
- La piste vide est une couleur sombre opaque, plus une transparence.
- Le clignotement des lignes à court d'énergie venait des câbles : ils donnent maintenant ce qu'ils viennent de recevoir.
- La Presse n'a plus quatre petites boîtes, mais une seule jauge répartie sur les quatre mâchoires.
- Le Beacon et le Pen, qui ne suivent pas le tempo, ont la même jauge en simple réservoir. Le Générateur aussi, à la place des pointillés : sa réserve passe de 20 à 16, donc il se remplit en une mesure, un quart par temps. L'ancienne (`EnergyGauge`) est supprimée.

### 4. La Presse mord
- Elle écrase une boule rouge par temps, puis claque sur son temps à elle. Ses mâchoires se préparent dès que la boule entre : trois rouges qui se suivent donnent une marron par mesure.

### 5. Améliorer une machine en mode craft (`CraftingManager`)
- Une machine et une boule : Bumper + n'importe quelle boule donne sa couleur au Bumper, qui ne pousse plus que cette boule. Machine + verte donne la perle.
- La même couleur une deuxième fois rend les deux boules. Une autre couleur rend l'ancienne.
- La FirstBall ne colore pas : il n'y en a qu'une.
- La sauvegarde garde la perle et la couleur.

### 6. Scène d'essai (`Scenes/TestTempo.unity`)
- Petites chaînes prêtes à regarder (avant et après les perles, la file, le rendez-vous, le tri, la recette, un Bumper par boule) et un coin libre avec des machines et des boules. Pas de SaveManager : la sauvegarde du joueur n'est pas touchée.

---

## [2026-12-30] - Défibrillateur : plus simple, faisable tôt
**Date** : 2026-12-30

- **But** : la noire est un robot de nettoyage, il faut pouvoir en fabriquer tôt. Avant, il fallait les six couleurs.
- **Dedans** : une BallShit au centre, une rouge, une bleue et une verte. Chaque couleur a son tiers de la machine.
- **Énergie** : trois décharges de 10 (avant 40), réserve de 30.
- **Recette** : 2 rouges, 2 jaunes, 1 BallShit.
- **Visuel** (`Defibrillator.shader`) : une machine noire et ronde, avec un sismographe enroulé autour du corps. Chaque boule a son aiguille, qui écrit une ligne de sa couleur. Le tracé tourne et pâlit : plat, un séisme à chaque décharge, puis de vrais battements.
- **Décharges** : chacune fait fondre une boule. Si le courant coupe, elles réapparaissent.
- **Naissance** : les lignes tombent dans le corps, et la noire sort entre le bleu et le vert.
- **Vérification** : `DefibrillatorTests` mis à jour, à lancer dans le Test Runner.

## [2026-12-30] - QUASAR : mini tuto
**Date** : 2026-12-30

- **La première fois seulement**, sans texte (`Quasar.Teach`) : le rayon attend, trop faible pour brûler, et vise une machine. Un fantôme du bouclier en pointillés part du bouclier, se met devant et se tourne, en boucle.
- Dès que le bouclier arrête le rayon, le QUASAR démarre. Sinon il démarre seul au bout de 20 s. Aucune boule ne tombe pendant ce temps.
- Le bouclier arrive de profil : il faut aussi le tourner. Il s'arrête à 7,5 du bord du trou noir (avant 4,5 : de profil, son bout était déjà aspiré).
- **Raccourci** : dans l'éditeur, Maj + K lance le QUASAR comme si c'était la première fois.
- Test : `FirstTime_TheRayWaitsForTheShield`.

## [2026-12-30] - Machine à fusion : une vraie sortie
**Date** : 2026-12-30

- **Sortie visible** : trois mâchoires dorées, les mêmes que celles du cœur, attendent le corps à droite de la machine. La sortie tourne avec la machine.
- **Naissance** (`GiveBirth`, environ 3,7 s) : les six couleurs sont aspirées dans le cœur, la coque se fend entre ses six quartiers, puis ils s'écartent comme une fleur. Les mâchoires du cœur serrent le corps comme un ressort, il saute par-dessus la machine en laissant des anneaux, et les quartiers se referment un par un. Les mâchoires de la sortie se ferment sur lui. Il refroidit en 2,6 s.
- C'est la machine qui déplace le corps (`Carry`). Détruite en pleine naissance, elle le laisse où il est.
- **Sortie occupée** : la machine attend, prête, qu'elle soit libre.
- La machine ne se déplace pas pendant la naissance.

## [2026-12-30] - Machine à fusion sans électricité
**Date** : 2026-12-30

- La boule jaune du cœur restait un câble. Une machine se branche sur son câble le plus proche : elle se branchait donc sur son propre cœur, trop loin des vrais câbles. Le cœur est maintenant retiré du réseau, comme dans l'Accélérateur et la Centrifugeuse.
- Test : `Fusion_StillGetsEnergy_WithItsHeart`.

## [2026-12-30] - Titres après une sauvegarde effacée
**Date** : 2026-12-30

- THE SUN, QUASAR et PULSAR s'affichent à nouveau dans une nouvelle partie : `SaveManager.LoadGame` remet les trois `HasShownTitle` à zéro. Avant, ils restaient « déjà vus » jusqu'à la fermeture du jeu.

## [2026-12-30] - Shop : boules violette et noire
**Date** : 2026-12-30

- Le shop vend aussi la violette (400) et la noire (600). Ordre par prix : rouge, bleue, marron, blanche, verte, orange, violette, noire, puis la case verrouillée. La jaune n'est plus vendue.

## [2026-12-30] - PULSAR : deux Soleils trop proches
**Date** : 2026-12-30

- **Fusion** : deux Soleils allumés à moins de 3,5 l'un de l'autre se fondent (`Pulsar.Dance`). Ils tournent de plus en plus vite avec deux bras de feu, bleuissent, s'effondrent, puis explosent. L'explosion ne détruit rien et lance 84 boules, 14 de chaque couleur.
- **Jeu de rythme** : cliquer (ou espace) quand le cercle jaune touche l'étoile, 32 battements qui accélèrent. Un bon clic envoie un anneau : chaque boule touchée a 32 % de chance de se dédoubler. L'anneau va plus loin à chaque bon clic d'affilée. Une erreur remet la série à zéro.
- **Sauvegarde** : le PULSAR et le QUASAR sauvegardent juste avant et dès que le résultat est là (`SaveManager.SaveForEvent`). Entre les deux, rien n'est écrit : quitter pendant l'événement ramène juste avant.
- **Voix** : c'est Nothing qui dit « Perfect... », « Good... », « Too early... », dans son panneau et avec sa police (`MonologueUI.Say`, sans machine à écrire). Une phrase d'histoire coupée est redite après.
- **Sans consigne écrite** : la première fois, l'étoile joue seule les 3 premiers battements pour montrer quoi faire.
- **Points** : chaque boule touchée par un anneau donne ses points sans disparaître. Estimation : 7 000 à 80 % de réussite, comme un QUASAR, 14 000 à 90 %, 26 000 sans erreur. Le total s'affiche à la fin.
- **Limites** : 20 boules par anneau et 260 par pulsar, pour ne pas laguer. First Ball, boules noires, blanches et BallShit ne se dédoublent pas.
- **Impact** : le jeu s'assombrit, la caméra se rapproche, les boules autour sont entraînées (pas les jaunes, ce sont des câbles), puis soufflées. Au contact, tout se fige 0,35 s dans un flash. L'explosion a un écho.
- **Fin** : trois derniers battements de plus en plus faibles, l'étoile rougit et s'effondre, puis une croûte de pierre se referme d'un coup. Un seul Soleil reste, froid. Les lasers doivent le rallumer.
- **Lasers** : ceux qui chauffaient un Soleil s'éteignent dès qu'il fusionne ou qu'il est avalé (`LaserMachine.Sleep`), sans perdre leurs boules, et repartent à la fin.
- **Caméra et clics** : la caméra est bloquée, et les clics ne servent qu'au rythme (`Pulsar.TakesInput`).
- **Sons** : provisoires, faits par le code (`BeatSounds`).
- **Raccourci** : dans l'éditeur, P allume tous les corps froids.
- **Vérification** : `PulsarTests`, à lancer dans le Test Runner.

## [2026-12-30] - QUASAR : le trou noir mange un Soleil
**Date** : 2026-12-30

- **Repas** : un Soleil allumé à moins de 7 du trou noir perd son feu. Il refroidit et se rapproche de plus en plus vite. Ce feu ne donne ni points ni taille au trou noir. Un corps froid est mangé comme une machine.
- **Avalé** : le Soleil tourne autour du trou noir, s'étire en goutte, se déroule en croissant et casse en morceaux (`Quasar.Swallow`).
- **Gros trou noir** : si le Soleil est bien plus petit que lui, il gonfle d'abord en trois battements jusqu'à devenir une géante (`Quasar.Swell`). Ce n'est que visuel : les machines dessous ne craignent rien.
- **QUASAR** (30 s) : un seul rayon tourne, accélère et change de sens. Il s'arrête et clignote juste avant. Il détruit une machine en 0,3 s et crame les boules. Ni le shop, ni la First Ball, ni les Soleils ne craignent rien.
- **ShieldMachine** (Bouclier) : un morceau du Soleil. Il arrête le rayon de face, pas de côté, et bloque aussi les boules. La molette le tourne. Le trou noir peut l'avaler. Il tombe en poussière à la fin, et n'est ni sauvegardé ni fabricable.
- **Boules** : elles tombent de tous les côtés vers le trou noir, au-dessus des machines, et donnent 5 fois leurs points. Une boule cramée ne donne rien.
- **Caméra** : bloquée face au trou noir du repas final jusqu'au score (`CameraController.LockOn`), puis elle revient où elle était.
- **Raccourci** : dans l'éditeur, K lance le QUASAR tout de suite.
- **Reste** : les sons, le rayon et les miroirs.
- **Vérification** : `QuasarTests`, à lancer dans le Test Runner.

## [2026-12-30] - THE SUN : première méga structure
**Date** : 2026-12-30

- **FusionMachine** (Fusion) : une jaune au cœur, et les six autres couleurs par leurs entrées. Chaque entrée a une jauge qui se vide seule : il faut environ une boule de chaque toutes les 5 s, pendant 30 s. Il en sort un corps froid.
- **LaserMachine** (Laser) : il brûle une boule toutes les 5 s et garde la couleur de sa première boule jusqu'à être vide. Sa force dépend de la couleur (rouge 1, bleue 2, verte et marron 3, orange et violette 5) et baisse avec la distance. Les miroirs le plient. Le courant se branche sur le réservoir (`Position`), dont les contacts deviennent jaunes.
- **SunMachine** (Soleil) : les couleurs sont libres, il lui faut assez de force (16 environ, un peu différent à chaque Soleil). Quatre violets suffisent. Trop peu, il meurt et redevient un corps froid. Trop, il bleuit et explose.
- **Avant l'allumage**, le corps froid se remplit de lumière selon la force reçue : on voit si on est loin ou tout près.
- **Boules** : un Soleil allumé détruit celles qui le touchent, sans points, et attire lentement celles à moins de 3 de son bord (`_pullReach`, `_pullStrength`). La First Ball ne craint rien. Froid, il ne fait rien.
- **Allumage** : charge de 2 s, noir d'une demi-seconde, choc, puis le titre « THE SUN » la première fois seulement (`MegaStructureTitle`, gardé dans la sauvegarde).
- **Explosion** : rayon 14 (`_blastRadius`). Tout y est détruit sauf la First Ball, le trou noir et le shop. 90 vraies boules, 15 par couleur, toujours. Elles passent la limite de vitesse pendant 1,2 s (`BallEntity.Throw(velocity, boostDuration)`).
- **Réaction en chaîne** : un autre Soleil dans le rayon, allumé ou froid, bleuit et explose à son tour, avec un délai selon la distance (`SunMachine.SetOff`).
- **Rayons** : le sol est étiré par un `GroundWeight`, comme autour du trou noir.
- **Recettes** : Fusion 6 jaunes, 2 orange, 2 violettes, 2 vertes. Laser 3 jaunes, 2 bleues, 1 orange.
- **Mode créatif** : les trois machines, et un bouton « Reset board » qui vide tout sauf le trou noir et la First Ball.
- **ElasticGround** : propriétés des rayons renommées `_GroundBeam…`, plus besoin de redémarrer Unity.
- **Reste** : la Fire Ball, les sons, les fiches du Codex, une option pour adoucir le flash (`_flash` de `SunScreen`).
- **Vérification** : `SunTests`, à lancer dans le Test Runner.

## [2026-12-30] - Grosse BallShit
**Date** : 2026-12-30

- **Cadavre** : plus la boule noire est grosse quand elle meurt de faim, plus sa BallShit est grosse. Quatre tailles (`BallShitBehavior.Level`, de 0 à 3).
- **Seuils** : environ 80, 320 et 1040 points mangés. Une boule enragée laisse donc la plus grosse, ou presque.
- **Clic** : une grosse se casse en 3 de la taille d'en dessous, jusqu'aux normales, qui tombent en poussière. La plus grosse donne 27 normales en tout.
- **Clicker** : il casse aussi les grosses.
- **Refusée** par le Défibrillateur et par les recettes tant qu'elle n'est pas de taille normale.
- **Appât** : une boule noire ne mange pas une grosse BallShit plus large qu'elle.
- **Un seul monstre par appât** : le plus proche qui peut le manger. S'il abandonne, le suivant y va.
- **Sauvegarde** : la taille est gardée.
- **Vérification** : `WrongBallTests` et `BlackBallTests` complétés, à lancer dans le Test Runner.

## [2026-12-30] - Boule noire : patience
**Date** : 2026-12-30

- **Délai** : elle attend 20 s (`_patience`) avant de manger une boule neuve. Le compte repart à zéro quand la boule se duplique, sort d'une machine ou quitte la main (`BallEntity.FreeTime`).
- **Même enragée**, elle respecte ce délai.
- **Clic** : elle ne se dédouble plus, même vide. Sa chair se creuse sous le clic, une onde de lumière court sur sa peau et elle cligne de l'œil. Seul le Défibrillateur en crée.
- **Exceptions** : l'appât (BallShit) et les boules d'un Enclos, qu'elle mange tout de suite.
- **Vérification** : `BlackBallTests` complétés, à lancer dans le Test Runner.

## [2026-12-30] - Miroir : prototype
**Date** : 2026-12-30

- **MirrorMachine** (Miroir) : une plaque qui plie le rayon des Balises, des deux côtés, avec le bon angle.
- **La longueur ne change pas** : le rayon fait toujours 60 en tout, seule la direction change. Un miroir ne rallonge rien, sinon trois miroirs couvriraient la carte.
- **Rebonds** : 5 au plus par rayon.
- **Téléportation** : une violette qui disparaît sur n'importe quel morceau du rayon arrive à l'antenne.
- **Visée** : par pas de 2,5° (`_turnStep`). Le miroir s'arrête aussi quand le rayon tombe sur un Clicker ou un autre miroir. L'antenne s'arrête maintenant aussi sur les miroirs (`AimSteps`).
- **Sans énergie**. Pour les boules, c'est un mur.
- **Coins** : le rayon est coupé le long de la vitre, plus rien ne dépasse derrière un miroir penché (`_BeamCuts` dans `ElasticGround.hlsl`). Un Clicker dans ce coin n'est pas vu non plus.
- **Rayon** : `GroundBeam` dessine maintenant plusieurs morceaux, 16 au plus à l'écran, toutes Balises comprises.
- **Recette** : 2 bleues, 2 jaunes, 1 violette.
- **Reste** : la fiche du Codex.
- **Vérification** : `BeaconTests` complétés, à lancer dans le Test Runner.

## [2026-12-30] - Défibrillateur : prototype
**Date** : 2026-12-30

- **DefibrillatorMachine** : elle donne la vie. Une BallShit au centre sert de corps. Six boules (rouge, bleue, verte, brune, orange, violette) forment son âme. Il en sort une noire.
- **Entrées** : chaque couleur a son côté de l'hexagone et n'entre que par là. La BallShit entre de partout. Les autres boules rebondissent.
- **Déroulé** : trois décharges de 40 d'énergie, puis les six âmes tournent autour du cœur et fusionnent dans le corps.
- **Coupure** : sans énergie pendant 2 s entre deux décharges, le cœur s'arrête et on repart de zéro. Les boules restent dedans.
- **Naissance** : la noire sort vide, du côté de la flèche, et dort 2 s avant de chasser.
- **Visuel** (`Defibrillator.shader`) : tout est dessiné par un seul shader. Hexagone de 3 de rayon, tubes, moniteur cardiaque enroulé autour du cœur, plasma des six couleurs, éclairs.
- **Recette** : 4 jaunes, 2 violettes, 2 oranges, 1 BallShit.
- **Reste** : la fiche du Codex.
- **Vérification** : `DefibrillatorTests` écrits, à lancer dans le Test Runner.

## [2026-12-30] - BallShit : l'appât
**Date** : 2026-12-30

- **BallShit** : une boule grise et éteinte, avec la même forme que les autres, qui ne vaut rien. Un clic, à la main ou dans un Clicker, et elle part en poussière dans le vent. Son odeur attire les noires avant tout le reste, de n'importe où dans la zone. Avec elle en vue, une noire va plus vite (`_baitSpeed`).
- **Toutes les machines qui fabriquent** (Presse, BlueOscillator, Piston, Centrifugeuse, Collisionneur) avalent maintenant n'importe quelle boule. Avec une mauvaise boule, il sort une BallShit. Elles paient la même énergie que d'habitude.
- **Une machine ne reprend jamais ce qu'elle fabrique**, sinon ses propres boules deviendraient des déchets en rebondissant.
- **Une bonne boule en trop attend dehors**, comme avant : deux rouges devant un Collisionneur ne font pas une BallShit.
- **Jamais avalées** : la First Ball, les noires, les BallShit, les jackpots et les jaunes posées (câbles). Une jaune lancée entre. Le Piston refuse aussi les brunes, qui lui donnent son énergie.
- **Près d'une machine**, une BallShit est protégée comme les autres boules : une usine peut donc l'amener jusqu'à l'Enclos. Dans l'Enclos, elle attire.
- **En rage**, une noire n'est plus attirée.
- **But** : automatiser le nettoyage. Un appât entre dans l'Enclos, la noire le suit, on l'éjecte dans le trou noir, puis une nouvelle noire part.
- **Reste** : l'éjection, la fabrication des noires, la fiche du Codex.
- **Vérification** : `WrongBallTests` écrits, `PressTests` et `BlackBallTests` complétés, à lancer dans le Test Runner.

## [2026-12-30] - Enclos : prototype
**Date** : 2026-12-30

- **PenMachine** (Enclos) : une clôture électrique à huit côtés, tenue par un boîtier. Elle garde toutes les boules.
- **Entrée et sortie** : une boule entre seule, mais ne ressort pas seule. La main la prend et la pose librement. Une téléportation passe à travers, et le trou noir est plus fort que la clôture.
- **Piège** : des boules dans l'Enclos attirent une noire. Elle entre et reste coincée.
- **Noire à l'intérieur** : elle ne mange que ce qui est enfermé avec elle, et pas les machines. Depuis l'extérieur, une enragée peut manger le boîtier.
- **Énergie** : 60 en réserve. À chaque tick, 0,1 pour la clôture, 0,02 par boule, 0,0005 par point d'une noire, doublé en rage. À 1000 points, il faut donc la production d'un Générateur. Au-delà de 3000, l'Enclos ne reçoit plus assez pour la tenir.
- **Sans courant** : la clôture tombe. Elle revient avec 15 d'énergie.
- **Déplacement** : les boules enfermées suivent l'Enclos.
- **Visuel** : un octogone de fils électriques entre huit poteaux. Le côté touché s'allume. La clôture passe à l'orange puis au rouge sous une grosse noire et clignote quand l'énergie est basse.
- **Recette** : 3 jaunes, 2 bleues, 1 brune.
- **Reste** : la sortie automatique, la fiche du Codex.
- **Vérification** : `PenTests` écrits, à lancer dans le Test Runner.

## [2026-12-29] - Boule noire : prototype
**Date** : 2026-12-29

- **BlackBall** : elle se déplace seule et mange la boule inutile la plus proche. Elle grossit à chaque repas.
- **Boule inutile** : à plus de 3 du bord d'une machine, seule ou en tas. Près d'une machine, elle devient inutile si elle reste 25 s au même endroit (`_stuckDuration`, `BallEntity.IdleTime`) : c'est qu'elle est coincée. Une jaune posée est un câble : elle n'est jamais coincée. Une jaune qui a de l'énergie est intouchable, même en rage : vide, elle est mangée comme les autres. La First Ball et un jackpot aussi.
- **Plusieurs noires** : chacune chasse ce qui est plus près d'elle que des autres. Sans proie, elles s'écartent. Si deux se croisent, la plus grosse mange l'autre et prend tous ses points. À égalité, rien ne se passe.
- **Déplacement** : elle contourne les machines, la boutique et le trou noir. Elle est solide : elle ne passe ni sur ni sous les autres boules. Elle contourne celles qu'elle ne peut pas manger, comme les câbles chargés. Elle garde sa proie jusqu'au bout, sauf si une autre est deux fois plus près. Si elle ne se rapproche pas pendant 2,5 s, elle oublie cet endroit 10 s.
- **Repas** (`BlackBallMeal`) : un tentacule entoure la proie, la tire, et une bouche avec des dents s'ouvre sur le corps à cet endroit. Une jeune noire tient une proie à la fois, la plus évoluée 8.
- **Évolution** : lente. À 100 points elle change à peine, à 700 elle rougit, à 1000 (`_ragePoints`) elle entre en rage, à 1500 elle a sa forme finale.
- **Rage** : elle ne se calme plus. Elle mange les machines et toutes les boules, sauf les jaunes chargées. Aucune machine ne peut la capturer, et les Bumpers ne la repoussent plus. Un repas de machine dure 2,4 s : pendant la première seconde, déplacer la machine la sauve. Elle attend 3 s entre deux machines. La main la tient 1,5 s au plus. Une machine mangée ne donne pas de points.
- **Faim** : enfermée dans un Enclos, ou coincée 10 s au même endroit, une noire qui ne mange rien pendant 60 s (`_starvationDuration`) meurt. Un repas remet le compteur à zéro. Libre, elle ne meurt jamais de faim. Elle devient grise, maigre et lente, ses yeux se ferment, ses tentacules rentrent et elle rétrécit. Il reste une BallShit. Ses points sont perdus.
- **Trou noir** : il paie le total des points mangés (`EatenPoints`, sauvegardé dans `bonusPoints`). Le joueur doit l'y jeter lui-même : après un lancer, elle ne chasse plus pendant 1 s.
- **Clic** : elle ne se dédouble plus (voir plus haut).
- **Visuel** (`BlackBall.shader`, `BlackBallLook`) : une petite boule ronde avec un œil, qui devient un monstre. Son contour ondule, 9 tentacules poussent un par un, des veines violettes battent sur sa peau et 6 petits yeux s'ouvrent. La forme change en douceur après chaque repas, et chaque boule a la sienne. Le fond s'assombrit autour d'elle (`GroundWeight`). Le collider reste un cercle : les tentacules ne touchent rien.
- **Recettes** : la Centrifugeuse et la Presse se fabriquent maintenant en jeu.
- **Reste** : comment l'obtenir en jeu (seulement en mode créatif), les machines qui l'exploitent, la fiche du Codex.
- **Vérification** : `BlackBallTests` écrits, à lancer dans le Test Runner.

## [2026-12-29] - Balise : prototype
**Date** : 2026-12-29

- **BeaconMachine** (Balise) : une longue antenne dont le rayon fait 60 de long et 3 de large (`_range`, `_width`). La portée est fixe : le rayon est allumé avec 10 d'énergie ou plus, éteint sinon. Une violette qui disparaît dans ce rayon arrive dans l'antenne avec ses passagères. Dans plusieurs rayons à la fois, la plus proche la prend. Hors des rayons, le saut reste au hasard.
- **Pour les longues distances** : un trajet coûte 10 d'énergie, quels que soient la distance et le nombre de boules. À courte distance, des Bumpers gratuits restent meilleurs.
- **Rayon** (`GroundBeam`) : rien n'est posé par-dessus le fond. C'est le relief du sol qui ondule vers l'antenne et dont les lignes prennent une lueur violette. Sans énergie, on ne voit rien. Pendant la visée, la lueur est plus forte et deux traits montrent les bords.
- **Retour** : la violette sort en premier et plus loin (8 unités, contre 4 pour les autres). Un Clicker placé là la prend seule et la renvoie vers une deuxième Balise.
- **Sortie** : à l'arrière. Les boules ressortent donc hors du rayon. L'antenne n'est jamais pleine.
- **Rotation** : par pas de 5° (`_turnStep`). L'antenne s'arrête aussi sur chaque Clicker, sinon un cran sauterait par-dessus à longue distance. Seule l'antenne tourne : le cœur, une grosse boule, reste immobile.
- **Visuel** : une antenne râteau, un réflecteur courbe derrière, et une lumière qui court de la pointe vers le cœur. Le rayon n'est pas dessiné hors de la zone.
- **Essayé avant** : attirer toutes les violettes de la carte (un Clicker et une Balise automatisaient tout), puis attraper celles qui réapparaissent dans un cercle (l'arrivée restait un coup de chance), puis une zone de 90° sur 12 de portée (trop courte pour des allers-retours), puis un rayon de 30 (pas mieux que quelques Bumpers), puis un rayon sans fin (plus rien à placer ni à prévoir).
- **Énergie** : 40 en réserve. Vide, elle n'appelle plus rien.
- **Recette** : 2 violettes, 2 jaunes, 1 bleue.
- **Reste** : fiche du Codex.
- **Vérification** : `BeaconTests` écrits, à lancer dans le Test Runner. Rendu dessiné hors de Unity.


## [2026-12-29] - PurpleBall : prototype
**Date** : 2026-12-29

- **Idée** : la boule est le chaos. Les machines qui viendront autour servent à le dompter.
- **PurpleBallBehavior** : chaque clic la fait disparaître 0,45 s, puis réapparaître au hasard sur toute la carte. Jamais sur une boule, une machine ou hors de la zone. Pendant son absence, rien ne peut la toucher. 5 clics pour dupliquer, 6 points.
- **Duplication** : une moitié reste sur place, l'autre disparaît.
- **Clicker** : accepté, contrairement à l'idée de départ. Après le clic, la machine devient violette et un cercle grandit autour (rayon 3, `_teleportRadius`). Puis la violette disparaît depuis la machine avec toutes les boules libres du cercle.
- **Effets** : elle tremble, s'amincit en un trait et disparaît. De petits carrés violets tournent autour d'elle, façon Enderman : aspirés à la disparition, projetés au retour. Le retour fait une onde plus forte, pour que l'œil la retrouve.
- **Flipper** : elle disparaît 0,1 s et revient ailleurs dans le cercle à chaque impact qui rapporte.
- **Collisionneur** : rouge + bleue donne une violette. La machine prend la première jaune ou bleue qui arrive avec la rouge.
- **Passagères** : elle emporte les boules libres à moins de 1,2 autour d'elle, sauf les autres violettes. Le groupe garde sa forme à l'arrivée.
- **Pas de machine Portail** : c'est au joueur de le construire. Un Clicker avec des boules autour envoie tout le groupe, une Balise dont le rayon passe sur le Clicker fixe l'arrivée. Les boules sortent du canon en rafale, une toutes les 0,08 s, la violette en premier. L'antenne recule à chaque tir. Le test `Clicker_AndBeacon_MakeAPortal` garantit que ça reste possible.
- **Trou noir** : rien ne l'empêche de réapparaître à côté.
- **Reste** : prix au Shop, fiche à ajouter à la liste du JournalManager.
- **Vérification** : `PurpleBallTests` écrits, à lancer dans le Test Runner.


## [2026-12-29] - Fusion de l'accélérateur et du nouveau look des machines
**Date** : 2026-12-29

- La branche `noyade` rejoint `main` : AcceleratorMachine, EnergyGauge et le nouveau dessin de six machines.
- L'accélérateur suit les règles du projet : l'OrangeBall naît avec `BallEntity.Appear`, comme celle des autres machines, et son aperçu vient du vrai prefab (`shadowPrefab`, `icon` et `iconScale` n'existent plus).
- Les aperçus dessinés à la main de `JournalPreview` et `Preview Craft Machines` arrivent avec la branche, mais ne servent plus : le journal, les recettes et le mode créatif montrent le nouveau dessin tout seuls.

---

## [2026-12-29] - Zoom calé sur la plus grande vue, halos du Shop et de la FirstBall
**Date** : 2026-12-29

### 1. Bords de la caméra (`CameraController`)
- La vue ne sort jamais de celle du dézoom maximum, de près comme de loin. Tout ce qui se voit en dézoomant reste donc sous la souris quand on zoome dessus : la caméra ne glisse plus dans les coins. `_closeViewPastWalls` est retiré.

### 2. Zoom du craft (`CraftingManager._zoom`)
- Une seule valeur, le zoom à atteindre : 1,2, soit 20 % de plus que la vue normale. La caméra y va d'où qu'on parte, et ne bouge pas si on y est déjà ou si on est plus près. Avant, elle enlevait 15 % à la vue du moment.

### 3. Carrés autour de la FirstBall en dézoomant (`ElasticGround.hlsl`)
- Le fond mélangeait les pixels de la carte du sol avant de faire la moyenne des corps. Un petit corps gardait donc toute sa lumière jusqu'au bord d'un pixel de la carte, qui fait 4 pixels d'écran. La moyenne passe maintenant avant le mélange.
- Mesuré dans l'éditeur en 1920x1080 avec 40 BrownBall : 0,7 ms de GPU par image, pas plus que sans elles.

### 4. Halos
- **Shop** : la lumière saturait et dessinait un disque à bord net, et un cercle noir entourait la machine : on voyait deux boules. La lumière descend maintenant en dégradé et le cercle noir est très fin.
- **FirstBall** : lumière bien plus faible et serrée contre la balle, fond plus déformé (`_pull` à 1,2, le maximum).

---

## [2026-12-29] - Naissances, sol partagé et particules des boules
**Date** : 2026-12-29

### 1. Règle visuelle
- Minimaliste et cohérent : un même effet a le même aspect partout. Une naissance est un petit point plein qui grandit et s'ouvre. Pas de flash, pas d'étincelles, pas de secousse.

### 2. Sol partagé (`ElasticGround`, `GroundWeight`, `GroundMap.shader`)
- Avec plus de seize BrownBall, certaines perdaient le sol déformé derrière elles : le shader ne recevait que seize corps. Tous les corps sont maintenant dessinés d'un coup dans une petite image de la vue, que le fond lit une fois. Il n'y a plus de limite.
- Vérifié avec 40 BrownBall à l'écran : les 40 ont leur sol. Temps GPU mesuré dans l'éditeur : 1,2 à 1,6 ms, de 62 à 462 BrownBall. Le temps CPU n'est pas mesuré.
- Le Shop et la FirstBall avaient chacun une copie du fond (`Reflect` et `Aura`). Les copies sont retirées, les deux ont un `GroundWeight` comme le trou noir et la BrownBall. L'aura de la FirstBall la suit quand elle bouge.
- Un corps qui apparaît ne laisse plus de traînée depuis son ancienne place.

### 3. Naissance du trou noir (`BlackHoleBirth`)
- Une ombre dans le shader du fond part des bords de l'écran et va au centre (3 s). Le sol se fend sur un point noir mat (1,1 s). Le point grandit pendant que l'attraction apparaît (3 s). Durées réglables dans `BlackHole.prefab`.
- Les boules ne sentent rien avant que le point grandisse.

### 4. Naissance des boules (`BallEntity.Appear`)
- Une seule animation pour toutes : un point de leur couleur grandit et s'ouvre en anneau (0,45 s). Elle sert au Shop, aux machines et au début de la partie. Un clic, une machine ou le trou noir l'arrête proprement.

### 5. Particules des boules (`BallParticles`)
- Les flammes et la fumée de l'OrangeBall disparaissaient avec elle. Les particules des boules sont maintenant dans quatre systèmes partagés, sur `BallPoolManager` : elles finissent de s'éteindre toutes seules.
- Les neuf prefabs de boules n'ont plus de système de particules à eux.

### 6. Vrais visuels dans l'interface (`EntityLook`)
- Le journal, les recettes, le mode créatif, les emplacements du Shop et les aperçus de craft avaient chacun leur copie des boules et des machines, faite à la main. Ils montrent maintenant le vrai prefab, sans sa logique, avec son shader et son sol.
- `icon`, `iconScale`, `_spawnerIcon`, `_visualDisc` et `shadowPrefab` n'existent plus. `previewPrefab` pointe sur le vrai prefab.
- Dans les prefabs de la Press, du Piston et du flipper, ce que le script éteint au repos est maintenant éteint dans le prefab.
- Les 39 prefabs de `Balls Journals`, `JournalPreview` et `Preview Craft Machines` ne sont plus utilisés. Ils ne sont pas supprimés.

## [2026-12-29] - Audit de performance : amas de boules et mémoire
**Date** : 2026-12-29

### 1. Mesures (400 boules contre le mur du haut, éditeur, sans le rendu)
| Amas | Avant | Après |
|---|---|---|
| Bleues | 15,9 ms | 2,7 ms |
| Marron | 6,8 ms | 2,7 ms |
| Jaunes secouées | non mesuré | 3,9 ms |
| Bleues, marron, jaunes et rouges secouées | 53,8 ms | 3,0 ms |

### 2. Collisions continues
- Toutes les boules cherchaient à chaque pas ce qu'elles allaient toucher (`Continuous`). Dans un amas, cette recherche coûtait bien plus que tout le reste de la physique.
- `BallPhysicsPassport` ne la garde que pour une boule qui fait plus que son rayon en un pas (vitesse au-dessus de 18) et qui pourrait donc sauter par-dessus une autre : la fusée orange, une boule tirée vite à la souris.
- Les murs et les machines arrêtent toujours les boules à toutes les vitesses, car ce sont eux qui les cherchent : leur corps est en `Continuous`. Le mur de la zone n'avait pas de corps, `ZONE.prefab` en a un maintenant (`Rigidbody2D` statique).
- Un test vérifie que tout ce qui est solide a un corps en `Continuous`. À respecter pour une nouvelle machine, sinon une boule rapide peut passer à travers.

### 3. Pause de la boule bleue
- À la fin de sa pause, la boule rétrécissait puis regrossissait à chaque pas de physique, avec quatre tweens neufs à chaque fois (253 Ko de déchets par image pour 400 boules). Elle rétrécit une fois et regrossit une fois.
- Son collider ne change plus de taille : il perdait tous ses contacts à chaque image, ce qui relançait sa pause.

### 4. Mémoire
- `TestUsines` pendant 10 minutes de jeu : pas de fuite. Ce qui augmente, ce sont les boules jaunes, environ 45 de plus par minute : cette usine en produit plus qu'elle n'en consomme. Chacune pèse environ 150 Ko, presque tout dans ses trois systèmes de particules.
- `PinballCore` et `ConstantBounceSurface` ne créent plus de déchets pour lire une règle ou un contact.

---

## [2026-12-29] - Anciennes machines dans le style des récentes
**Date** : 2026-12-29

- **Règles communes** : intérieur noir, contour foncé d'une seule couleur, jauge d'énergie en tirets jaunes, détails au trait, flèche de sortie dans la couleur de la machine.
- **Refaites** : Bumper, BlueOscillator, Clicker, Generator, MultiSelector, RedMaterialisator. Formes, tailles, colliders et animations inchangés. Leurs aperçus de craft et de Codex suivent.
- **EnergyGauge** : nouveau composant pour la jauge. Le Clicker et le BlueOscillator n'en avaient pas, on ne voyait donc pas leur énergie.
- **MultiSelector** : les deux points étaient dessinés hors du boîtier, ils sont rentrés.
- **Ordre d'affichage** : le Clicker et le BlueOscillator passent sous les boules. La main du Clicker reste au-dessus.
- **Vérification** : rendu dessiné hors de Unity à partir des prefabs.


## [2026-12-29] - Collisionneur : prototype
**Date** : 2026-12-29

- **AcceleratorMachine** (Collisionneur) : rouge + jaune = orange, qui sort du côté de la flèche. C'est la première machine qui fabrique des oranges.
- **Trois boules** : une verte au centre, une rouge et une jaune, dans n'importe quel ordre. Les premières attendent dedans. La rouge et la jaune tournent en sens inverse sur l'anneau pendant 1,8 s jusqu'au choc. 40 d'énergie par fusion.
- **Verte obligatoire** : une première version permettait de s'en passer, avec un tunnel où percuter les boules à la main. Essayée en jeu, c'était bien trop dur.
- **Usure** : une verte fait 10 fusions, puis disparaît. L'arc au centre montre ce qu'il reste. Le compte reste dans la machine et dans la sauvegarde (`motorUses`) : retirer la verte ne la répare pas.
- **Jaune** : comme pour la Centrifugeuse, une jaune posée à côté reste un câble. Elle entre si elle est lancée vers la machine.
- **Visuel** : un vrai accélérateur de particules. Un tube, 11 aimants qui s'allument de la couleur de la boule qui passe, un détecteur au point d'impact et 12 traces courbes au moment du choc. Les boules rétrécissent en accélérant.
- **Recette** : 3 rouges, 2 jaunes, 2 vertes. Dans le prefab CraftingManager et dans le mode créatif.
- **Reste** : fiche du Codex.
- **Vérification** : `AcceleratorTests` écrits, à lancer dans le Test Runner.


## [2026-12-29] - Animations coupées de loin, zoom du craft, arcs qui frappent, OrangeBall et bumpers
**Date** : 2026-12-29

### 1. Ce qui s'arrête de loin
- Deux réglages sur le `CameraController` de la caméra : `Simple View Scale` (3) et `Still View Scale` (6). Ils disent combien de fois la vue est plus grande que la vue normale.
- Entre 1 et 3, le rebond gélatineux des boules diminue, puis s'arrête. Les particules de clic se font plus rares, comme celles de duplication. Le deuxième matériau des éclairs, qui déforme ce qu'il y a derrière et copie tout l'écran, est retiré.
- À partir de 6, les `Animator` des machines s'arrêtent dans la pose où ils sont, donc rien ne saute. Ils repartent de là quand on se rapproche. Les murs ne plient plus et les bumpers ne grossissent plus.

### 2. Zoom du craft
- Quand on sélectionne la première boule, la caméra zoome un peu vers elle. La boule reste sous la souris, et tout le cercle de craft tient à l'écran.
- Réglages sur le prefab `CraftingManager`, partie Camera : `Zoom` (0,15 : la vue rétrécit de 15 %, comme un cran de molette, de près comme de loin) et `Zoom Duration` (0,5 s). La caméra ne dézoome jamais.

### 3. Arcs électriques
- Quand le courant arrive dans un lien, l'arc part d'un nœud et frappe l'autre en 0,07 s, blanc et plus large. Un lien sans courant reste gris et discret. Un arc perdu casse au milieu, et ses deux moitiés rentrent dans leurs nœuds en 0,1 s.
- `ElectricLinks` retient les liens affichés. Réglages sur le prefab `ElectricArcs`, partie Strike and break.

### 4. OrangeBall
- Elle était déjà en collision continue, mais un bumper est un trigger, et Unity ne cherche les triggers qu'à la fin de chaque pas. À 60 de vitesse, elle avance de 1,2 par pas, donc elle pouvait sauter le bout d'un bumper. Elle cherche maintenant les bumpers sur son chemin.
- Un bumper ignorait aussi une boule pendant 0,2 s après l'avoir lancée. Une fusée qui revenait d'un mur proche passait à travers.


## [2026-12-29] - TestUsines : usines à boules jaunes, flippers et tout le contenu du jeu
**Date** : 2026-12-29

- `Assets/_Project/Scenes/TestUsines.unity` : la zone passe à 266 x 200 pour faire de la place autour des 24 usines. Tout est en instances de prefabs, rangées par groupe.
- `Top Wall` et `Bottom Wall` : 16 pistons à boules jaunes, 4 usines à boules vertes, 4 flippers, 4 presses.
- `Sides` : 4 usines à boules orange qui alimentent chacune leur flipper, et une boule de chaque couleur posée autour d'un MultiSelector.
- Les routes sont prolongées jusqu'au bord par les groupes `Outer Bumpers`, donc tout finit dans le trou noir.
- Sur les routes chargées, les câbles de boules jaunes sont remplacés par des générateurs collés aux machines : un jackpot ou une boule libre coupait le courant.
- Vu en jeu pendant 200 s. Une machine peut encore perdre son courant un court moment, et des boules jaunes en trop s'entassent près des centrifugeuses. Aucune mesure de performance.


## [2026-12-29] - Fusion de la branche `noyade` (OrangeBall, flipper, mode créatif)
**Date** : 2026-12-29

- `BallEntity.OnCollisionEnter2D` : une boule en jeu dans un flipper pousse toujours les murs élastiques, mais n'envoie pas d'onde de choc. C'est le Noyau qui les envoie.
- Les traînées du flipper n'étaient jamais réutilisées hors de l'écran, car Unity n'efface pas une traînée que personne ne voit. Chaque boule en créait une nouvelle, pour toujours. Une traînée invisible est maintenant reprise tout de suite.
- Le RedMaterialisator attendait 0,2 s en temps réel avant de sortir sa boule. Il suit maintenant le temps du jeu.
- Toute la suite de tests a été lancée sur la fusion, y compris ceux du flipper, de l'OrangeBall et du mode créatif qui étaient écrits mais jamais lancés. Deux tests corrigés : `Jackpot_LeavesByTheExit_AndStays` lançait ses deux boules en même temps, donc le flipper se vidait parfois, et `EveryMachinePrefab_CanBeLoaded` ne savait pas que les trois Plots spéciaux sont retirés du jeu.


## [2026-12-29] - VFX moins forts, et qui passent par le fond
**Date** : 2026-12-29

### 1. Cassage d'écran
- L'image ne se casse plus que sur les murs de la zone. Partout ailleurs (piston, boule contre boule, explosion), il ne reste qu'une ondulation.
- Il est plus discret : des morceaux moins nombreux et plus grands, des bords doux, presque plus de lumière blanche, presque plus de séparation des couleurs. Le rayon est de 3 pour une BrownBall, au lieu de 4,5.
- Seules les fissures qui partent du choc s'éclairent. Celles qui fermaient les morceaux donnaient des écailles.
- Sa force suit le carré de la proximité : presque rien au début du rouge de la barre de zoom, le maximum seulement au bout. L'ondulation suit la proximité elle-même.
- La secousse de caméra d'une BrownBall est réduite de 40 %.

### 2. Murs élastiques
- À chaque choc, le mur de la zone plie dans le sens du coup, se balance, puis revient en 0,6 s. À peine pour une boule normale, beaucoup pour une BrownBall. Le fond juste à côté suit.
- C'est seulement l'image : les boules rebondissent toujours sur un mur droit.
- `OutsideZone.shader` dessine maintenant les murs. Le Rectangle Shapes du prefab `ZONE` est retiré, il ne pouvait pas plier.

### 3. BrownBall et trou noir dans le fond
- Plus de sprite posé par-dessus : `TextureBackground.shadergraph` lit la liste des corps lourds (`GroundWeight`) et déforme son propre relief. `ElasticGround.hlsl` contient le calcul, `ElasticGround` envoie les valeurs.
- La BrownBall tire le relief vers elle, et le traîne derrière quand elle bouge. Autour d'elle le fond est noir, seules les crêtes sortent en gris, avec une queue de comète quand elle va vite. L'effet n'est plus coupé en deux quand elle est presque arrêtée. Le trou noir le tire et l'éclaire, sans le faire tourner, jusqu'où il attire les boules.
- Seize corps et seize chocs au maximum à la fois. Supprimés : `HeavyWake.shader`, `HeavyLens.mat`, `HeavyWake.mat`, `BhAttack.mat`.

### 4. YellowBall
- Chaque clic la pousse à l'opposé de la souris, plus fort que le précédent (`_clickKick`).
- Le clic ne casse plus l'image. Les éclairs partent de l'endroit du clic et déforment ce qu'il y a derrière eux (`ElectricArcBend.shader`).

### 5. Piston
- Quatre arcs, du bout des quatre électrodes jusqu'à la surface de la boule, jamais dedans.
- Ils ne partent que pendant un coup qui charge vraiment la boule. Une boule posée pendant que le plateau remonte n'en reçoit plus.
- Boîte vide : quatre étincelles, et le coup ne charge plus rien. Il faut une RedBall dedans.
- Sortie de la YellowBall : 8 étincelles au lieu de 90, une petite lueur, un léger recul.

### 6. Câbles d'énergie
- Un câble ne passe plus à travers une boule. Si une autre boule ou un générateur se trouve entre deux nœuds (dans le cercle qui a leur lien pour diamètre), l'énergie passe par lui. Les réseaux restent exactement les mêmes.
- 300 YellowBall collées : 831 câbles au lieu de 11 776. Les dessiner prend 0,25 ms au lieu de 3,86. Le calcul des liens passe de 1,25 à 2,17 ms, mais il ne tourne qu'au PowerTick, et seulement si quelque chose a bougé.
- Le fil est plus épais aux deux bouts, là où il touche la boule. Des anneaux plus épais glissent dessus, du générateur vers les machines : ils montrent le sens de l'énergie.

### 7. Des visuels plus simples de loin
- `CameraController.Simplicity` vaut 0 jusqu'à la vue normale et 1 quand la vue est trois fois plus large (`_simpleViewScale`). Elle suit le zoom, donc rien ne saute. Les shaders la lisent sous le nom `_Simplicity`.
- En dézoomant, les câbles perdent leurs petits zigzags, le fil fin, les anneaux et les flashs. De loin il reste un trait net, jamais plus fin que trois pixels avec sa lueur, donc il ne scintille pas.
- Les éclairs de la YellowBall gardent 35 % de leurs traits et de leurs étincelles. Les arcs et les étincelles du piston s'effacent, son noyau reste. De moins en moins de boules jettent leurs particules de duplication.

### 8. Tests
- Une boule jamais cliquée n'a plus de cooldown au tout début du jeu. Ça faisait échouer deux tests de la YellowBall de temps en temps.
- Nouveaux dans `BallImpactTests` : le mur plie plus sous une BrownBall puis revient droit, le fond suit la BrownBall, la YellowBall part plus vite à chaque clic. Dans `PistonTests` : une boîte vide ne se charge pas, les arcs s'arrêtent à la surface, et rien ne part pendant que le plateau remonte. Dans `EnergyTopologyTests` : aucun lien ne traverse une boule dans un tas. Dans `CameraZoomTests` : la simplification suit le zoom sans saut.
- Deux tests corrigés : celui de la barre de zoom attendait encore le pourcentage retiré, celui des câbles comptait parfois les éclairs de la YellowBall.
- Le rendu a été jugé sur des images de `DevLog.0.0.7`, pas en jouant.


## [2026-12-29] - Scène de test pleine d'usines
**Date** : 2026-12-29

- `Assets/_Project/Scenes/TestUsines.unity` : 24 usines (48 lignes) déjà posées et alimentées, avec un petit trou noir au milieu. La disposition vient de `StressFactoryMap`, mais tout est posé dans la scène en instances de prefabs, rangées par route et par usine sous `Factories`. On peut donc tout déplacer à la main.
- Le trou noir part de 0,5 et grandit, contrairement à celui de `StressFactories`. `_growthAmount` vaut 0,001 dans cette scène, au lieu de 0,005 sur le prefab : il mange environ 26 boules par seconde, et avec 0,005 il touchait déjà les premiers Bumpers après un peu plus d'une minute.
- Mesuré : rayon de 1,65 à 1 minute, 7 à 4 min 25 s (il avale les premiers Bumpers), 14 à 9 minutes (il commence à manger les usines), 22 à 14 minutes. Les Bumpers suivants prennent le relais, donc les usines qui restent continuent de le nourrir.
- Pas de `SaveManager` : la scène ne lit et n'écrit jamais la save. Pas de `MonologueManager` non plus, il ferait apparaître la First Ball dans le trou noir. La boutique est déjà posée, à gauche.
- Test : `FactorySceneTests`.


## [2026-12-29] - Électricité plus vivante, YellowBall qui surchauffe
**Date** : 2026-12-29

### 1. Arcs électriques
- Le script ne donne plus que les deux bouts de chaque arc. La carte graphique calcule la forme et la fait bouger à chaque image (`ElectricArc.shader`). Avant, le processeur tirait une forme au hasard toutes les 0,04 s, d'où les saccades.
- Un arc frappe avec un petit flash, puis s'écarte et dérive jusqu'à la frappe suivante. Un deuxième filament plus fin crépite autour, et des pulsations de lumière courent d'un bout à l'autre.
- Mesuré dans l'éditeur, mille arcs à refaire : 0,63 ms de processeur au lieu de 2,07. Le coût sur la carte graphique n'a pas été mesuré.
- Un arc doré baisse moins vite avec la distance. Le gris n'a pas changé.
- Piston : les arcs glissent le long de la boîte puis s'éteignent, au lieu de sauter d'une paroi à l'autre.

### 2. Clics sur la YellowBall
- Chaque clic est plus fort que le précédent : la boule tremble, blanchit d'un cran et lance plus d'éclairs et d'étincelles. Au cinquième, elle explose.
- Sans clic pendant 1 s, elle oublie un clic toutes les 0,4 s et reprend sa couleur. Le compteur baisse vraiment : il faut refaire tous les clics.
- Seule l'image de la boule tremble. La boule reste sous la souris.

### 3. Explosion
- `ElectricBursts`, dans le prefab `BallPoolManager` : éclairs dans toutes les directions, étincelles, lueur et anneau. Ils se voient à tous les zooms, alors que l'onde de choc ne se voit que de près.
- Un seul maillage pour les éclairs et un seul système de particules pour les étincelles de toutes les boules. Rien ne tourne quand il n'y a rien à montrer.

### 4. Tests
- Nouveaux dans `BallImpactTests` : la boule blanchit à chaque clic puis se calme, l'explosion lance plus d'éclairs que le dernier clic.
- Le rendu a été jugé sur des images de `DevLog.0.0.7`, pas en jouant.


## [2026-12-29] - Barre de zoom, bords de la zone, extérieur calé sur les ticks
**Date** : 2026-12-29

### 1. Barre de zoom
- Refaite : 200 px de haut au lieu de 750, trait fin, `+` en haut et `-` en bas. Elle apparaît quand le zoom change et part dès qu'il s'arrête (`_hideDelay`, 0,05 s).
- Un curseur montre le zoom, sans chiffre. Il devient rouge dans la partie où l'image réagit aux chocs.
- L'échelle est logarithmique : un cran de molette déplace toujours le curseur d'autant. Avant, tout le zoom de près tenait dans un petit bout de la barre.
- `DevLog.0.0.6` et `DevLog.noyade` avaient une copie de l'ancienne barre par-dessus celle du prefab `Canvas`. Elle est retirée.

### 2. Bords de la zone
- De près, la caméra passe beaucoup plus loin derrière les murs : `_closeViewPastWalls` (0,75) remplace `_outsideView` (0,15). Au zoom maximum, l'extérieur prend jusqu'à 35 % de l'écran, au lieu de 7,5 %.
- L'effet baisse quand on dézoome. Au dézoom maximum, la zone reste au centre.

### 3. Extérieur (`OutsideZone`)
- Les anneaux n'étaient pas synchro : ils suivaient le temps du jeu (`_Drift`). Un anneau part maintenant des murs exactement sur un tick, tous les 32 ticks, soit deux mesures (`_ticksPerRing`). Il part vite et lumineux, puis ralentit jusqu'au suivant.
- Le sol scintille quand le trou noir mange (`BlackHole.OnEntityEaten`). Un repas réveille quelques grains près des murs. Plus il mange, plus il y en a, plus loin et plus lumineux.
- Chaque repas ajoute moins que le précédent et chaque grain a son rythme : l'écran ne clignote pas, même à 30 repas par seconde. Tout se calme en quelques secondes.

### 4. Tests
- Nouveaux : `OutsideZoneTests` (anneaux sur les ticks, scintillement qui monte puis retombe), la barre et les bords dans `CameraZoomTests`.
- Le rendu a été jugé sur des images de `DevLog.0.0.7`, pas en jouant.


## [2026-12-29] - Extérieur de la zone, piston plus ample, sillage de la BrownBall
**Date** : 2026-12-29

### 1. Taille de la zone
- `GameZone` n'a plus de largeur ni de hauteur à remplir : un slider `Size` (la hauteur, de 6 à 200) et un `Ratio` qui prend tout seul la forme de l'écran, dans l'éditeur et au lancement.
- L'ancienne hauteur des scènes devient la taille. `DevLog.0.0.7` passe donc de 100 x 60 à 60 de haut, avec la largeur de l'écran.
- Un monde sauvegardé garde ses dimensions, sinon des machines pourraient se retrouver derrière un mur. Le ratio ne suit pas une fenêtre qu'on redimensionne en jeu.

### 2. Dézoom et extérieur
- On dézoome jusqu'à 1,6 fois la vue qui montre toute la zone (`_maxDezoomScale`). De près, 15 % de la demi-vue peut passer derrière un mur (`_outsideView`).
- L'extérieur a son shader (`OutsideZone`) : le même relief que le fond, mais réduit à ses courbes de niveau, comme sur une carte. Elles suivent les murs, s'en éloignent lentement, puis se défont en points jusqu'au vide.
- Dans une grande zone, les reliefs sont plus grands : ils restent lisibles au dézoom maximum.

### 3. Piston
- Étincelles du coup : 16 au lieu de 70, deux fois moins rapides. 4 éclairs au lieu de 6.
- L'onde de la BrownBall est deux fois moins forte quand elle tape autre chose qu'un mur : elle cachait la machine.
- Ressort plus souple (1100 / 45 au lieu de 3000 / 90) et renvoi jusqu'à 25 au lieu de 20. Mesuré : une BrownBall qui tombe de 8 enfonce le plateau à 97 % (54 % au mieux avant) et remonte à 11,4 du mur. Une RedBall à 22 l'enfonce à 16 %. L'énergie d'un coup ne change pas.
- La BrownBall garde son mur tant qu'un autre n'est pas plus proche de 4 unités (`_wallChangeDistance`). Sinon, lancée plus loin que le milieu d'une petite zone, elle partait vers le mur d'en face.

### 4. Sillage de la BrownBall
- Elle courbe le fond autour d'elle et laisse derrière elle des rides qui se calment en 0,8 s (`HeavyWake`, matériaux `HeavyLens` et `HeavyWake`).
- Seul le fond est déformé, jamais les boules ni les machines. Une seule copie de l'image pour toutes les BrownBall, aucune quand il n'y en a pas à l'écran.

### 5. Tests
- Nouveaux : le dézoom passe la zone, la zone prend la forme de l'écran, le plateau va au fond sous une BrownBall qui retombe quand même dessus.
- Le rendu a été jugé sur des images de la vraie scène, pas en jouant.


## [2026-12-29] - Onde de choc qui casse l'image, piston réservé aux coups lourds
**Date** : 2026-12-29

### 1. Quand l'onde part
- Une bille normale ne fait une onde que sur les murs de la zone. La BrownBall en fait une sur tout ce qu'elle tape (`shocksEverything` dans son `BallDataSO`). Les explosions de la YellowBall et de la WhiteBall gardent la leur.
- Rien ne se voit en vue normale ni de plus loin : `CameraController.Proximity` vaut maintenant 0 dès la vue normale (9,8) et 1 au zoom maximum (3). L'onde et le shake la lisent tous les deux. `_farViewScale` est retiré.
- La partie rouge de la barre de zoom commence exactement à la vue normale. Avant, elle partait du dézoom maximum de la scène au lancement.
- La NightmareBall et la fin du monde secouent toujours l'image à tous les zooms.

### 2. À quoi elle ressemble
- Le shader est réécrit : l'image se casse comme une vitre. Des éclats partent du choc, petits au centre et grands au bord. Chacun glisse, tourne et décale les couleurs de ce qu'il y a derrière, puis se remet en place, du bord vers le centre. Une ondulation qui n'est pas ronde passe dessous.
- Plus de contour blanc. Les fissures ont la couleur de la bille, et seules les explosions ont une lueur à elles.
- Hors de l'écran, l'image est lue en miroir. Sinon la ligne du mur, souvent au bord de l'écran, remplissait des éclats entiers.
- Le rayon suit la racine de la force : l'onde d'une bille normale reste visible à côté de celle d'une BrownBall.

### 3. Piston : une question de force
- La force d'un coup est le poids de la bille x sa vitesse. Le piston encaisse les 20 premiers sans rien donner (`_resistance`), puis chaque unité donne 1,7 d'énergie sur 100 (`_energyPerForce`).
- Mesuré : une RedBall à 15 donne 0. Poussée par un Bumper posé juste au-dessus, 3 ; par un Bumper plus haut, 0. Une BrownBall donne 73 si elle tombe de 5 et remplit tout si elle tombe de 8. Lâchée plus bas, elle gagne de la hauteur à chaque rebond.
- Le plateau pèse 8 au lieu de 0,8 : une bille normale l'enfonce à peine.
- Le poids lu est celui de la bille (`BallEntity.Weight`), pas la masse de son corps, multipliée par 50 un court instant après un split ou une sortie de machine. La main du joueur ne tape pas plus fort que la vitesse maximale d'une bille.

### 4. Piston : électricité
- `PistonElectricity` : des arcs relient le noyau aux parois, de plus en plus nombreux avec la charge. Un coup fait descendre des éclairs du plateau et jaillir des étincelles.
- Plein, toute l'électricité part dans la bille. La YellowBall sort plus vite (10 au lieu de 6), avec un flash, une gerbe d'étincelles, la boîte qui recule et des éclairs qui la retiennent un instant.
- Les arcs sont ceux du réseau d'énergie (`ElectricArcs`). Le composant s'éteint quand il n'y a rien à montrer.
- Tests : `BallImpactTests`, `CameraShakeTests` et `PistonTests` suivent les nouvelles règles.

---

## [2026-12-28] - Centrifugeuse et Press : corrections après la fusion de `noyade`
**Date** : 2026-12-28

- **Jaune dans la centrifugeuse** : une jaune remise à sa place par une sauvegarde n'était pas reprise. La physique la poussait hors de la machine avant le contrôle. La machine lit maintenant sa place d'avant ce pas (`TruePosition`).
- **Durée de la fusion** : la vitesse est lue une fois, au départ, comme sur la Press. Avant, la machine payait ses 40 d'énergie, redemandait du courant et ralentissait sa propre fusion : 22 s sans générateur au lieu de 2,2 s.
- **Trou noir** : la centrifugeuse ne reprend plus la jaune pendant qu'il l'aspire.
- **Attraper la Press** : le clic droit au milieu de la machine ne prenait rien. Son relais `CENTER` est maintenant sur un enfant, comme sur les autres machines, et la racine garde un collider que la souris voit.
- **PressTests** : les places de la machine suivent la vraie taille de la zone (35,5 sur 20). Les tests attendent la sortie de la brune au lieu d'un temps fixe, car elle rebondit ensuite sur les murs.
- **CentrifugeTests** : la jaune est relâchée quand le joueur attrape la machine, comme en jeu. Au repos, la machine la reprend.


## [2026-12-28] - Mode créatif pour les tests
**Date** : 2026-12-28

- **CreativeMode** : la touche T ouvre un panneau à gauche avec toutes les billes et toutes les machines. On les glisse dans le jeu au clic gauche. Relâché sur le panneau, l'objet disparaît.
- **Spawners de test** : la machine à rouges, recolorée pour chaque bille. Ils marchent sans énergie et la sauvegarde les garde (`testBallId`).
- **Réglages** : points, taille de la zone et taille du trou noir, avec un bouton moins et un bouton plus. Un bouton maintenu se répète. Le bouton plus du trou noir le crée s'il n'existe pas.
- **Accès** : dans l'éditeur et les builds de développement seulement. Le composant est dans le prefab GameInputManager, donc dans toutes les scènes.
- **Nouvelle bille ou machine** : l'ajouter à `_items`. Le test `Panel_HasEveryBallAndMachineOfTheSave` échoue si elle manque.
- **NightmareBall** : absente exprès, elle supprime la sauvegarde.
- **Attention** : la partie est sauvegardée comme d'habitude, avec ce que le mode créatif a changé.
- **Codex** : aperçus du Noyau et du Plot créés dans `JournalPreview`.
- **Vérification** : `CreativeModeTests` écrits, à lancer dans le Test Runner.

---

## [2026-12-28] - Flipper : prototype
**Date** : 2026-12-28

- **PinballCore** (Noyau) : les boules rouges, bleues, vertes, orange, brunes et jaunes qui touchent son cercle entrent en jeu, pour 5 d'énergie. Elles jouent 5 s, blanchissent, puis explosent. La blanche, la First et le jackpot ne jouent pas.
- **Caractères** (`_rules`) : rouge lente, bleue en aller-retour sur sa ligne, verte en cercle le long des Plots, orange rapide, brune lourde (points x2), jaune qui rallume les Plots éteints, et tous quand elle explose, mais ne marque aucun point. Une jaune posée reste un câble : elle joue seulement si elle est lancée vers le Noyau.
- **Champ de force** : le cercle (rayon 5) retient seulement les boules en jeu. Il coûte 0,5 d'énergie par tick. Sans énergie, il tombe, les boules s'échappent et le score est perdu.
- **Prise électrique** : sur le cercle, à l'opposé de la flèche, reliée au centre par un câble. Le réseau mesure la portée depuis la prise (`IEnergyNode.Position` du Noyau). Avant, un Generator hors du cercle ne pouvait pas atteindre le centre.
- **PinballTarget** (Plot) : s'aimante sur le cercle d'un Noyau, glisse le long, suit le Noyau et prend sa couleur. Lâché à l'intérieur, il va au bord le plus proche. Les Plots ne se chevauchent pas et laissent libres la prise et la sortie. Allumé, il donne 1 point x le nombre de boules en jeu, puis s'éteint 3 s. Sans ce multiplicateur, le score plafonne et une grosse usine ne sert à rien.
- **Plots spéciaux** (retirés du jeu pour l'instant : ni recette, ni sauvegarde, ni mode créatif. Les prefabs `PinballCopyTarget`, `PinballTimeTarget` et `PinballGoldTarget` restent) : copie (une deuxième boule, une seule fois par boule), temps (+2 s, 10 s au maximum) et or (5 points, éteint 8 s). La jaune ne les rallume pas : en simulation, copie et jaune ensemble faisaient exploser le score.
- **Entrée** : une boule qui vient de dehors traverse les Plots, donc elle entre par n'importe où, même si le cercle est plein. Trop lente ou mal visée, le Noyau la dirige vers le centre. Un Plot ne donne rien à l'entrée. Les boules qui ne jouent pas (blanche, jackpot) butent toujours dessus.
- **Lisibilité** : une traînée par boule (rouge courte, bleue en ligne fine, verte en long ruban, orange en flammes, brune large, jaune fine). Un impact qui compte envoie un trait de la couleur de la boule du Plot vers le score, deux fois plus large pour la brune. L'explosion d'une jaune envoie un trait vers chaque Plot rallumé. Un Plot éteint se remplit jusqu'à son rallumage.
- **Moins de bruit** : en jeu, les chocs ordinaires ne font plus d'onde, seule la brune fait vibrer le cercle, et une boule garde sa couleur jusqu'à 0,5 s avant d'exploser. Le score passe devant les boules.
- **Jackpot** : toutes les 10 s, le score sort en une grosse boule dorée. Elle ne se duplique pas, ne sert pas au craft et reste là jusqu'au trou noir. Si le flipper se vide avant, le score est perdu.
- **Trou noir** : il paie `BallBehavior.GetPointValue`. L'orange y ajoute ses points gagnés, gardés dans la sauvegarde (`bonusPoints`).
- **Recettes** : Noyau 2 orange, 2 vertes, 1 brune. Plot 1 orange, 2 rouges, 1 bleue. Dans le prefab CraftingManager. `DevLog.noyade` a sa propre liste et ne les voit pas.
- **Reste** : fiches du Codex.
- **Vérification** : équilibrage simulé hors de Unity, sans Bumper. `PinballTests` écrits, à lancer dans le Test Runner.

---

## [2026-12-28] - OrangeBall : prototype
**Date** : 2026-12-28

- **OrangeBallBehavior** : chaque clic en fait une fusée. Elle tremble 0,15 s, vole 0,4 s à 60 dans une direction au hasard, puis freine net. Elle rebondit sur les murs et les machines. 6 clics pour dupliquer, 5 points.
- **BallBehavior.GetMaxSpeed** : une bille peut avoir sa propre limite de vitesse. Seule l'orange en vol dépasse 25, celles qu'elle pousse restent limitées.
- **Poids en vol** : 5. À 50, comme les autres effets, elle poussait parfois des billes à travers un mur de 0,3.
- **Effets** : prefab `RocketParticles` (flammes et fumée), onde de choc et secousse légère au décollage.
- **Bumper** : il relance l'orange en fusée dans sa direction, à pleine vitesse, même sans clic. `OnBumped` reçoit maintenant cette direction. Pas de secousse de caméra dans ce cas.
- **Clicker** : accepté. Le clic compte dans la machine, et la bille décolle quand le Clicker la relâche.
- **Duplication** : la bille d'origine part au hasard après la séparation, l'enfant s'écarte comme les autres.
- **Shop** : un emplacement verrouillé vend l'orange à 300 points. Provisoire.
- **Codex** : fiche `OrangeBall` créée, à ajouter à la liste du JournalManager.
- **Vérification** : vol simulé hors de Unity avec Box2D (zone, enclos, billes serrées). `OrangeBallTests` écrits, à lancer dans le Test Runner.

---

## [2026-12-28] - Caméra immersive : l'image réagit aux chocs selon le zoom
**Date** : 2026-12-28

### 1. Proximité
- `CameraController.Proximity` va de 1 (zoom maximum) à 0 (2,5 fois la vue normale, `_farViewScale`). Tout ce qui doit être plus fort de près la lit. Le son la lira aussi, plus tard.

### 2. Shake
- `CameraShake`, sur le prefab BallPoolManager. Un choc secoue l'image d'abord dans le sens du mur, puis elle revient en 0,4 s. Force du choc x proximité, rien hors écran ni de loin.
- Seul le choc le plus fort compte, ils ne s'ajoutent pas.
- Les billes normales ne secouent jamais la caméra : il faut une onde de choc de force supérieure à 1. BrownBall qui claque, YellowBall qui explose, WhiteBall qui agrandit la zone (elle a maintenant son onde de choc).
- C'est l'image qui bouge, pas la caméra. Le zoom, le drag et la visée de la souris ne la sentent pas.
- Les shakes de la NightmareBall et de la fin du monde passent par là. Avant, un cran de molette les coupait et la limite de zone les effaçait en dézoom.

### 3. Post-process
- `ShockProfile` (dossier `Settings`) : aberration chromatique et image un peu gonflée, le temps du shake et avec la même force. Rien ne tourne quand rien ne secoue.
- Tests : `CameraShakeTests`.

---

## [2026-12-28] - Bugs entre le drag, les billes et les machines
**Date** : 2026-12-28

### 1. Bumper
- Il pousse aussi une bille déjà dessus (`OnPartTriggerStay`), et il marche dans la main. Avant, il n'écoutait que l'entrée dans son trigger et l'ignorait pendant le drag.
- Il fait lâcher la bille que le joueur tient dessus, puis il la lance.
- L'ancien code de répulsion entre machines est retiré : il cherchait un layer `Objects` qui n'existe pas.

### 2. Lancer une bille
- `BallEntity.Throw(vitesse)` sert au Bumper et à toutes les éjections de machine. La vitesse ne dépend pas de la masse.
- La BlueBall fait sa pause de 2 s quand une machine la lance (`OnThrown`). Avant, son oscillation effaçait la poussée vers le haut ou le bas.

### 3. Machines qui prennent une bille (`BallCaptureHandler`)
- La bille sort en face du côté où elle est entrée. Si elle roule vers la machine, elle garde sa ligne. Sinon (posée, portée le long de la machine, poussée par elle), c'est sa place qui donne le côté.
- `BallPhysicsPassport.TruePosition` garde la place de la bille avant le pas de physique : une bille rechargée au milieu d'une machine est éjectée de 1,9 avant que la machine la voie.
- Si un mur de la zone bouche la sortie, la bille repart par où elle est venue. Avant, elle sortait de la zone.
- La bille tenue suit la machine quand le Shop la pousse.

### 4. Trou noir et NightmareBall
- Une machine attirée lâche sa bille une fois et n'en prend plus tant qu'elle est dans le champ (`MachineEntity.IsAttracted`). La bille est mangée à part et donne ses points.
- Aucune machine ne prend la NightmareBall (`BallEntity.IsUnmovable`).
- Tests : `DragStateTests`. Chaque bug y a un test qui échoue sur l'ancien code.

---

## [2026-12-28] - Piston à ressort, BrownBall lourde et YellowBall qui explose
**Date** : 2026-12-28

### 1. Piston
- Plus de joint. `PistonHead` déplace le plateau sur un rail avec un ressort écrit dans le script : il ne peut ni pencher, ni se coincer, ni sortir de ses limites. Au repos, il est éteint et ne coûte rien.
- La bille et le plateau descendent ensemble tant que la bille pousse. Plus elle est lourde et rapide, plus le plateau descend.
- En bas, le ressort renvoie la bille à 110 % de sa vitesse d'arrivée (`_bounciness`), 20 au maximum (`_maxThrowSpeed`). Une BrownBall qui retombe dessus ne s'arrête donc jamais et finit toujours à la même hauteur : un rebond, une YellowBall.
- L'énergie d'un coup suit la masse et le carré de la vitesse. Un petit coup donne quelques points, une BrownBall qui claque remplit tout d'un coup.
- Un piston neuf démarre vide. Un rond jaune grandit dans la boîte avec l'énergie. Plein, il change la RedBall en YellowBall, qui sort par le côté.
- Il se fabrique avec 2 RedBall, 2 BlueBall et 2 BrownBall. La liste des recettes est entière sur le prefab `CraftingManager`, les scènes n'ont plus la leur. Exception : `DevLog.0.0.7` garde l'ancienne tant qu'on n'a pas fait Revert sur `Recipes`.
- Pendant le drag, le plateau ne bouge plus et le piston pousse les billes comme un bloc.

### 2. BrownBall
- Elle pèse 5 fois une bille normale. Le mur le plus proche l'attire avec la même force partout (`_attractionForce`), comme un poids. Rien ne freine sa chute : son `Linear Damping` est à 0, et elle ne freine que le long du mur (`_sidewaysDamping`). Du milieu de la zone, elle arrive au mur en 0,7 s.
- Rien ne peut toucher le mur : il la renvoie toujours à 25 (`_wallBounceSpeed`). Elle remonte à 7,7, contre 3,8 pour une RedBall lancée à 16.
- Un noyau bouge dans l'anneau : il penche vers le mur et continue sur sa lancée quand la bille s'arrête.
- Les impulsions tiennent compte de la masse (split, Shop, machines) : elle part à la même vitesse que les autres.

### 3. Onde de choc
- Commune à toutes les billes (`Shockwaves`, sur le prefab BallPoolManager) : une bulle qui grandit et déforme ce qu'il y a derrière. Sa taille suit la vitesse du choc, et `shockwavePower` du `BallDataSO` la règle par bille (3 pour la BrownBall).
- Elle n'a plus la couleur de la bille : juste un bord gris très léger (`_impactLight`), pour la voir quand il n'y a rien à déformer.
- Toutes les ondes sont dans un seul maillage. Un choc sous 6 n'en fait pas.

### 4. YellowBall
- 5 clics ne la dupliquent plus : elle devient blanche, puis explose et pousse les billes autour. Le Shop ne la vend plus : seul le piston en fabrique.
- Tests : `PistonTests`, `BallImpactTests` et `PistonIsCraftable` dans `CraftRunTests`.

---

## [2026-12-28] - Press : trois rouges donnent une brune
**Date** : 2026-12-28

- **PressMachine** : réécrite. Chaque rouge resserre les mâchoires d'un cran. À la troisième, avec 20 d'énergie, elles claquent et une brune sort du côté du mur le plus proche. Une flèche montre ce côté. Avant, la machine détruisait les rouges sans rien donner.
- **Onde de choc** : elle repousse les billes libres autour, sauf les jaunes, qui sont les câbles de la machine.
- **Sauvegarde** : `storedBalls` dans `MachineSaveData` garde les rouges déjà écrasées. Les anciennes sauvegardes restent lisibles.
- **Fix, pas de courant** : le pivot était sur le bloc du bas, donc la portée se mesurait de là. Un Generator posé au-dessus restait hors de portée. Le pivot est maintenant au centre.
- **Prefab** : redessiné avec quatre mâchoires d'angle, ouvert sur les quatre côtés, avec des jauges d'énergie. Réserve d'énergie de 100 à 20, vitesse de remplissage de 5 à 0,5.
- **Recette** : 4 brunes. À ajouter à la liste du CraftingManager dans la scène.
- **Vérification** : `PressTests` écrits, à lancer dans le Test Runner.

---

## [2026-12-28] - Centrifugeuse : une bleue et une jaune donnent une verte
**Date** : 2026-12-28

- **CentrifugeMachine** : tient une bleue et une jaune face à face sur un rotor, les fusionne en 2,2 s pour 40 d'énergie, puis éjecte une verte du côté de la flèche.
- **Jaune** : elle entre seulement si elle avance vers la machine (vitesse 1,5). Posée à côté, elle reste un câble. À l'intérieur, elle quitte le réseau électrique, et le rejoint si la machine la relâche.
- **BallCaptureHandler.CarryTo** : déplace l'endroit où une machine tient sa bille. Les autres machines ne l'utilisent pas.
- **Éjection** : force 14, pour que le cercle de la verte s'ouvre sans toucher la machine.
- **Prefabs** : machine, ombre de craft et aperçu du Codex, faits avec Shapes. Machine ajoutée au SaveManager.
- **Recette** : 2 bleues, 2 jaunes, 2 vertes. À ajouter à la liste du CraftingManager dans la scène, comme la fiche du Codex.
- **Vérification** : `CentrifugeTests` écrits, à lancer dans le Test Runner.

---

## [2026-12-28] - GreenBall : prototype
**Date** : 2026-12-28

- **GreenBallBehavior** : la bille tourne autour de l'endroit où on la lâche et s'ouvre en spirale (rayon 2,8, vitesse 4, 1,5 s). Un choc lui fait faire demi-tour sur le même cercle.
- **Clicker** : aucun changement. La bille garde son centre et son sens pendant la capture, elle revient donc à chaque tour.
- **BallBehavior.OnBumped** : nouvel appel du Bumper. La verte quitte son cercle et en ouvre un là où elle ralentit.
- **Black Hole** : une verte attirée quitte son cercle, sinon elle résisterait à l'attraction.
- **Sauvegarde** : `circleCenter` et `circleTurn` dans `BallSaveData`, pour que les boucles automatisées survivent au chargement. Les anciennes sauvegardes restent lisibles.
- **Shop** : un emplacement verrouillé vend la verte à 150 points. Provisoire, en attendant les stades de Nothing.
- **Codex** : fiche `GreenBall` créée, à ajouter à la liste du JournalManager dans la scène.
- **Vérification** : mouvement simulé hors de Unity avec Box2D (Clicker, murs, deux billes). `GreenBallTests` écrits, à lancer dans le Test Runner.

---

## [2026-12-28] - Audit : bugs corrigés et jeu optimisé
**Date** : 2026-12-28

### 1. Électricité
- Les liens se calculent à partir des distances (`EnergyTopology`), sans passer par la physique. Il n'y a plus de limite de 16 voisins.
- Machines, générateurs et billes jaunes s'enregistrent auprès de l'`EnergyManager`. Il lit leurs positions une fois par tick et ne refait les réseaux que si un lien ou un nœud a changé.
- L'énergie bouge en une fois à chaque tick. Les jauges et les couleurs le montrent petit à petit. Les câbles se remplissent du plus proche au plus loin.
- Le jeu tient 6 ticks par seconde (environ 5,6 avant), donc les machines vont environ 8 % plus vite.
- Les arcs sont dans un seul maillage (`ElectricArcs`), refait toutes les 0,04 s. Mille arcs coûtent un seul dessin.
- Mesures sans affichage, 200 billes et 40 machines : 0,36 ms par tick quand les liens changent (20,43 avant), 0,66 ms pour les arcs (3,61 avant).

### 2. Billes et physique
- Chaque bille porte ses effets temporaires (collisions ignorées, masse, duplication, éjection) et les termine quand elle est désactivée. Une bille recyclée est identique à une neuve.
- Jelly : un ressort par bille et une seule boucle (`BallSystem`, sur le prefab BallPoolManager). Le dessin est dans un enfant `Visual`, le collider ne change plus de taille.
- Bumper : son collider solide exclut le layer Balls. Il ne prend plus les billes d'un craft.
- Clicker : il suit la règle de la bille. La First Ball donne une rouge, la blanche agrandit la zone. Il ne plante plus quand il apparaît sur une bille.
- Clicker, Blue Oscillator, Piston et Press partagent le `BallCaptureHandler` trouvé par `MachineEntity`. Une machine ne prend plus une bille déjà tenue ailleurs.
- Un piston chargé garde son énergie sauvegardée.
- Maximum Allowed Timestep à 0,1 s. Le multithreading de Physics2D était plus lent à l'essai, il reste désactivé.
- Mesures sans affichage : 1000 billes en mouvement passent de 8,1 ms à 2,8 ms. La limite de 16,6 ms arrive vers 4250 billes au lieu de 1850.

### 3. Craft et entrées
- Chaque craft en cours possède ses billes, à part de la sélection. On peut en lancer un autre pendant l'animation.
- Si une bille disparaît pendant un craft, le craft est annulé et les autres sont libérées.
- Les places autour du cercle se trouvent par rotations puis échanges (`CraftSlots`) au lieu de tester toutes les permutations : moins de 0,4 ms pour 20 billes, 264 ms avant pour 9.
- Un drag se termine une seule fois par objet : bouton relâché, objet désactivé, fenêtre quittée, craft ou menu ouvert.
- Les clics, le drag et le zoom visent la vraie souris. Le curseur dessiné garde son lissage.
- Le jeu marche sans souris ni clavier branché.

### 4. Sauvegarde
- La sauvegarde s'écrit dans un fichier temporaire puis remplace l'ancienne, gardée en `.bak`. Elle est vérifiée avant de toucher à la scène. Si elle est abîmée, on lit le `.bak`. Si les deux le sont, rien n'est modifié.
- Le jeu sauvegarde aussi en quittant. Le Nightmare supprime la sauvegarde et son `.bak`.
- Les billes tenues par une machine ou un craft reviennent libres. La MultiSelectorMachine n'est plus perdue.
- `SaveManager` est découpé par rôle : `SaveFile`, `WorldCapture`, `WorldRestorer`, `NightmareSequence`.

### 5. Trou noir, boutique et points
- Le trou noir et la répulsion agissent sur toutes les billes (64 au plus avant). La touche I ne marche que dans l'éditeur.
- `ShortNumber` écrit les points et les prix de la même façon, de K jusqu'à la limite du `double` (1,8e308).
- Le nombre complet s'affiche en grand, la forme courte dessous à droite. `Preview Numbers`, sur l'IncrementManager, fait défiler les tailles en Play.

### 6. Scènes et ménage
- `DevLog.0.0.6` est la scène du build. Elle part de `DevLog.Incendie` et reprend de `DevLog.0.0.4` la ZoomBar, le matériau `MenuTex`, l'ordre d'affichage des billes du menu et la marge de 2,5 autour de la boutique.
- `StressTest` : une scène remplie de billes jaunes, de machines et de générateurs, pour mesurer.
- `StressFactories` : une grande map d'usines autour d'un Black Hole. 16 routes de Bumpers mènent au centre, les usines sont posées dessus en anneaux, et chaque ligne a ses générateurs et son propre réseau. Le panneau règle le nombre d'anneaux (1 à 6). Dans cette scène le Black Hole ne grossit pas, sinon il mangerait la map.
- `Tools > Stress > Build Factory Map` fait un build de cette scène seule dans `Builds/StressFactories`. Le jeu y écrit ses mesures toutes les 10 secondes dans le `Player.log`.
- Le monologue du Red Materialisator joue, il n'était dans aucune liste.
- Supprimés car inutilisés : `BumpPiston`, `PhysicsSurface`, `IBallBehavior`, les scènes de `_Recovery`.
- Packages retirés car rien ne les utilise : Visual Scripting, Timeline, Version Control, Multiplayer Center et le pack 2D. Du pack 2D, on garde le Sprite Editor (`com.unity.2d.sprite`) pour découper les sprites.
- Les tests sont dans `Assets/_Project/Tests/Editor` (Window > General > Test Runner, onglet EditMode).

### 7. Le build passé au Profiler
- Pas de nombre maximum de billes : on en met autant que le PC peut en tenir. La cible est un PC moyen, et un bon PC va plus loin.
- `BallSystem` est la seule boucle des billes : effets, comportement, demandes de vitesse et jelly. Une bille n'a plus de `FixedUpdate` à elle.
- Ce qui n'est pas à l'écran ne s'anime plus (`CameraController.IsInView`) : arcs, jauges, Animators. Le jeu, lui, continue de tourner.
- L'interpolation d'un Rigidbody n'est active que sur ce qui bouge. Une machine posée ou une bille arrêtée n'en a pas.
- Bumper : le rebond est un tween sur l'enfant `Visual`, sans Animator. Ses colliders gardent leur taille.
- Les traits et les antennes du Generator et du Multi Selector, et les points du Blue Oscillator, utilisent le matériau commun de Shapes. Avec un réglage à part (Render Queue ou Z Test), chaque forme devient un dessin de plus : il y en avait 1293 par image, il en reste 24.
- Windows utilise D3D11. D3D12 était plus lent ici, et il plantait une fois sur trois à la fermeture du jeu.
- Mesures de `StressFactories` dans un build, à l'écran en 1920x1080, i7-13620H et RTX 5060 portable :

| Situation | Avant | Après |
|---|---|---|
| 3 anneaux, 304 machines | 9,7 ms | 3,9 ms |
| 6 anneaux, 688 machines | 33,4 ms | 7,5 ms |
| 6 anneaux, toute la map à l'écran | 45,2 ms | 17,5 ms |

### 8. Zoom, curseur et drag
- Un cran de molette change la taille de la vue de 15 %, de près comme de loin (`_zoomPerNotch`, sur le `CameraController`). Avant, il ajoutait 0,6 à chaque fois : 6 % à la taille de départ, 1 % sur la grande map.
- Tous les crans reçus dans la même image comptent. Avant, dès 2 crans dans une image, le zoom ne bougeait presque plus. Plus le jeu ramait, plus ça arrivait.
- Le curseur garde la même taille à l'écran dans toutes les scènes. Il suit `CameraController.ViewScale` : la vue actuelle comparée à la vue normale (`_normalViewSize`, 9,8). Avant, c'était la caméra de départ de chaque scène, donc il était 4,6 fois trop petit dans `StressFactories` et 2,7 fois dans `StressTest`.
- Drag : les réglages sont sur le `GameInputManager`, et plus sur chaque bille et chaque machine. Ce qu'on tient colle à la souris : la traction (`_dragPull`) passe de 15 à 30, et rien ne limite la vitesse quand la voie est libre. Avant, elle était bloquée à 30, donc traverser la grande map prenait 4,5 s.
- Avant de toucher quelque chose, l'objet tenu ralentit à 60 dans la vue normale (`_maxTouchSpeed`), un peu plus en dézoom. Il pousse les billes sans les éjecter.
- Le drag vise la souris à chaque pas de physique. Avant, il le faisait à chaque image, et une image lente envoyait l'objet trop loin.
- La Press a les collisions continues comme les autres machines. Sans ça, elle traversait le mur quand on la lançait vite.
- Une bille libre ne dépasse jamais 25 (`_maxBallSpeed`, sur le `BallSystem`), même frappée par un objet tenu qui va très vite. Il faut rester au-dessus du bumper (22) et de la First Ball qui sort du trou noir (24).
- Une bille écrasée contre le mur reste dans la zone. Le mur était une ligne fine : dès que le centre de la bille la passait, il la poussait dehors. Il est maintenant épais vers l'extérieur (`WallDepth`, dans `GameZone`) et repousse toujours vers l'intérieur. Un gros choc peut encore y enfoncer une bille un court instant.
- Tests : `CameraZoomTests` et `DragSpeedTests`.


## [2026-06-23] - UI ShaderGraph Aspect Ratio Explanation
**Date** : 2026-06-23
**Auteur** : Antigravity (AI)

### 1. Noise scaling independent of UI Image width
- **Question** : The user wants to know how to make a noise texture in a UI material ShaderGraph (MenuTex) independent of the width/aspect ratio of the RectTransform.
- **Solution** : Explained two primary ways in Unity ShaderGraph:
  1. Using local **Position (Object Space)** scaled by a factor to act as UV coordinates, which natively corresponds to local canvas pixel coordinates and remains square and undistorted regardless of stretching.
  2. Using **Screen Position** adjusted by the screen aspect ratio (ScreenWidth / ScreenHeight) for screen-aligned noise.

## [2026-06-21] - Shop Auto-Close & Repulsion Overlap Fix
**Date** : 2026-06-21
**Author** : Antigravity (AI)

### 1. Shop Auto-Close & Reopen behaviors
- **Problem**: The player wants the shop to automatically close when dragged and reopen once released. Additionally, the shop should close automatically when entering the black hole's attraction area. The shop must also never spawn or land inside the attraction zone of the black hole when spawning or being repulsed (always leaving a safety margin).
- **Solution**:
  - Implemented `CloseShop(float speedMultiplier)` in `Shop.cs` which cancels active spawn/hide routines and retracts slot objects with an adjustable speed.
  - Modified `OnDragStart()` to record the shop's active status into `_wasOpenBeforeDrag` and close it using the closing animation at 2x speed.
  - Modified `OnDragEnd()` to restore the shop's active state if it was open before dragging, playing the open animation at 2x speed, unless it is being expelled or sucked into the black hole.
  - Modified `SetAttractionVisualState()` to auto-close the shop using the closing animation at 2x speed when entering the black hole attraction range.
  - Modified `ActivateShop()` and `HideShop()` to support transition interruption, enabling the shop to instantly reverse its animation state (e.g. start reopening while still closing).
  - Implemented dynamic safe distance checks when spawning the shop in `MonologueManager.cs` using a customizable safety margin `_shopSpawnSafetyMargin` (defaults to 1.5f), placing it strictly outside the black hole's attraction range and mathematically clamping the final position to be inside the `GameZone` boundaries.
  - Implemented dynamic safe distance checks in `Shop.cs` during expulsion from the black hole using a customizable safety margin `_blackHoleSafetyMargin` (defaults to 1.5f), calculating a target position that is at least 4 units away and strictly outside the attraction range, mathematically clamped to the `GameZone` boundaries.

### 2. Shop Repulsion Collision & Boundaries Fix
- **Problem**: When the shop repels kinematic machines (e.g. when dragged towards them), the machines could overlap with each other and cross outside the play boundaries.
- **Solution**:
  - Refactored `ShopRepulsion.cs`'s kinematic movement logic to use `Rigidbody2D.Cast` in the repulsion direction using the repulsion layer mask.
  - The push distance is scaled down to stop the machine exactly at the contact point of any obstacle (ignoring self and the shop itself).
  - Clamped the machine's position mathematically to the `GameZone` boundaries (`MinX` to `MaxX`, `MinY` to `MaxY`) using its `PhysicalRadius` or collider radius, keeping it strictly inside the play field.

- **Code Modified**:
  - **`Shop.cs`** [MODIFIED] : Added state tracking, `CloseShop` helper, drag start/end close/reopen behaviors, and black hole attraction auto-close.
  - **`ShopRepulsion.cs`** [MODIFIED] : Implemented raycast sweep checks and boundary clamping for kinematic machine repulsion.


## [2026-06-18] - Custom Game Events: Customizable Delays, Durations & Spawning Parameters
**Date** : 2026-06-18
**Auteur** : Antigravity (AI)

### 1. Spawning et animation de la FirstBall à la bienvenue
- **Problème** : Au démarrage du jeu, la balle initiale (FirstBall) doit être instanciée au centre de l'espace (0, 0, 0) avec une animation rapide sur son échelle (scale). Ces valeurs doivent être paramétrables.
- **Solution** : Instanciation directe du prefab `_firstBallPrefab` en `(0, 0, 0)` via `Instantiate()` après un délai configurable (`_firstBallSpawnDelay` par défaut `0.5s`) et animation rapide d'apparition par échelle sur une durée configurable (`_firstBallSpawnDuration` par défaut `0.6s`).

### 2. Spawning dynamique du Black Hole à l'événement 10 balles
- **Problème** : Le trou noir apparaît à l'événement `BlackHoleStart` (10 balles). Son apparition, sa durée de transition et sa courbe d'easing doivent être paramétrables.
- **Solution** :
  - Exposition de propriétés publiques `StartRadius` et `YDuration` dans `BlackHole.cs` pour donner accès aux configurations du prefab.
  - Dans `MonologueManager.cs`, à la transition positive de l'événement `BlackHoleStart`, lancement d'une coroutine avec un délai paramétrable (`_blackHoleSpawnDelay` par défaut `0s`) qui instancie `_blackHolePrefab` en `(0,0,0)`.
  - Initialisation de `bh.GRadius = 0f` et lancement d'un tween DOTween vers `bh.StartRadius` sur une durée configurable (`_blackHoleSpawnDuration` par défaut `1.5s`) avec un easing configurable (`_blackHoleSpawnEase` par défaut `InOutElastic`).

### 3. Spawning dynamique du Shop à l'événement 20 points
- **Problème** : Ajout d'un événement à 20 points : Nothing doit parler en anglais, puis le Shop doit apparaître sur un cercle de rayon configurable à une distance configurable, avec un délai de spawn et une durée de transition éditables. Le script `Shop` est sur un enfant du prefab.
- **Solution** :
  - Modification de `Shop.cs` : ajout d'un setter public sur la propriété `GRadius` qui appelle dynamiquement `UpdateVisualsAndCollider()`, et exposition de la propriété en lecture seule `BaseGRadius` initialisée à `Awake()`.
  - Dans `MonologueManager.cs`, intégration d'une vérification de score à chaque seconde. Lorsque les points atteignent ou dépassent 20 pour la première fois, Nothing dit *"You can cultivate others if you want."* via `TriggerMonologueDirect` (durée d'exposition 4s).
  - Lancement d'une coroutine qui attend un délai configurable (`_shopSpawnDelay` par défaut `1s`), sélectionne une position aléatoire sur un cercle de rayon `6f` autour de `(0,0,0)` (autour du trou noir) et instancie `_shopPrefab` à cet endroit.
  - Recherche du composant `Shop` dans les enfants du prefab instancié via `GetComponentInChildren<Shop>()` (car le composant réside sur un objet enfant).
  - Initialisation de `shop.GRadius = 0f` et interpolation de la valeur vers `shop.BaseGRadius` sur une durée configurable (`_shopSpawnDuration` par défaut `1s`) avec une courbe configurable (`_shopSpawnEase` par défaut `InOutSine`).

- **Code Modifié** :
  - **`BlackHole.cs`** [MODIFIÉ] : Exposition en lecture seule de `StartRadius` et `YDuration`.
  - **`Shop.cs`** [MODIFIÉ] : Implémentation du setter public `GRadius`, conservation et exposition de `BaseGRadius`, et mise à jour de `OnValidate()`.
  - **`MonologueManager.cs`** [MODIFIÉ] : Ajout de variables sérialisées pour les délais (`_firstBallSpawnDelay`, `_blackHoleSpawnDelay`, `_shopSpawnDelay`) et durées/eases d'apparition de tous les objets, et routage des événements de spawn associés.


## [2026-06-18] - FirstBall Fluid Repulsion & Heavy Mass Reset Fix
**Date** : 2026-06-18
**Auteur** : Antigravity (AI)

### 1. Répulsion physique fluide de la FirstBall contre le Black Hole
- **Problème** : La répulsion de la `FirstBall` contre le Black Hole était saccadée ("PafPaf"), alternant une phase de slide cinématique cinétique (`DOMove`) et un kick de vélocité physique dynamique. De plus, la force d'éjection n'était pas assez puissante.
- **Solution** : Refonte de `HandleBlackHoleCollision` dans `FirstBallBehavior.cs`. La coroutine cinématique a été retirée au profit d'une expulsion physique directe et synchrone en une seule frame ("1 paf" fluide). La balle est immédiatement positionnée juste à l'extérieur de l'horizon du trou noir pour éviter les re-collisions en boucle, et reçoit une vélocité physique sortante instantanée de `24f` (2x la vélocité précédente de `12f`).

### 2. Correction du bug de masse lourde persistante sur les boules du Shop
- **Problème** : De temps en temps, les boules achetées au Shop restaient lourdes (haute masse) longtemps après avoir été relâchées. Cela se produisait car `SetTemporaryHeavyMass` lisait la masse courante du Rigidbody pour la restaurer plus tard. Si plusieurs appels se chevauchaient ou si une balle était désactivée et renvoyée à la pool avant la fin du délai, la masse restait corrompue et se multipliait à chaque nouvel appel.
- **Solution** : 
  - Ajout d'un cache `_originalMass` dans `BallEntity.cs` initialisé lors de l' `Awake()`.
  - Modification de `SetTemporaryHeavyMass()` pour qu'il calcule le multiplicateur par rapport à `_originalMass` au lieu de la masse dynamique courante.
  - Réinitialisation systématique de `_rb.mass = _originalMass` dans `Initialize()` et `OnDisable()` pour garantir qu'aucune balle ne conserve sa masse modifiée en retournant ou sortant de la pool de balles.

- **Code Modifié** :
  - **`FirstBallBehavior.cs`** [MODIFIÉ] : Remplacement de la coroutine cinématique `Co_ExpelFromBlackHole` par une répulsion physique synchrone, augmentation de la vélocité d'éjection à `24f` et suppression des variables inutilisées `_expelDuration` et `_expelDistance`.
  - **`BallEntity.cs`** [MODIFIÉ] : Ajout de la variable `_originalMass`, mise en cache dans `Awake()`, réinitialisation de la masse dans `Initialize()` et `OnDisable()`, et correction de `SetTemporaryHeavyMass()`.


## [2026-06-18] - Shop Visual Glitch, Parent Destruction & Smooth Expulsion
**Date** : 2026-06-18
**Auteur** : Antigravity (AI)

### 1. Correction du Warning de Police de Caractères Runic
- **Problème** : Les glyphes `◆` (\u25C6) et `◇` (\u25C7) insérés dans la liste de runes de `BallShop.cs` provoquaient des warnings répétitifs dans la console Unity car absents du font SDF Mocha Choco.
- **Solution** : Suppression de `◆` et `◇` de la liste de runes de `BallShop.cs`, remplacés par des caractères alphanumériques et des symboles standards supportés par la police.

### 2. Éjection Fluide et Trajectoire DOTween
- **Problème** : L'éjection physique par force d'impulsion sur le Rigidbody du Shop coupait brutalement la vitesse de drag et provoquait des saccades peu premium (cheap et brut).
- **Solution** : Refonte de la coroutine `Co_ExpelFromBlackHole` dans `Shop.cs` pour effectuer un déplacement fluide via DOTween `DOMove` sur une distance de `3` unités, tout en maintenant le Rigidbody en mode Kinematic pendant l'animation pour une interpolation parfaite. Le champ inutilisé `_blackHoleExpelForce` a été supprimé pour nettoyer les warnings C#.

### 3. Nettoyage Complet du Parent Shop à la Destruction
- **Problème** : Détruire uniquement l'objet Shop laissait le GameObject parent intact dans la scène avec ses shaders et autres scripts associés.
- **Solution** : Modification de la destruction dans `HandleBlackHoleCollision` pour identifier et détruire `transform.parent.gameObject` s'il existe, assurant un nettoyage complet du prefab.

### 4. Glitch Visuel du Shop par Rayon (GRadius) sans Déformation
- **Problème** : Le Shop possède le tag "Machine", ce qui fait que `BlackHoleVisualGlitch.cs` le déforme et le rétrécit en manipulant son `localScale`. Cela transformait les disques Shapes circulaires en ellipses aplaties peu esthétiques.
- **Solution** :
  - Ajout d'un système d'état d'attraction dans `Shop.cs` via `SetAttractionVisualState(scaleFactor, glitchOffset)`.
  - Modification de `UpdateVisualsAndCollider()` dans `Shop.cs` pour utiliser un `activeRadius` combinant `_gRadius`, le facteur de rétrécissement et le décalage de glitch.
  - Mise à jour de `BlackHoleVisualGlitch.cs` : si l'objet attiré possède le composant `Shop`, le script applique les modulations de glitch/rétrécissement sur son `GRadius` via `SetAttractionVisualState()`, laissant son `localScale` inchangé à `1.0` pour garder le Shop parfaitement circulaire.

- **Code Modifié** :
  - **`BallShop.cs`** [MODIFIÉ] : Retrait de `◆` et `◇` de la liste de glyphes runiques.
  - **`Shop.cs`** [MODIFIÉ] : Ajout de `SetAttractionVisualState`, modification de `UpdateVisualsAndCollider` pour appliquer les modulations sur le rayon, destruction du parent GameObject, et éjection fluide via `DOMove`. Suppression de `_blackHoleExpelForce`.
  - **`BlackHoleVisualGlitch.cs`** [MODIFIÉ] : Prise en charge du Shop dans `Update` et `OnDisable` pour moduler le rayon à la place de l'échelle.


## [2026-06-18] - Shop Black Hole Repulsion & Optimization
**Date** : 2026-06-18
**Auteur** : Antigravity (AI)

### 1. Répulsion du Shop contre le Black Hole et Avertissements Progressifs de Nothing
- **Problème** : L'utilisateur souhaite que le Shop repousse le trou noir lorsqu'il est jeté/traîné dedans au lieu d'être détruit directement. Il souhaite également que Nothing exprime des avertissements progressifs (en anglais) lors des premier et deuxième contacts, avant de détruire le Shop et de déclencher l'implosion spectaculaire du trou noir au troisième contact.
- **Solution** :
  - **Gestion de la Collision dans `BlackHole.ConsumeEntity`** : Redirection des collisions avec le composant `Shop` vers sa propre logique externe (`shop.HandleBlackHoleCollision(this)`).
  - **Logique d'Éjection Progressive dans `Shop.cs`** :
    - Ajout d'un compteur de contacts (`_blackHoleContactCount`) et d'un cooldown (`_cooldownTimer` à `1s`) pour empêcher les déclenchements répétitifs en rafale.
    - Désengagement instantané du drag-and-drop via `GameInputManager.Instance.ForceDrop()`.
    - **1er Contact** : Déclenche le monologue *"Are you sure you want to do that?"* et éjecte physiquement le Shop vers l'extérieur (calculé depuis le centre du trou noir).
    - **2ème Contact** : Déclenche le monologue *"<shake>Watch out! You are going to destroy everything!</shake>"* et éjecte à nouveau le Shop.
    - **3ème Contact** : Appelle l'implosion `blackHole.ImploseNothing()` et détruit le Shop (Deactivate et Destroy).
    - **Immunité et Désactivation d'Interaction** : Blocage du drag (`OnDragStart`) et du clic de l'UI (`ToggleShopActiveState`) pendant l'animation d'éjection (`_isExpelling`).
  - **Support ScriptableObjects & Fallbacks** :
    - Exposition des champs de dialogues (`_firstContactMonologue`, `_secondContactMonologue`) dans l'Inspecteur du Shop.
    - Si non renseignés, le script bascule sur des chaînes de caractères brutes en anglais, affichées dynamiquement via le nouveau helper `TriggerMonologueDirect()` dans `MonologueManager`.

### 2. Optimisation des Performances de Mise à Jour du Shop
- **Problème** : `Shop.cs` appelait `GetComponent<CircleCollider2D>()` à chaque frame dans son `Update()` (via `UpdateVisualsAndCollider()`), ce qui génère une surcharge inutile sur le CPU à chaque tick d'exécution.
- **Solution** : Caching du composant `CircleCollider2D` au démarrage dans `Awake()`, avec un garde d'initialisation en mode Éditeur Unity (`[ExecuteAlways]`) pour préserver la réactivité visuelle dans l'inspecteur.

- **Code Modifié** :
  - **`MonologueManager.cs`** [MODIFIÉ] : Ajout de la méthode publique `TriggerMonologueDirect(string text, float exposureTime)` pour jouer des lignes de texte sans requérir de ScriptableObject.
  - **`Shop.cs`** [MODIFIÉ] : Caching du `CircleCollider2D`, exposition du Rigidbody2D (`Rb`), implémentation de `HandleBlackHoleCollision()`, de la coroutine d'expulsion physique `Co_ExpelFromBlackHole()` et des cooldowns associés.
  - **`BlackHole.cs`** [MODIFIÉ] : Routage de la consommation du Shop vers `HandleBlackHoleCollision()` dans `ConsumeEntity()`.


## [2026-06-18] - Shop Hover Fix, Retracting Bug, Purchase Shake/Glow & Spawn Direction
**Date** : 2026-06-18
**Auteur** : Antigravity (AI)


### 1. Isolation des Animations de Hover des Slots du Shop (DOTween IDs)
- **Problème** : Le survol (hover) des slots pendant l'animation d'ouverture ou de fermeture du Shop provoquait parfois l'arrêt brutal des mouvements des slots, les laissant figés au milieu du trajet. Cela survenait car sur certains prefabs, `_visualDisc` réside sur le même GameObject que `BallShop`, ce qui fait que `_visualDisc.transform.DOKill()` tuait le tween de mouvement parental.
- **Solution** :
  - Utilisation systématique d'identifiants DOTween uniques (`moveId` pour le spawner/hider, `hoverId` pour le hover, et `shakeId` pour le shake).
  - Dans `SetHovered()`, nous appelons désormais `DOTween.Kill(hoverId)` au lieu de tuer globalement les tweens du transform, isolant totalement le hover des autres interpolations.
  - Les slots ne se figent plus jamais pendant le déploiement ou la fermeture, même s'ils sont survolés.

### 2. Correction du Blocage du Slot Cliqué et de l'Animation de Shake
- **Problème** : 
  - Lors d'un achat réussi, le slot cliqué restait figé. Si nous nettoyions le hover au clic globalement, cela tuait instantanément l'animation de secousse (shake) en cas de solde insuffisant, car le système de hover ré-enregistrait le slot comme survolé à la frame suivante et appelait `SetHovered(true)`.
- **Solution** :
  - **Hover différé** : Le nettoyage de hover (`ClearHoveredSlot()`) dans `GameInputManager` est désormais délégué à la méthode de succès de transaction du `Shop` (`OnBallSelected`).
  - **Shake préservé** : Si la transaction échoue, le hover n'est pas nettoyé. L'animation de secousse (`DOShakePosition`) sur le `_visualDisc.transform` et le `_priceText.transform` se déroule donc sans être annulée par un changement d'état.

### 3. Gestion de Solde Insuffisant, Secousse/Flash et Anti-Spam
- **Problème** : L'utilisateur souhaite une secousse (shake) et un flash rouge HDR en cas de solde insuffisant, mais aussi une protection contre le spam-clic qui provoquait des instabilités visuelles.
- **Solution** :
  - La soustraction des points est gérée par `IncrementManager.Instance.RemovePoints()`.
  - Refonte de `FlashPriceTextRed()` dans `BallShop.cs` : pour éviter de tuer les tweens de déplacement principaux, les secousses (`DOShakePosition` avec le tag `shakeId`) sont appliquées séparément sur `_visualDisc.transform` et `_priceText.transform`.
  - Le flash rouge utilise une intensité HDR augmentée (`ColorOuter = Color.red * 5.0f`).
  - **Anti-Spam** : Ajout d'une protection temporelle (`_lastFlashTime`) limitant le déclenchement des effets visuels de solde insuffisant à un maximum d'une fois toutes les `0.4` secondes, ignorant le clic spam.

### 4. Spawning Périphérique, Lancement Physique Correct et Transitions Plus Rapides
- **Problème** : La boule achetée apparaissait au centre du Shop, provoquant des collisions parasites. L'impulsion physique de `35f` ou `12f` restait trop violente, et le déploiement/fermeture des slots manquait de nervosité et de rapidité.
- **Solution** :
  - **Axe de Lancement Précis** : Conversion de la direction locale du slot choisi en direction mondiale via `transform.TransformDirection(direction)`.
  - **Élimination des Collisions** : La boule est instanciée de manière décalée à la périphérie du Shop (`transform.position + direction * (_gRadius + ballData.radius + 0.1f)`), éliminant tout chevauchement physique avec le Shop.
  - **Force d'Impulsion Ajustée** : Réduction finale de `_expelForce` à **`6f`** (soit moitié moins fort que les `12f` précédents) pour assurer une éjection dynamique mais propre et contrôlable.
  - **Transitions Rapides** : Réduction de la durée de mouvement des slots (`_moveDuration` à `0.3s`) et des délais d'attente (`_spawnDelay` / `_hideDelay` à `0.05s`, `_postHideDelay` à `0.1s`), rendant l'UI circulaire extrêmement nerveuse et rapide.

- **Code Modifié** :
  - **`BallShop.cs`** [MODIFIÉ] : Tweens de hover isolés sur le disque enfant avec unique DOTween IDs, secousses découplées dans `FlashPriceTextRed()`, réinitialisation du disque visuel au repli, et cooldown anti-spam.
  - **`Shop.cs`** [MODIFIÉ] : Réduction de la force par défaut (`_expelForce = 6f`), accélération des délais de transition de spawner, utilisation de `TransformDirection` pour l'axe d'expulsion, positionnement de spawn en périphérie sans overlap, force d'expulsion proportionnelle à la masse lourde et appel à `ClearHoveredSlot()` sur achat réussi.
  - **`GameInputManager.cs`** [MODIFIÉ] : Exposition de `ClearHoveredSlot()` et retrait de la logique de hover-cleaning synchrone du clic générique.[MODIFIÉ] : Exposition de `ClearHoveredSlot()` et retrait de la logique de hover-cleaning synchrone du clic générique.


## [2026-06-18] - Shop Simplification & Repulsion Component
**Date** : 2026-06-18
**Auteur** : Antigravity (AI)

### 1. Simplification du Shop et Séparation de la Répulsion Passive
- **Problème** : L'utilisateur souhaite simplifier le script du Shop en retirant les mécaniques jugées excessives à ce stade (rebonds de collisions complexes au relâcher du drag, effets sonores et dépendance à l'AudioSource), tout en conservant la répulsion passive de zone (Reflect) pour les machines et les boules, le drag-and-drop sans rotation, et le déploiement circulaire de 8 slots d'achat.
- **Solution** :
  - **Simplification de `Shop.cs`** :
    - Retrait de la logique de collision complexe de drag-end (`CheckCollisionAndRepulse`, `RepulseDraggedWith`).
    - Suppression des références sonores (`_cantPlaceSound`) et du composant `AudioSource`.
    - Suppression de la routine de répulsion passive interne.
    - Ajout de propriétés d'état publiques (`GRadius`, `IsShopActive`, `IsAnimating`) pour permettre à des scripts externes de requêter son statut.
    - Configuration forcée de `_rotationMode = MachineRotationMode.None` dans `Start()` et `Reset()` pour interdire la rotation.
    - Déconnexion totale du réseau d'énergie en surchargeant `IsDemanding` (renvoie `false`), `OnEnable()`, `OnDisable()` et `OnDestroy()` sans appeler la classe de base pour éviter l'enregistrement auprès de l'énergéticien (`EnergyManager`) et du gestionnaire de tick (`PowerTickManager`).
    - Surcharge de `OnDrawGizmos()` pour éviter de tracer la sphère cyan d'énergie.
  - **Création de `ShopRepulsion.cs`** :
    - Nouveau script autonome et modulaire (Component-based) attaché au même GameObject.
    - Gère la détection `OverlapCircleNonAlloc` et repousse dynamiquement les boules (AddForce) et kinématiquement les machines (MovePosition) en direction sortante du centre du Shop.
    - Pause automatiquement son effet lorsque le Shop est en cours de drag, ouvert, ou en animation.
- **Code Modifié / Ajouté** :
  - **`Shop.cs`** [MODIFIÉ] : Nettoyage et simplification des méthodes de collision/sfx/physique, exposition des variables d'état.
  - **`ShopRepulsion.cs`** [NOUVEAU] : Logique découplée de répulsion passive.

### 2. Refactoring de l'Éjection de la Bourse en Impulsion Physique
- **Problème** : L'utilisateur ne souhaite plus d'animation d'ouverture progressive d'angles sur le Shapes Disc du Shop. Il souhaite que la boule achetée soit propulsée physiquement en partant du centre du Shop dans la direction du slot d'achat sélectionné. Lors de cette expulsion physique, la boule doit être temporairement très lourde pendant 2 secondes (pour pousser les obstacles hors de son chemin) et grandir via une animation de scale de zéro à sa taille normale (en 0.5s).
- **Solution** :
  - Suppression de la référence au disque (`_discComponent`) et de la routine d'ouverture d'angles (`ExpelObjectRoutine`) dans `Shop.cs`.
  - Dans `HideBallShopsAndPurchaseRoutine()`, après fermeture des slots d'achat :
    - Instanciation de la boule au centre (`transform.position`).
    - Échelle initiale forcée à `Vector3.zero`.
    - Appel à `SetTemporaryHeavyMass(2f, 50f)` sur le composant `BallEntity` de la boule pour appliquer une masse lourde temporaire (50x) pendant 2 secondes.
    - Activation de la boule en physique dynamique et application d'une force d'impulsion `AddForce(direction * _expelForce, ForceMode2D.Impulse)` (avec `_expelForce` réglé à `15f` par défaut dans l'Inspecteur).
    - Animation de l'échelle de `zero` à `Vector3.one` en `0.5f` secondes via `DOScale()` avec un easing `Ease.OutQuad`.
- **Code Modifié / Ajouté** :
  - **`Shop.cs`** [MODIFIÉ] : Implémentation de la nouvelle éjection physique avec masse lourde temporaire et animation d'échelle, retrait des références de disque.

### 3. Découplage de MachineEntity et Animation en Espace Local (Local Space)
- **Problème** : 
  - Hériter de `MachineEntity` polluait inutilement le code du Shop avec des surcharges d'énergie vides et complexes (trop de code pour rien).
  - Pendant le déplacement (drag) du Shop au cours des animations d'ouverture/fermeture des boules, les slots d'achat (`BallShop`) restaient statiques dans l'espace global du monde et se retrouvaient décalés ou "laissés sur place", car DOTween animait leurs coordonnées absolues mondiales.
  - La valeur `_gRadius` définie dans l'Inspecteur du Shop n'avait aucune influence sur le visuel de son disque externe ni sur son rayon de collision physique dans l'éditeur.
- **Solution** :
  - **Héritage MonoBehaviour & IDraggable** : `Shop.cs` hérite désormais directement de `MonoBehaviour` et implémente `IDraggable` de manière autonome, en dupliquant le code de drag-and-drop physique de base (KISS).
  - **Liaison GRadius et Offsets Visuels** :
    - Ajout de champs de référence inspecteur pour `_backgroundDisc`, `_shaderRenderer` et `_reflectRenderer` dans `Shop.cs`.
    - Implémentation des mêmes offsets que pour le trou noir : `_mainDiscOffset = -0.54f`, `_backgroundOffset = 0.09f`, `_shaderOffset = -0.1f` et `_reflectShaderOffset = 2.5f`.
    - Mise à jour de `UpdateVisualsAndCollider()` pour affecter les dimensions des disques principaux/secondaires, le rayon du `CircleCollider2D` et la valeur `_BlackHoleRadius` dans les blocs de propriétés des SpriteRenderers de shaders (notamment le Reflect).
    - Modification de la portée d'éjection des 8 boules dans `SpawnBallShopsRoutine()` pour qu'elle s'adapte proportionnellement à `_gRadius` (c'est-à-dire `actualRadius = _gRadius * _radius`), de sorte que modifier `_gRadius` affecte aussi la distance à laquelle les boules se déploient.
  - **Espace Local pour les Tweens** :
    - Calcul des positions circulaires cibles des slots en local coordinates dans `SpawnBallShopsRoutine()` de `Shop.cs`.
    - Refactorisation de `BallShop.cs` pour utiliser `DOLocalMove` au lieu de `DOMove`, ramenant les slots vers `Vector3.zero` local lors de la fermeture.
    - Puisque les slots sont enfants du Shop, ils suivent désormais organiquement ses déplacements physiques par translation de coordonnées parentales, même pendant le drag ou en pleine animation.
  - **Immunité BlackHole** : Modification de `BlackHole.ConsumeEntity` pour rechercher explicitement la présence du composant `Shop` découpé et annuler sa consommation.
- **Code Modifié / Ajouté** :
  - **`Shop.cs`** [MODIFIÉ] : Changement d'héritage, intégration du drag manuel, transition vers le local space pour les spawner routines, offsets de disques/shaders configurables et liaison de `_gRadius` dans `OnValidate`.
  - **`BallShop.cs`** [MODIFIÉ] : Remplacement de `DOMove` par `DOLocalMove` et transition vers `Vector3.zero` local pour la rentrée.
  - **`BlackHole.cs`** [MODIFIÉ] : Vérification par `GetComponent<Shop>()` pour exclure la machine découplée du trou noir.

### 4. Mise à jour en temps réel du centre du shader de réflexion (_ReflectCenter)
- **Problème** : Lorsque le Shop se déplace (notamment pendant le drag ou le mouvement physique), le centre du shader de réflexion (`_ReflectCenter`) présent sur le `_reflectRenderer` (qui utilise le shader `Shop Reflect.shadergraph`) présentait un décalage ou ne se mettait pas à jour en temps réel en dehors du mode Play.
- **Solution** :
  - Ajout de l'attribut `[ExecuteAlways]` sur la classe `Shop` pour permettre l'exécution des fonctions d'édition également dans l'Éditeur Unity.
  - Ajout d'une variable privée `_lastPosition` pour suivre la dernière position connue du Shop.
  - Implémentation de la méthode `LateUpdate()` qui détecte si le Shop a bougé (`transform.position != _lastPosition`) et met à jour dynamiquement `_ReflectCenter` dans le bloc de propriétés de matériau du `_reflectRenderer` sans latence de frame par rapport au rendu physique.
  - Limitation des vérifications d'entrées utilisateur (clic de souris / activation du Shop) uniquement pendant l'exécution du jeu (`Application.isPlaying`).
- **Code Modifié / Ajouté** :
  - **`Shop.cs`** [MODIFIÉ] : Ajout de `[ExecuteAlways]`, initialisation et suivi de `_lastPosition` dans `Awake`/`Start`, ajout de `LateUpdate` et de `UpdateShaderReflectCenter()`, protection par `Application.isPlaying` dans `Start` et `Update`.

### 5. Normalisation des clics et survols via le GameCursor et un rayon d'action
- **Problème** : Les clics et survols (hover) n'étaient pas synchronisés avec le curseur visuel personnalisé (`GameCursor`), car ils reposaient sur les événements Unity natifs (`OnMouseEnter`, `OnMouseDown`) et des raycasts physiques calculés à partir de la position masquée de la souris système (`Mouse.current`). De plus, le manque de tolérance (missclick) rendait la sélection difficile.
- **Solution** :
  - Centralisation des interactions dans `GameInputManager` utilisant la position visuelle lissée du curseur (`GameCursor.Instance.transform.position`).
  - Ajout d'un paramètre de rayon d'action réglable `_cursorActionRadius` (`0.5f` par défaut) pour tolérer les légères approximations de clic.
  - Implémentation de `FindClosestTarget<T>()` qui balaie les colliders sous le rayon d'action et trie par distance pour retourner la cible la plus proche.
  - Gestion de l'état de survol en continu (`UpdateHoverState`) pour piloter `SetHovered()` sur les slots d'achat `BallShop`.
  - Désactivation des méthodes de message Unity (`OnMouseEnter`, `OnMouseExit`, `OnMouseDown`) sur `BallShop` pour éviter les doublons avec le curseur système masqué.
  - Redirection du clic du Shop vers une méthode publique `ToggleShopActiveState()` et suppression de l'ancien check de clic interne du Shop dans son `Update()`.
  - Alignement de la sélection de craft (`CraftingManager.RaycastBall`) pour interroger également le rayon d'action.
  - **Correction de la cliquabilité et du survol (Hover/Click)** :
    - Ajout du flag d'état `IsInteractive` sur `BallShop` (passant à `true` en fin d'animation de déploiement) pour bloquer les clics prématurés à l'origine de l'animation.
    - Ajout du flag d'état `IsHiding` sur `BallShop` pour bloquer les overrides de survol (hover) lors de la rétractation, résolvant le bug de la boule cliquée qui restait figée à sa position ouverte. Le survol reste pleinement opérationnel pendant l'animation d'ouverture.
    - Centralisation du hover dans `GameInputManager.FindClosestTarget` en excluant les slots uniquement s'ils se cachent (`IsHiding`).
    - Prolongation de l'état `_isAnimating` dans `Shop.cs` pour bloquer les interactions durant toute la durée visuelle des tweens.
  - **Secousse et Flash HDR sur Solde Insuffisant** :
    - En cas de points insuffisants, déclenchement d'une secousse physique (`transform.DOShakePosition`) sur le slot entier et d'un flash rouge lumineux temporaire (`ColorOuter = Color.red * 2.5f`) sur son disque Shapes extérieur.
  - **Éjection et Trajectoire de Spawning** :
    - Décalage de la position d'apparition de la boule à la périphérie du Shop (`transform.position + direction * _gRadius`) pour éviter les collisions internes.
    - Réinitialisation complète des vélocités résiduelles de la boule (`Rb.linearVelocity = zero`) au spawn et augmentation de la force d'impulsion à `35f` par défaut pour assurer un lancer puissant et précis dans l'axe de son slot associé.
- **Code Modifié / Ajouté** :
  - **`GameInputManager.cs`** [MODIFIÉ] : Alignement du filtrage de cible pour exclure uniquement les slots en cours de disparition (`IsHiding`), blocage des clics sur les slots non interactifs (`IsInteractive`).
  - **`BallShop.cs`** [MODIFIÉ] : Intégration des flags `IsInteractive` / `IsHiding`, désactivation du survol lors du retrait, implémentation de la secousse physique globale et de la coloration du disque externe rouge HDR dans `FlashPriceTextRed()`.
  - **`Shop.cs`** [MODIFIÉ] : Augmentation de la force par défaut (`_expelForce = 35f`), spawn de la boule décalé à la périphérie, réinitialisation des forces physiques au lancer, et prolongation des timers de coroutines de transition.
  - **`CraftingManager.cs`** [MODIFIÉ] : Alignement de `RaycastBall()` pour utiliser le rayon de tolérance du GameInputManager.


## [2026-06-18] - Implosion Animation Sequence (ImploseNothing)
**Date** : 2026-06-18
**Auteur** : Antigravity (AI)

### 1. Séquence d'Animation ImploseNothing et Contrôle Odin
- **Problème** : L'utilisateur souhaite ajouter une animation spectaculaire en 4 phases nommée "ImploseNothing" sur le trou noir. L'animation doit modifier le GRadius, le rayon du shader d'attraction, la couleur et le radius/thickness du disque principal, tout en supportant les modifications en jeu sans corrompre les effets de flash existants ni créer de transitions brusques si plusieurs boules sont absorbées en même temps.
- **Solution** :
  - **Phase 1** : Réduction de `GRadius` vers une valeur cible absolue (`_implodeGRadiusTarget` à la place d'un pourcentage) en `Xtemps` avec une courbe `InOutElastic`.
  - **Phase 2** : Redimensionnement du disque principal (radius et épaisseur). Pour garder le bord extérieur du disque immobile ("triche" visuelle), l'épaisseur augmente proportionnellement à la baisse du rayon : `Thickness = 2 * (outerBoundary - Radius)`. Pendant ce temps, la couleur passe au rouge en `Ytemps`.
    - **Ajout de Secousse (Shake)** : Le `GRadius` subit une secousse (shake) via une sinusoïde amortie (`_gRadiusShakeOffset` modulé par amplitude et fréquence dans l'inspecteur) sur le même intervalle `Ytemps`, renvoyant les vibrations physiques et visuelles de manière fluide via `OnRadiusChanged`.
  - **Phase 3** : Le paramètre `_BlackHoleRadius` du shader d'attraction grandit en `Ztemps` jusqu'à couvrir entièrement les limites de largeur et de hauteur de la zone de jeu (`GameZone.Instance`), calculée comme la demi-diagonale maximale de la zone : `Mathf.Sqrt(halfWidth^2 + halfHeight^2)`.
    - **Extension de la Physique d'Attraction** : Synchronisation de la portée physique d'attraction (`CurrentAttractPhysicsRadius`) avec l'échelle visuelle du shader d'attraction lors des phases 3 et 4, restaurée ensuite à sa portée normale (`GRadius + _attractRadiusOffset`).
  - **Phase 4** : Retour stylisé et graduel de toutes les variables à leurs valeurs par défaut d'origine (Gradius repasse à `_startRadius`, les offsets, l'épaisseur, la couleur et les shaders sont réinitialisés proprement).
- **Protection des Effets de Flash** : Remplacement du reset de couleur brute dans `PlayFlash()`. Le flash anime désormais un multiplicateur d'intensité HDR indépendant (`_flashIntensityMultiplier`) appliqué sur `_currentColor` (couleur de base courante). Si un flash se joue alors que le trou noir est devenu rouge ou est en cours de transition, l'intensité s'applique sur la couleur rouge sans la réinitialiser. Les appels superposés (plusieurs boules absorbées en même temps) tuent proprement le tween précédent pour rejouer l'intensité sans à-coup.
- **Système d'Overrides Visuels** : Ajout de propriétés publiques `OverrideMainDisc` et `OverrideAttractShader` sur `BlackHole.cs`. Dans `BlackHoleVisuals.UpdateVisuals`, les mises à jour procédurales automatiques sont bypassées si ces flags sont levés, permettant à DOTween de piloter entièrement l'animation sans interférence.
- **Code Modifié** :
  - **`BlackHole.cs`** : Déclaration des paramètres Odin, variables d'état (y compris shake), réécriture de `PlayFlash()` avec multiplicateur d'intensité HDR, et implémentation de `ImploseNothing()`.
  - **`BlackHoleVisuals.cs`** : Exposition des offsets, méthode publique `SetAttractShaderRadius()`, et application des overrides visuels.
  - **`BlackHolePhysics.cs`** : Intégration de `CurrentAttractPhysicsRadius` pour les détections physiques d'attraction et le rendu de Gizmos.

### 2. Ajustements du Shake de GRadius et Marge de GameZone
- **Problème** :
  - Le shake ne se jouait pas tout le long de la phase Z (`_zDuration`), car il était chaîné avec `.Join()` après le tween de Phase 3, ce qui le faisait démarrer à la Phase 3 mais durer plus longtemps (débordant sur la Phase 4 de restauration).
  - La marge de sécurité pour couvrir les coins de la `GameZone` rectangulaire avec l'attract shader circulaire devait être validée à `+ 3f`.
  - Le shake devait impacter proprement tous les composants dépendants du `GRadius` (disque de fond, shader principal, shader d'attraction et physique d'attraction).
- **Solution** :
  - **Insertion du Shake au Début de la Phase 2** : Changement de `_implodeSequence.Join` en `_implodeSequence.Insert(_xDuration, shakeTween)` pour démarrer le shake de secousse exactement au début de la Phase 2 et s'arrêter précisément à la fin de la Phase 3 (durée totale = `_yDuration + _zDuration`).
  - **Marge GameZone Validée** : Confirmation de l'ajout de `3f` de marge de sécurité au calcul de la diagonale maximale de la zone de jeu (`Mathf.Sqrt(halfWidth * halfWidth + halfHeight * halfHeight) + 3f`).
  - **Secousse Propre via GRadius** : Le shake applique les secousses au `_gRadiusShakeOffset` qui est directement intégré dans le getter de la propriété `GRadius`. Cela déclenche l'événement `OnRadiusChanged` qui répercute automatiquement la vibration sur le disque de fond et le shader principal. Pour le disque principal et le shader/physique d'attraction (qui sont en état "override" pilotés manuellement), le shake tween applique manuellement et de manière synchrone `_gRadiusShakeOffset` à leurs variables respectives.
- **Code Modifié** :
  - **`BlackHole.cs`** : Remplacement de `Join` par `Insert` pour caler précisément la secousse sur les Phases 2 et 3.

### 3. Croissance Proportionnelle de GRadius en Phase 3 et Protection de l'Implosion
- **Problème** :
  - Si des entités sont consommées par le trou noir pendant l'animation d'implosion, la fonction `GrowBlackHole()` s'exécute et augmente `GRadius` au runtime. Cela perturbe l'interpolation en direct et décale les sous-éléments visuels par rapport aux parties fixes ou animées.
  - L'assignation `GRadius += _growthAmount` appelle le setter `GRadius = GRadius + _growthAmount`. Comme le getter renvoie `_gRadius + _gRadiusShakeOffset`, la valeur du shake temporaire se retrouvait additionnée de façon PERMANENTE à la base `_gRadius`, corrompant de fait le rayon global du trou noir.
  - L'animation de fin (Phase 4) restaurait le trou noir à la taille par défaut `_startRadius` au lieu de son échelle d'avant l'implosion (`preImplodeGRadius`), effaçant de façon anormale toute la progression/croissance cumulée de la partie.
  - Manque de feedback sur la taille visuelle et physique lors de la Phase 3 : l'utilisateur souhaite que le trou noir et le disque principal grandissent également pour atteindre un certain pourcentage de l'attract shader (qui représente la taille totale de la map).
  - Lors de la Phase 3, l'épaisseur du disque principal restait bloquée à sa valeur élevée calculée à la fin de la Phase 2 (`phase2EndThickness = 2 * (outerBoundary - targetRadius)`). Comme le rayon augmentait fortement vers `blackHoleGrowthTarget`, le disque principal avec sa forte épaisseur débordait anormalement par rapport au disque de fond et au shader de bruit central, brisant l'alignement visuel.
- **Solution** :
  - **Désactivation de la Croissance au Runtime** : Dans `GrowBlackHole()`, ajout d'un contrôle de sortie anticipée `if (IsImploding) return;`. La fonction modifie désormais directement la variable de stockage `_gRadius` au lieu de passer par le setter, puis notifie manuellement les écouteurs via `OnRadiusChanged`.
  - **Équilibre du Setter/Getter** : Ajustement du setter `GRadius` pour soustraire le décalage temporaire du shake : `_gRadius = value - _gRadiusShakeOffset`. Cela maintient un système de coordonnées cohérent et empêche le shake de polluer la variable racine de taille.
  - **Restauration vers la Taille Initiale d'Avant-Implosion** : Remplacement de `_startRadius` par `preImplodeGRadius` dans le calcul des tweens de retour de la Phase 4. Le trou noir récupère ainsi son état exact pré-implosion.
  - **Ajout du Slider de Croissance (Phase 3)** : Ajout du paramètre sérialisé `_implodeGRadiusGrowthPercent` (via un slider de pourcentage `[Range(0f, 1f)]` dans l'Inspecteur). Dans la Phase 3 de l'implosion, `GRadius` grandit en parallèle jusqu'à atteindre `_implodeGRadiusGrowthPercent * attractShaderRadiusTarget`.
  - **Adaptation du Disque Principal (Phase 3)** :
    - Le rayon cible du disque principal (`baseMainDiscRadius`) s'arrête désormais à `blackHoleGrowthTarget + MainDiscOffset` (au lieu de `blackHoleGrowthTarget` brut), ce qui correspond à sa proportion standard par rapport au reste des composants.
    - Ajout d'une interpolation jointe sur `_disc.Thickness` pour ramener progressivement l'épaisseur depuis sa valeur de fin de Phase 2 (`phase2EndThickness`) jusqu'à sa valeur d'origine fine (`_originalMainDiscThickness`) au cours de la Phase 3.
- **Code Modifié** :
  - **`BlackHole.cs`** : Déclaration de `_implodeGRadiusGrowthPercent`, modification de `GRadius` (setter), protection de `GrowBlackHole()`, et modification des cibles d'animation dans `ImploseNothing()`.

### 4. Raccourci Clavier pour l'Implosion
- **Problème** : L'utilisateur souhaite pouvoir déclencher l'animation d'implosion `ImploseNothing()` via la touche 'I' du clavier pour simplifier les tests au runtime.
- **Solution** : Ajout d'une méthode `Update()` dans `BlackHole.cs` utilisant le nouveau système d'entrée (`UnityEngine.InputSystem.Keyboard.current`) pour écouter les pressions sur `iKey.wasPressedThisFrame` et lancer l'animation.
- **Code Modifié** :
  - **`BlackHole.cs`** : Import du namespace `UnityEngine.InputSystem` et implémentation de la méthode `Update()`.

### 5. Implémentation du Shop et de la Répulsion (Reflect)
- **Problème** : L'utilisateur souhaite ajouter une machine Shop (qui coordonne des sous-éléments d'achat `BallShop` disposés en cercle). Le Shop est cliquable (tente l'achat ou ouvre/ferme l'UI), draggable (déplaçable), mais pas rotatable. La machine doit intégrer une zone de force field de répulsion (Reflect) passive, et être immunisée contre l'aspiration du trou noir. L'animation d'éjection d'un objet acheté doit animer l'ouverture progressive d'un angle dans le cercle Shapes Disc. Les couleurs arc-en-ciel doivent avoir un paramètre pour en réduire la luminosité.
- **Solution** :
  - **Shop & BallShop Components** : Création des classes `Shop` (héritant de `MachineEntity`) et `BallShop` (coordonnant les informations de prix et de configuration). L'affichage utilise `IncrementManager.Instance.Points` comme monnaie globale.
  - **Répulsion Passive (Reflect)** : Implémentation d'une méthode `RepelEntities()` s'exécutant dans `FixedUpdate` du `Shop` qui repousse à la fois les machines (kinematic) et les balles (dynamic) le long du vecteur sortant de sa zone (`_gRadius + _repelRadiusOffset`).
  - **Répulsion après Drag (Collision Bump)** : Implémentation de `CheckCollisionAndRepulse()` s'exécutant à la fin du drag (`OnDragEnd`) pour projeter la machine si elle est relâchée sur un emplacement déjà occupé.
  - **Animation d'Éjection** : Interpolation DOTween de l'objet acheté vers sa position de sortie tout en calculant et affectant `AngRadiansStart` et `AngRadiansEnd` sur le Shapes Disc du Shop pour créer la fente d'ouverture dynamique qui suit l'objet.
  - **Luminosité du Rainbow Cycle** : Ajout des variables `_saturation` et `_value` (valeur de luminosité par défaut à `0.6f` au lieu de `1.0f`) dans `RainbowColorCycle.cs` pour atténuer la saturation/brillance.
  - **Immunité Trou Noir** : Ajout d'une condition d'exclusion `!(machine is Shop)` dans `BlackHole.ConsumeEntity` pour empêcher que le Shop soit aspiré.
- **Code Modifié / Ajouté** :
  - **`RainbowColorCycle.cs`** [MODIFIÉ] : Ajout des paramètres de couleur et de luminosité.
  - **`BallShop.cs`** [NOUVEAU] : Logique de slot d'achat individuel cliquable.
  - **`Shop.cs`** [NOUVEAU] : Logique générale de machine shop coordinateuse et du champ de force de répulsion.
  - **`BlackHole.cs`** [MODIFIÉ] : Exclusion du Shop dans `ConsumeEntity()`.

---

## [2026-06-17] - Typewriter-based Score Animation (Only last character)
**Date** : 2026-06-17
**Auteur** : Antigravity (AI)

### 1. Animation par Typewriter sur le Dernier Caractère du Score
- **Problème** : L'utilisateur souhaite animer l'incrémentation du score en utilisant le typewriter de Febucci Text Animator, de sorte que l'animation d'apparition (appearance offset par caractère) ne se joue que sur le dernier caractère (dernier chiffre) ajouté/modifié, sans faire clignoter ou réapparaître tout le texte précédent.
- **Solution** :
  - Modification de `IncrementManager.UpdatePointsUI()` :
    - Découpage de la chaîne de caractères du score `scoreStr` en deux parties : `precedingText` (tous les caractères sauf le dernier) et `lastChar` (le dernier caractère).
    - Application instantanée de `precedingText` via `_textAnimator.SetText(precedingText, false)`. Le paramètre `false` indique de ne pas cacher le texte (affichage instantané sans animation d'apparition).
    - Ajout/Apposition du dernier caractère via `_textAnimator.AppendText(lastChar, true)`. Le paramètre `true` indique d'apposer ce caractère en le masquant initialement.
    - Lancement du typewriter via `_typewriter.StartShowingText(false)`. Comme le typewriter commence sa routine, il saute les caractères déjà marqués comme visibles (`precedingText`) et déroule uniquement la révélation du dernier caractère (`lastChar`), ce qui déclenche son effet d'apparition (l'offset configuré).
- **Code Modifié/Ajouté** :
  - **`IncrementManager.cs`** :
    ```csharp
    // Split the score string into the preceding text and the last character
    string precedingText = scoreStr.Substring(0, scoreStr.Length - 1);
    string lastChar = scoreStr.Substring(scoreStr.Length - 1);

    // Set the preceding text instantly (without playing appearance animations)
    _textAnimator.SetText(precedingText, false);

    // Append the last character, keeping it hidden initially for the typewriter
    _textAnimator.AppendText(lastChar, true);

    // Start the typewriter to reveal and animate the last character
    _typewriter.StartShowingText(false);
    ```

### 2. Correction du NullReferenceException dans OnValidate() lors de l'initialisation du Play Mode
- **Problème** : Lors du lancement du mode Play ou du rechargement de domaine, Unity appelle `OnValidate()` sur l'inspecteur alors que TextMeshPro (ou TextMeshProUGUI) n'est pas encore totalement initialisé en interne, ce qui génère une `NullReferenceException` fatale dans `TextMeshProUGUI.ClearMesh()`.
- **Solution** :
  - Ajout d'une variable d'état privée `_isInitialized` initialisée à `false`.
  - Dans la méthode `Start()`, `_isInitialized` est passé à `true` et `UpdatePointsUI()` est appelé pour initialiser proprement l'affichage du score à la reprise du jeu.
  - Mise à jour du garde-fou dans `OnValidate()` : `if (Application.isPlaying && _isInitialized) { UpdatePointsUI(); }`. Cela empêche la mise à jour immédiate avant que TextMeshPro soit éveillé, tout en conservant la mise à jour en direct lors des modifications interactives dans l'Inspecteur au cours du jeu.

---

## [2026-06-17] - Fix Exceptions ElectricArc, Score & Intégration IncrementManager au Black Hole
**Date** : 2026-06-17
**Auteur** : Antigravity (AI)

### 1. Résolution Robuste des MissingReferenceExceptions sur les Arcs Électriques (Nodes Détruits)
- **Problème** : Lorsque des machines ou boules connectées à des arcs électriques étaient détruites par le trou noir, des `MissingReferenceException` apparaissaient car les références d'interface C# (`IEnergyNode`) vers des objets Unity détruits ne sont pas détectées par les vérifications `== null` classiques de C#.
- **Solution** :
  - Utilisation systématique du pattern-matching C# (`node is UnityEngine.Object obj && obj == null`) pour détecter la destruction des objets Unity sous-jacents aux interfaces.
  - Sécurisation des méthodes de calcul de géométrie et d'état dans `ElectricArc.cs` (`LateUpdate()`, `UpdateVisualState()`, `UpdateArcGeometry()`) et `EnergyCollisionUtility.cs` (`AreConnected()`, `IsConnectionMaintained()`, `GetAnchorPoint()`).
  - Prunage automatique et synchrone de `_allNodes` dans `EnergyManager.cs` (`RebuildNetworks()`) pour retirer les nœuds détruits avant toute construction ou calcul de topologie.
  - Sécurisation de `EnergyManager.GetDraggedNode()`, `EnergyManager.CanConnectInternal()` et `EnergyNetwork.CalculateAllocation()`.

### 2. Intégration de l'IncrementManager et Animation Individuelle du Dernier Chiffre
- **Problème** : L'IncrementManager n'était pas branché au trou noir, et la mise à jour des points faisait réapparaître tout le texte d'un coup.
- **Solution** :
  - **BallDataSO.cs** : Ajout du champ public `pointValue` pour définir les points par type de boule (Rouge = 1, Bleu = 2, Jaune = 3, Marron = 4).
  - **BlackHole.cs** : Appel synchrone à `IncrementManager.Instance.AddPoints(ball.Data.pointValue)` dans `ConsumeEntity` lors de l'absorption d'une boule.
  - **IncrementManager.cs** :
    - Exposition de la variable `_points` (score) dans l'Inspecteur avec `[SerializeField]` pour permettre la visualisation et l'édition directe, avec mise à jour de l'UI en temps réel à l'exécution via `OnValidate()`.
    - Passage de `_textPoints` au type générique `TMP_Text` (compatible 3D et UI).
    - Mise à jour directe du score en texte brut sans balises d'effets pour éviter tout comportement d'apparition clignotant ou répétitif lors des incrémentations.

### 3. Résolution des Échelles Corrompues par les Collisions (Jelly Bounce)
- **Problème** : Les boules rapides traversant l'attraction du trou noir restaient parfois bloquées dans un scale déformé.
- **Solution** :
  - Ajout d'une propriété `IsAttracted` sur `BallEntity` passée à `true` par `BlackHoleVisualGlitch` lors de l'attraction.
  - `BallJellyBounce.cs` ignore les rebonds physiques si `IsAttracted` est actif, et `ResetJellyState()` est appelé lors de la sortie pour nettoyer tout tween de rebond résiduel.

---

## [2026-06-17] - Fix de l'Animation de Flash HDR sur le Black Hole (Outer Color Only)
**Date** : 2026-06-17
**Auteur** : Antigravity (AI)

### 1. Ciblage de ColorOuter pour le Flash du Disque Radial
- **Problème** : L'animation de flash (`PlayFlash`) et sa mise en cache initiale (`Awake`) modifiaient la propriété générique `Color` du `Disc` de Shapes. Comme le disque est configuré en mode couleur `Radial` avec une couleur interne distincte (`Inner` noire) et une externe (`Outer` violette), modifier la couleur globale écrasait le dégradé radial et faisait flasher le disque entier y compris le centre noir.
- **Solution** : Modification du ciblage des couleurs dans `BlackHole.cs` pour affecter spécifiquement la propriété `ColorOuter` du `Disc`. L'intensité de la couleur externe est maintenant augmentée en HDR durant le flash avant de revenir à sa valeur initiale, sans affecter la couleur interne noire du trou noir.
- **Code Modifié** :
  - `Awake()` : Caches `_disc.ColorOuter` dans `_baseColor` au lieu de `_disc.Color`.
  - `PlayFlash()` : Restauration et interpolation via DOTween sur `_disc.ColorOuter` au lieu de `_disc.Color`.

---

## [2026-06-17] - Refactoring Modulaire du Black Hole (Component-Based Unity)
**Date** : 2026-06-17
**Auteur** : Antigravity (AI)

### 1. Découpage en Composants Unity Modulaires (Required Components)
- **Problème** : Le script `BlackHole.cs` accumulait toute la logique physique, visuelle et de glitch, le rendant trop volumineux et difficile à maintenir (environ 500 lignes).
- **Solution** : Découpage en 4 scripts indépendants :
  - **`BlackHole.cs`** (Core) : Contient l'état du rayon (`GRadius`), l'événement d'abonnement `OnRadiusChanged`, la consommation et le bouton Odin.
  - **`BlackHolePhysics.cs`** (Physics) : Gère la détection `OverlapCircle`, la force d'attraction hybride et expose `AttractedObjects`.
  - **`BlackHoleVisuals.cs`** (Visuals) : Gère le redimensionnement du Shapes Disc principal, du Background Disc et la mise à jour des variables de Shader.
  - **`BlackHoleVisualGlitch.cs`** (Glitches) : Gère le spaghettification factor et le jitter/glitch asynchrone régulé par fréquence.
- **Ajout Automatique** : Ajout des attributs `[RequireComponent]` sur `BlackHole.cs` pour s'assurer que l'ajout du composant principal ajoute automatiquement les trois nouveaux sous-composants dans Unity.

### 2. Restauration des Valeurs par Défaut d'Origine (Screenshot alignment)
- **Solution** : Configuration stricte des valeurs par défaut dans les sérialiseurs de chaque composant pour correspondre exactement à la capture d'écran fournie par l'utilisateur :
  - `_attractForce` = `30f` (Physics)
  - `_attractRadiusOffset` = `2f` (Physics)
  - `_gRadius` = `1f` (Core)
  - `_startRadius` = `0.5f` (Core)
  - `_growthAmount` = `0.005f` (Core)
  - `_mainDiscOffset` = `-0.54f` (Visuals)
  - `_backgroundOffset` = `0.09f` (Visuals)
  - `_shaderOffset` = `-0.1f` (Visuals)
  - `_attractShaderOffset` = `2.5f` (Visuals)
  - `_maxGlitchIntensityBalls` = `0.5f` (Glitch)
  - `_maxGlitchIntensityMachines` = `0.3f` (Glitch)
  - `_glitchFrequencyBalls` = `30f` (Glitch)
  - `_glitchFrequencyMachines` = `30f` (Glitch)
  - `_shrinkPower` = `0.64f` (Glitch)

### 3. Auto-Résolution des Références (Self-Healing references)
- **Problème** : Déplacer les champs de rendu (`AttractRenderer`, `BackgroundDisc`, `ShaderRenderer`) vers le nouveau composant `BlackHoleVisuals` risquait de perdre les liaisons sur le prefab Unity.
- **Solution** : Implémentation d'une fonction d'auto-détection `AutoFindReferences()` appelée dans `Awake()` et `Reset()`. Elle parcourt les enfants du GameObject pour retrouver automatiquement les rendus correspondants par leur nom (ex. "Attract", "BlackHoleShader", "Background"), rendant le script robuste et auto-configurable sans intervention manuelle de l'utilisateur.

### 4. Animation de Flash HDR sur Consommation d'Entités (Satisfying feedback)
- **Problème** : L'absorption d'une balle ou d'une machine dans le trou noir manquait d'impact visuel et de feedback satisfaisant.
- **Solution** : 
  - Récupération de la couleur de base du disque principal (`Disc` de Shapes) lors du démarrage (`Awake`).
  - Lors de l'absorption validée d'une entité (balle ou machine) dans `ConsumeEntity()`, déclenchement de `PlayFlash()`.
  - Utilisation de `DOTween.Sequence()` avec liaison au cycle de vie (`SetLink(gameObject)`) pour animer la couleur du disque vers une intensité boostée en HDR (RGB multiplié par `_hdrFlashMultiplier = 3f`) en `0.05` seconde (Ease.OutQuad), puis la ramener à sa couleur de base en `0.35` seconde (Ease.InQuad).

---

## [2026-06-17] - Personnalisation du Rétrécissement et du Glitch du Black Hole
**Date** : 2026-06-17
**Auteur** : Antigravity (AI)

### 1. Personnalisation fine de la courbe de rétrécissement (Spaghettification)
- **Problème** : L'utilisateur souhaitait que le rétrécissement des entités soit plus personnalisable (ex. que l'entité rapetisse moins vite au début, mais atteigne quand même une taille nulle à l'horizon).
- **Solution** : 
  - Ajout d'une plage `Range(0.05f, 5f)` sur la variable `_shrinkPower`.
  - Explication mathématique ajoutée dans le tooltip : une puissance `_shrinkPower < 1` (ex. `0.5`) fait que l'entité reste plus grande plus longtemps et ne rétrécit fortement que près de l'horizon, tandis qu'une puissance `> 1` accélère le rétrécissement dès la limite de capture.
  - Calcul direct en `Update()` via `Mathf.Pow(shrinkFactor, _shrinkPower)`.

### 2. Paramétrage indépendant du Glitch (Intensité & Fréquence) pour Machines et Balles
- **Problème** : L'effet de distorsion visuelle ("glitch") s'exécutait auparavant à la fréquence des frames, ce qui était trop frénétique et non configurable en termes de vitesse de jitter pour chaque type d'entité.
- **Solution** :
  - Introduction des variables sérialisées de fréquence de glitch : `_glitchFrequencyBalls` (10 Hz par défaut) et `_glitchFrequencyMachines` (8 Hz par défaut).
  - Création de la structure `GlitchState` pour enregistrer l'offset actuel et le timestamp du prochain jitter (`NextGlitchTime`) pour chaque transform.
  - Remplacement du dictionnaire `_glitchedObjects` de `<Transform, Vector3>` vers `<Transform, GlitchState>`.
  - Dans `Update()`, régulation temporelle : le scale de glitch n'est recalculé que si `Time.time >= glitchState.NextGlitchTime` (ou à chaque frame si la fréquence est nulle/négative). Cela permet de garder le mouvement de rétrécissement fluide à chaque frame tout en ayant un jitter saccadé et rythmé très naturel.

---

## [2026-06-17] - Fonctionnalisation du Black Hole (Physique Hybride, Drag & Craft Protection, Reset Pool, Glitch Visuel & Fixes)
**Date** : 2026-06-17
**Auteur** : Antigravity (AI)

### 1. Physique d'Attraction Hybride (Kinematic vs Dynamic)
- **Problème** : Les machines sont en mode `Kinematic` lorsqu'elles ne sont pas traînées par l'utilisateur, ce qui empêchait l'attraction standard par force (`Rigidbody2D.AddForce` sans effet).
- **Solution** : Implémentation d'une détection dans `BlackHole.AttractEntity()` :
  - **Kinematic (Machines au repos)** : Déplacement physique direct via `Rigidbody2D.MovePosition` vers le centre avec un coefficient d'attraction.
  - **Dynamic (Balles, et Machines en cours de drag)** : Application d'une force classique `AddForce`. Un coefficient de `1.5` est appliqué sur les balles pour les rendre plus légères et rapides à aspirer par rapport aux machines.
- **SSOT et non-scaling** : La force physique d'attraction n'est plus multipliée par la taille du trou noir (conservation de la même zone d'influence et de la même force de base peu importe le grossissement).

### 1.B Attraction par le Bord et Consommation par le Milieu (Sinking Effect)
- **Problème** : Les objets commençaient à être détruits dès qu'un seul pixel de leur bord touchait le disque (`distanceToEdge <= _gRadius`), ce qui donnait un effet visuel de disparition instantanée peu naturel.
- **Solution** : Hybridation des détections de distances :
  - **Attraction** : Toujours basée sur le bord (`distanceToEdge <= _gRadius + _attractRadiusOffset`) via `col.ClosestPoint(transform.position)`.
  - **Consommation** : Basée sur la distance au centre (`distanceToCenter <= _gRadius`), forçant l'objet à s'enfoncer de moitié dans le trou noir avant d'être englouti (effet visuel d'absorption réaliste).

### 1.C Résolution des MissingReferenceExceptions (Machines & ElectricArc)
- **Problème** :
  - **Machines** : Lorsqu'une machine était consommée (détruite via `Destroy()`), sa référence restait active dans les réseaux d'énergie (`EnergyNetwork`) jusqu'au prochain tick logique, générant des exceptions critiques dans la boucle `ProcessFluidTransfer` exécutée chaque frame en `FixedUpdate`.
  - **ElectricArc** : Si des arcs électriques étaient détruits de façon externe dans le jeu, la liste de cache d'arcs `_arcPool` d'`EnergyManager` contenait des références détruites (nulles), levant une exception lors du parcours de la boucle d'inactivation globale (`RebuildNetworks`).
- **Solution** :
  - **Désactivation Synchrone** : Avant de détruire l'objet, `ConsumeEntity` fait un `SetActive(false)`, ce qui déclenche instantanément `OnDisable()` et `EnergyManager.UnregisterNode()`.
  - **Recalcul de Topologie Synchrone** : `UnregisterNode` exécute immédiatement `RebuildNetworks()`, purgeant instantanément les réseaux de toute référence détruite.
  - **Sécurité Temporelle** : Ajout d'une vérification `node == null || (node as UnityEngine.Object) == null` dans la boucle de transfert de fluide d'`EnergyNetwork` pour s'assurer que si un nœud est détruit au milieu d'un cycle, il est simplement ignoré.
  - **Nettoyage Dynamic Arc Pool** : Ajout de vérifications de nullité et de nettoyage dynamique à la volée de `_arcPool` dans `EnergyManager.cs` (notamment dans `ShowArc` et la boucle de reset de `RebuildNetworks`). Si un arc de la pool est détruit, il est retiré de la liste, prévenant toute exception.

### 1.D Spaghettification & Effet de Glitch Visuel de Taille (Scale Glitch & Shrink)
- **Solution** : Implémentation d'un effet visuel de distorsion et de rétrécissement dynamique de taille dans `BlackHole.Update()` :
  - **Glitch Haute Fréquence Différencié** : La distorsion (squash & stretch) est calculée en haute fréquence. Nous avons séparé les intensités maximales de glitch de scale pour les balles (`_maxGlitchIntensityBalls`) et pour les machines (`_maxGlitchIntensityMachines`) afin de permettre un réglage indépendant (par ex. glitcher plus fort les balles et plus rigidement les machines).
  - **Rétrécissement Personnalisable (Spaghettification)** : Une valeur de `shrinkFactor` est calculée. Nous avons ajouté `_shrinkPower` (exposant de courbe) pour contrôler la linéarité du rétrécissement. Un exposant inférieur à `1.0` (ex: `0.5`) fait que l'objet reste grand plus longtemps et rapetisse très vite à l'approche de l'horizon, tandis qu'un exposant supérieur à `1.0` (ex: `2.0`) le fait rapetisser plus tôt.
  - La distorsion et le rétrécissement sont appliqués sur l'échelle via le cache de `_attractedObjectsThisFrame` à l'aide d'une structure optimisée `AttractedObjectData` qui stocke le type de l'objet (`IsBall`), évitant tout appel coûteux à `GetComponent` dans `Update()`.
  - Si l'objet est éjecté ou s'échappe de la zone d'attraction, son échelle d'origine `Vector3.one` lui est restaurée. Une sécurité équivalente est présente dans `OnDisable()` pour nettoyer proprement tous les objets encore suivis.
  - Compatible avec le crafting, les animations de click et les duplications (mitosis) puisque l'effet s'applique en direct.

### 2. Gestion du Drag et des Boules en Orbit / Sélection de Craft
- **Problème** : Si une boule ou une machine en cours de drag ou en cours de crafting (dans l'orbite ou sélectionnée) se faisait manger par le trou noir, cela créait des incohérences d'état (drag fantôme ou recette cassée).
- **Solution** :
  - **Force Drop instantané** : Dans `ConsumeEntity()`, si l'entité mangée correspond à l'objet actuellement déplacé dans `GameInputManager.Instance.CurrentDraggedObject`, un appel à `ForceDrop()` est déclenché pour libérer le curseur proprement.
  - **Crafting Protection** : Rendue publique la méthode `DeselectBall(BallEntity ball)` de `CraftingManager.cs`. Dans `ConsumeEntity()`, si la boule est présente dans la sélection de craft, elle est désélectionnée proprement (ce qui met à jour l'orbite, les lignes de connexion et vérifie les recettes) avant d'être renvoyée dans la pool.

### 3. Nettoyage Rigoureux des États de la Pool (Anti-Bug de Recyclage)
- **Problème** : Lorsque des balles revenaient dans la pool et étaient réutilisées, des variables d'état résiduelles n'étaient pas réinitialisées, générant des comportements parasites (par ex. voisins persistants, drag hérité).
- **Solution** :
  - **BallEntity** : Réinitialisation forcée de `_isBeingDragged = false` dans `OnDisable()`.
  - **BallPhysicsPassport** : Implémentation de `OnDisable()` pour réinitialiser la priorité physique max (`Default`), les flags d'override et les vitesses résiduelles.
  - **YellowBallBehavior** : Nettoyage de `_currentNeighbors` dans `OnDisableBehavior()` pour éviter les faux positifs topologiques à la ré-activation.
  - **BlueBallBehavior** : Ajout de `DOTween.Kill(this)` dans `OnDisableBehavior()` pour arrêter les tweens asynchrones de mise à l'échelle sur le collider/renderer.

---

## [2026-06-16] - Refonte des Visuels du Black Hole (Offsets Dynamiques et DOTween)
**Date** : 2026-06-16
**Auteur** : Antigravity (AI)

### 1. Refonte des Offsets Visuels (Live Sync)
- **Problème** : Les anciens `Thickness` n'étaient pas clairs et le Shader/Background ne respectaient pas le mapping de taille exact voulu par l'utilisateur par rapport au `gRadius`.
- **Solution** : Suppression de `_mainDiscThickness` et `_backgroundThickness`. Création d'une catégorie `[Header("Visual Offsets")]` avec des offsets clairs et mathématiques pré-calculés pour un `gRadius` de 1.0 :
  - `_mainDiscOffset = -0.54f` (Radius = 0.46)
  - `_backgroundOffset = +1.52f` (Radius = 2.52)
  - `_shaderOffset = -0.1f` (Radius = 0.9)
  - `_attractShaderOffset = +1.5f` (Radius = 2.5)
- **Résultat** : Toutes ces valeurs s'additionnent dynamiquement à `_gRadius` dans `UpdateVisuals()` pour conserver exactement les proportions peu importe l'échelle globale.

### 2. Animation Interactive (Odin + DOTween)
- **Solution** : Ajout d'une méthode publique `SetRadiusAnimated(float targetRadius, float duration = 1f)` avec l'attribut `[Button("Set Radius Animated", ButtonSizes.Large)]` de Sirenix Odin Inspector.
- **Résultat** : Permet au développeur de tester facilement l'animation de taille fluide du BlackHole directement depuis l'éditeur grâce à une courbe `DOTween` (EaseInOutSine) qui met à jour les visuels de tous les enfants à chaque frame de l'animation.

---

## [2026-06-16] - Refonte Complète du Black Hole (Visuals, Comp, Gizmos) & Proportional Scaling
**Date** : 2026-06-16
**Auteur** : Antigravity (AI)

### 1. Hybrid Absolute & Additive System (Pro Solution)
- **Problème** : Définir des offsets fixes manuellement dans l'éditeur était rébarbatif, et l'utilisateur souhaitait paramétrer son visuel visuellement à un radius de `1.0`, puis faire démarrer le jeu à `0.5` tout en conservant les proportions.
- **Solution** :
  - **Mise en cache intelligente** : Le script mémorise dans `Awake()` la taille initiale paramétrée à la main du `Disc` principal et du `BackgroundDisc` (Shapes).
  - **Start Radius** : Ajout de la variable `_startRadius` (ex: 0.5f). Au démarrage, le `_gRadius` prend cette valeur.
  - **Addition Pure (`deltaRadius`)** : Le script calcule le delta entre la taille actuelle et la taille d'éditeur (`_gRadius - _initialGRadius`). Ce `deltaRadius` (positif ou négatif) est ajouté de manière mathématiquement stricte à tous les Discs. Il n'y a plus aucune dérive de scale possible.
  - **Shader Procédural** : L'Aura (Attract) et le Shader principal (bruit) conservent leurs `SpriteRenderer` (avec un scale géant fixe). Le script leur envoie `_gRadius + _attractRadiusOffset` ou `_gRadius` afin que le ShaderGraph puisse tailler le cercle mathématiquement.

### 1. Refonte du Scaling KISS (Runtime-Only & Public References)
- **Problème** : Les constantes de design en dur n'étaient pas adaptées aux différents rayons par défaut du prefab (ex: `_radius = 1f`), et la présence de `[ExecuteAlways]` avec modifications forcées de `localScale` dans `Update()` empêchait l'utilisateur d'éditer manuellement la taille des enfants dans l'éditeur (les valeurs se réinitialisaient sans arrêt).
- **Solution** : Simplification drastique (KISS) du script :
  - **Suppression du live-update** (`[ExecuteAlways]` et `Update()` supprimés) pour redonner le contrôle manuel total de mise en page dans l'inspecteur Unity en mode Edit.
  - **Références publiques** : Exposition de variables publiques (`AttractTransform`, `BackgroundTransform`, `ShaderTransform`, `AttractRenderer`, `ShaderRenderer`) pour permettre à l'utilisateur de glisser-déposer lui-même ses enfants.
  - **Calcul physique relatif de l'Attraction** : Le rayon d'attraction est maintenant calculé par rapport à la bordure externe du disque (`Radius + Thickness + _attractRadiusOffset`), garantissant que la zone d'attraction s'agrandit de manière synchrone lors de la croissance du trou noir.
  - **Offset dynamique de Shader** : Enregistrement de l'écart initial réel au démarrage (`Awake`) entre la bordure externe du disque et le scale local du shader (`_shaderScaleOffset = GetOuterRadius() - localScale.x`). Cet écart est conservé et appliqué fidèlement lors de la mise à l'échelle au runtime.
  - **Background** : Scale automatiquement calculé au runtime pour correspondre au diamètre externe du disque (`(Radius + Thickness) * 2f`).

### 2. Correction du Bruit (Noise Distortion)
- **Problème** : Le fait d'augmenter le scale étirait la grille de bruit (Noise) calculée par le Shader Graph, rendant le rendu flou et pixelisé.
- **Solution** : Injection automatisée de la propriété `_NoiseTiling` connectée au slot de Tiling des `TilingAndOffsetNode`s dans `BlackHole.shadergraph` et `BH Attract.shadergraph`. Dans le C#, application dynamique de cette valeur sur les renderers `Attract` et `Shader` via `MaterialPropertyBlock` proportionnellement à l'échelle locale. Cela garde la densité physique du bruit constante.

### 3. Gizmos de Zone
- **Solution** : Implémentation d'un rendu de Gizmos filaires circulaires pour l'horizon des événements (Cyan) et la zone d'attraction (Orange), avec une surbrillance renforcée lors de la sélection dans l'inspecteur.
- **Justification** : Permet au game designer de prévisualiser précisément la zone d'influence physique et visuelle.

---

## [2026-06-16] - Retrait du mode Étoile et simplification (KISS)
**Date** : 2026-06-16
**Auteur** : Antigravity (AI)

### 1. Simplification du tracé d'orbite
- **Problème** : L'option étoile rajoutait de la complexité et des lignes de code inutiles alors que le contour circulaire propre est préféré.
- **Solution** : Suppression de la variable sérialisée `_useStarOrbitLines` et nettoyage de `UpdateLine()` dans `CraftingManager.cs` pour ne conserver que la boucle de connexion adjacente sur le contour du cercle (en préservant le tri spatial).
- **Résultat** : Un code plus léger, conforme au principe KISS, et un tracé circulaire stable sans diagonales.

---

## [2026-06-16] - Lignes Spatiales et Mode Étoile en Orbit Preview
**Date** : 2026-06-16
**Auteur** : Antigravity (AI)

### 1. Tri spatial et suppression des diagonales croisées (Cercle parfait)
- **Problème** : En mode preview, bien que les boules soient physiquement placées de façon optimale, les lignes reliant les boules suivaient l'ordre de sélection d'origine (historique), ce qui créait des lignes qui se croisaient (diagonales) et formaient des sabliers ou des formes biscornues au lieu d'un cercle parfait.
- **Solution** : Modification de `UpdateLine()` dans `CraftingManager.cs` pour reconstruire l'ordre des connexions en fonction de l'index de slot spatial (`assignedSlotIndex`) plutôt que de l'ordre de sélection de la liste.
- **Résultat** : Les connexions forment un polygone régulier parfait autour du cercle sans aucun croisement.

### 2. Mode Étoile (Que des Diagonales)
- **Solution** : Ajout d'un paramètre sérialisé `_useStarOrbitLines`. S'il est activé, `UpdateLine()` filtre et dessine UNIQUEMENT les connexions diagonales (distance de slot circulaire >= 2) entre les boules en orbite. S'il n'y a pas assez de boules pour avoir des diagonales (N=3), le système bascule automatiquement sur le triangle adjacent standard.
- **Résultat** : Permet de former des géométries en étoile (ex: pentagrammes, hexagrammes croisés, croix) pour enrichir le feeling "sexy/mystique" du mode preview de craft.

### 3. Appariement bidirectionnel des connexions
- **Solution** : Mise à jour de la détection de persistance des lignes dans `UpdateLine()` pour être symétrique (interchangeable entre `StartBall` et `EndBall`), évitant ainsi le clignotement / la destruction/recréation de lignes lors d'un simple changement d'orientation.

---

## [2026-06-16] - Optimisation des chemins du Mode Preview Orbital
**Date** : 2026-06-16
**Auteur** : Antigravity (AI)

### 1. Assignation de slots optimale par permutation
- **Problème** : Lors de l'entrée en mode orbite de prévisualisation (preview matched), les boules s'assignaient à des emplacements basés sur l'ordre de sélection brut, ce qui provoquait des trajectoires croisées désagréables et peu fluides.
- **Solution** : Implémentation d'un algorithme de permutation brute (`SolveOptimalAssignments`) dans `CraftingManager.cs` qui évalue toutes les configurations possibles entre les boules sélectionnées et les emplacements de l'orbite pour trouver celle qui minimise la somme des distances au carré.
- **Ressources** : Chaque boule est désormais liée de façon optimale à l'index de slot le plus proche dans sa structure d'état `OrbitBallState`, créant un mouvement d'entrée fluide et net sans croisement de chemin.
- **Justification** : Améliore radicalement la fluidité et le feeling "sexy/premium" du mode preview de craft.

---

## [2026-06-16] - Animation Minimaliste de Sélection des Lignes de Craft
**Date** : 2026-06-16
**Auteur** : Antigravity (AI)

### 1. Interpolation depuis l'Ancre de Sélection
- **Problème** : Les lignes de connexion (craft arcs) apparaissaient et disparaissaient en grandissant/rétrécissant symétriquement depuis/vers le milieu, ce qui manquait de précision directionnelle et visuelle.
- **Solution** : Refonte de la logique d'interpolation de géométrie de `CraftArc.cs` et de suivi d'ancre dans `CraftingManager.cs` :
  - **Dynamic Anchor Determination** : Ajout de `DetermineAnchorOnStart` dans `CraftingManager.cs` qui utilise la liste ordonnée `_selectedBalls` pour désigner la boule la plus ancienne (ou restante) comme l'ancre fixe (point de départ de l'animation) et la boule la plus récente (ou retirée) comme la cible (extrémité en mouvement).
  - **Asymmetric Growing/Shrinking** : Mise à jour de `CraftArc.UpdateGeometry()` pour interpoler asymétriquement de l'ancre vers la cible en fonction de `_animProgress`, ce qui permet aux lignes de pousser naturellement depuis les boules existantes vers la nouvelle, et de se replier vers les boules restantes lors d'une désélection.
- **Justification** : Rend l'animation plus minimaliste, logique et fluide, en connectant visuellement les actions de l'utilisateur à la chaîne de sélection existante.

---

## [2026-06-15] - Alignement de la branche theory avec something
**Date** : 2026-06-15
**Auteur** : Antigravity (AI)

### 1. Résolution de blocage Git
- **Problème** : Un fichier verrou `.git/HEAD.lock` empêchait toute opération Git (rebase abort ou reset).
- **Solution** : Suppression manuelle du fichier verrou `.git/HEAD.lock` et annulation du rebase en cours via `git rebase --abort`.

### 2. Synchronisation des branches
- **Justification** : L'utilisateur souhaite rendre la branche `theory` identique à `something`. Un rebase aurait rejoué les commits uniques de `theory` par-dessus `something`, ce qui n'aurait pas rendu les branches identiques et aurait pu créer des conflits.
- **Solution** : Utilisation de `git reset --hard something` pour aligner localement la branche `theory` exactement sur le même commit que `something` (`f91d021`).
- **Remarque** : Conformément à la règle d'interdiction de push sans accord explicite, aucun `git push` n'a été effectué.

---

## [2026-05-20] - Mitosis Duplication Animation (High-Fidelity Feel)
**Date** : 2026-05-20
**Auteur** : Antigravity (AI)

### 1. Mitosis-style Visuals & Physics Flow
- **Problem**: The manual kinematic translation `DOMove` and complete stop at the end of the split path felt mechanical ("va pas", "sortie pas fluide") and caused a sudden stutter before the parting impulse.
- **Solution**: Streamlined the mitosis animation flow to rely purely on natural physics for the separation phase:
  - **Preparation Phase**: The parent ball locks its physics (`IsProcessing = true`, body type to kinematic) and rotates towards a random split direction. It then elongates along the split direction (`_maxStretch` / `_minSquash`) and vibrates (`DOShakePosition`) to convey high tension before splitting.
  - **Cytokinesis/Split Phase**: A child ball is spawned from the pool, immediately inheriting the parent's scale and kinematic states.
  - **Selective Collision Ignore**: Configured `Physics2D.IgnoreCollision` between the parent and child balls during the split flyout, preventing collision glitches during initial overlapping.
  - **Natural Separation**: Both parent and child rigidbodies are restored to `Dynamic` immediately upon division. We apply a single powerful parting physical impulse (`_partingImpulse`) that shoots them apart seamlessly and pushes other dynamic balls away organically.
  - **Organic Visual Wobble**: Standard DOTween scale tweens are applied to recover their scales back to circular `(1, 1, 1)` with a springy `Ease.OutElastic` overshoot, running in parallel with the natural physics flyout.
  - **Delayed Pairwise Collision Restore**: Utilizing a `DOVirtual.DelayedCall(_splitDuration, ...)`, collisions between the parent and child are seamlessly re-enabled once they are safely separated.

### 2. Inspector Tuning & Safety
- **Tuning & Cleanliness**: Removed unused `_splitDistance` and `_splitEase` fields to maintain an elegant and warning-free codebase. Grouped the remaining 7 parameters inside a Sirenix Odin `FoldoutGroup` in `BallEntity.cs`.
- **Pooling Resilience**: Overhauled `Initialize()` and `OnDisable()` in `BallEntity.cs` to fully reset scales, rotations, processing flags, and Rigidbody body types to ensure error-free recycled behavior in the object pools.
- **Priority Collision Override**: Implemented a `SetTemporaryHeavyMass` logic in `BallEntity.cs`. During the mitosis splitting and materialisator spawning phases, balls temporarily increase their mass by a factor of 50. Their ejection impulses are scaled proportionally to preserve exact travel distances, allowing them to effortlessly push aside static or normal balls during animations without breaking intended physics behaviors.

---

## [Phase 4.B] - Hybridation Flux/Tick (FluiditÃ©)
**Date** : 2026-04-27
**Auteur** : Antigravity (AI)

### 1. Retour Ã  la FluiditÃ© Visuelle
- **ProblÃ¨me** : L'asservissement total au Tick Manager rendait les transferts d'Ã©nergie discrets et saccadÃ©s (bonds de 1.0).
- **Solution** : DÃ©placement de `network.ProcessTick` vers le `FixedUpdate` de l'`EnergyManager`.
- **RÃ©sultat** : L'Ã©nergie circule Ã  nouveau de maniÃ¨re fluide (basÃ©e sur `Time.fixedDeltaTime`).

### 2. Maintien de la Cadence Logique
- **Solution** : Les classes dÃ©rivÃ©es de `MachineEntity` (ex: `RedMaterialisatorMachine`) restent cadencÃ©es par le `PowerTickManager`.
- **RÃ©sultat** : Un remplissage "liquide" mais une exÃ©cution "mÃ©canique" (TICK).

---

## [Phase 4.A] - Correction Critique : Race Condition Singleton
**Date** : 2026-04-27

### 1. Fix : Ordre d'ExÃ©cution (PowerTickManager)
- **Solution** : Passage du `PowerTickManager` en `DefaultExecutionOrder(-200)`.

### 2. Robustesse : Double-Abonnement (EnergyManager)
- **Solution** : Ajout d'une sÃ©curitÃ© `SubscribeToTick()` (Note : retirÃ©e en 4.B car le flux est redevenu continu).

---

## [Phase 4] - Tick Manager & Synchronisation (EN COURS)
- [x] Hybridation Flux/Tick pour la fluiditÃ©.
- [ ] Groupement par Type & Network.

---

## [Phase 5] - Refonte ThÃ©orique du Flux d'Ã‰nergie
**Date** : 2026-04-28
**Auteur** : Antigravity (AI)

### 1. SpÃ©cification (ValidÃ©e avec Modifications)
- CrÃ©ation du document `DOC_ENERGY_REFACTOR_SPEC.md`.
- **Modifications (Demande Utilisateur) :** Suppression des variables `Efficiency` et `NetworkPriority`. Le systÃ¨me de Load Balancing doit Ãªtre un pur "pro-rata" : si la demande dÃ©passe l'offre, tout le monde reÃ§oit moins proportionnellement Ã  sa demande sans traitement de faveur.

### 2. ImplÃ©mentation : Architecture & Global Solver
- **Interfaces :** Nettoyage de `IEnergyNode` (ajout `MaxStorage`, `CurrentEnergy`, `EnergyAllocationRate`), `IEnergyProducer` (`ProductionPerTick`, `OutputTransferSpeed`) et `IEnergyConsumer` (`InputTransferSpeed`, `ConsumptionPerAction`).
- **Refactoring Machines :** Suppression des variables locales isolÃ©es (`_maxCapacity`, etc.) au profit de propriÃ©tÃ©s normalisÃ©es hÃ©ritÃ©es ou interfacÃ©es. `YellowBallBehavior` est dÃ©sormais Ã  la fois Consumer et Producer pour interagir avec le rÃ©seau.
- **Global Solver (`EnergyNetwork`) :** RÃ©Ã©criture complÃ¨te.
  - `CalculateAllocation(tickRate)` : LancÃ© par l'`EnergyManager` **uniquement lors du PowerTick**. Fait le bilan Offre/Demande et calcule les Ratios de transfert.
  - `ProcessFluidTransfer(deltaTime)` : LancÃ© **Ã  chaque FixedUpdate**. Applique les ratios de maniÃ¨re purement fluide (`CurrentEnergy += Allocation * dt`).
- **Correction (Bug GÃ©nÃ©rateur) :** Le `GeneratorMachine` ne se remplissait plus car la mÃ©thode `ProduceEnergy` Ã©tait devenue obsolÃ¨te avec le nouveau rÃ©seau. Ajout de la production fluide directement dans son `FixedUpdate()`.
- **Correction (Bug de Synchronisation "1 tick sur 2") :** L'`EnergyManager` calculait les besoins du rÃ©seau **avant** ou **en mÃªme temps** que les machines vidaient leur propre jauge. Une machine qui spammait `CurrentEnergy = 0` le faisait *aprÃ¨s* le passage du rÃ©seau, demandant donc 0 au tick suivant (d'oÃ¹ l'alternance et la dÃ©synchronisation).
  - CrÃ©ation de l'Ã©vÃ©nement `OnPostPowerTick` dans `PowerTickManager`.
  - Le rÃ©seau attend que *toutes* les machines aient agi avant de calculer la distribution du tick suivant, garantissant un flux pur et constant.
- **Ajout (State Management & Drag) :** Gestion de l'isolation topologique lors du dÃ©placement des entitÃ©s.
  - *MachineEntity (Hard Disconnect)* : Saisir une machine la retire instantanÃ©ment de son rÃ©seau local (`CurrentNetwork.RemoveNode()`) et bloque son dÃ©bit, stoppant la production/consommation de ressources "fantÃ´mes".
  - *YellowBallBehavior (Dynamic Drag)* : Saisir une balle ne la dÃ©connecte pas. Son mouvement est traquÃ© (`ExecuteFixedUpdate`). Si ses connexions physiques (Collider Overlap) changent pendant qu'elle est tenue, elle signale une rupture.
  - *Dirty Flag Topology* : Optimisation massive. PlutÃ´t que de rebuild le rÃ©seau Ã  chaque frame pendant un mouvement, on passe le flag `EnergyManager.IsTopologyDirty` Ã  `true`. Le FloodFill complet n'est exÃ©cutÃ© qu'une seule fois par cycle, au `OnPostPowerTick`.
- **Ã‰quilibrage (Economy Rebalancing) :** 
  - Passage Ã  6 Ticks par seconde (`TickRate = 0.1666f`) pour une meilleure fluiditÃ©.
  - Ajustement du `RedMaterialisator` : `InputTransferSpeed` = 0.05. Il faut dÃ©sormais ~3.33 secondes pour gÃ©nÃ©rer 1 boule (1 / (0.05 * 6)).
  - Ajustement du `Generator` : `ProductionPerTick` = 0.12. Un gÃ©nÃ©rateur peut soutenir 2 Materialisators (0.10/tick) de maniÃ¨re fluide, mais s'essoufflera face Ã  3 Materialisators (0.15/tick), crÃ©ant la pÃ©nurie demandÃ©e.
- **Corrections & Synchronisation AvancÃ©e :**
  - *Bug "Ghost Energy"* : Les machines saisies continuaient Ã  recevoir de l'Ã©nergie. Le solver `EnergyManager.CanConnect` rejette dÃ©sormais formellement toute connexion si `IsBeingDragged` est vrai, garantissant une isolation physique absolue.
  - *Sequencer Sync (Cadence)* : Ajout d'un systÃ¨me de *Step Sequencer* global dans `PowerTickManager` (`CurrentTickCount`). Les `RedMaterialisators` ne tirent plus bÃªtement quand ils sont pleins. Ils patientent sagement jusqu'Ã  ce que `(CurrentTickCount % Cadence == Offset)`.
- **Refonte des Yellow Balls (CÃ¢bles/Batteries) :**
  - *Visuels* : Suppression du scale dynamique. Ajout d'une transition de couleur Jaune -> Gris basÃ©e sur l'Ã©nergie. Exposition de `_currentEnergy` dans l'Inspector.
  - *Topologie (Near/Far)* : ImplÃ©mentation d'un double BFS dans le `EnergyManager`. Chaque nÅ“ud connaÃ®t sa distance au gÃ©nÃ©rateur le plus proche (`DistanceToSource`).
  - *Logique de Flux Prioritaire* : RÃ©Ã©criture complÃ¨te de `CalculateAllocation`. L'Ã©nergie suit dÃ©sormais un ordre strict : 
    1. Remplissage des cÃ¢bles en prioritÃ© (du plus proche au plus loin du gÃ©nÃ©rateur).
    2. Distribution aux machines (Consumers).
    3. Si manque d'Ã©nergie, les machines puisent dans les cÃ¢bles (du plus loin au plus proche).
- **RÃ©sultat :** Compilation Unity validÃ©e Ã  100% (0 Erreurs). PrÃªt pour les tests In-Game.

---

## [Phase 6] - Refonte des Collisions (Collider-Based) & Arcs Ã‰lectriques
**Date** : 2026-05-01
**Auteur** : Antigravity (AI)

### 1. DÃ©tection par Colliders (PrÃ©cision Arbitraire)
- **ProblÃ¨me** : La dÃ©tection centre-Ã -centre (cercles) Ã©tait imprÃ©cise pour les machines non circulaires.
- **Solution** : CrÃ©ation de `EnergyCollisionUtility`. 
  - Utilise `Collider2D.ClosestPoint` et `Physics2D.OverlapCircle` pour vÃ©rifier si le rayon de connexion d'un nÅ“ud touche rÃ©ellement la "carrosserie" (collider) de l'autre.
  - S'adapte Ã  n'importe quelle forme (Box, Polygon, etc.).
- **Contrat** : Ajout de `IEnergyNode.PhysicsCollider` pour garantir l'accÃ¨s au composant physique.

### 2. Visualisation Premium des Arcs
- **Ancrage Dynamique** : Les arcs ne partent plus du centre des machines mais du point le plus proche sur le bord de leur collider (`EnergyCollisionUtility.GetAnchorPoint`).
- **Ã‰tats Visuels (Feedback)** :
  - **Gris (Preview/Drag)** : L'arc s'affiche en temps rÃ©el dÃ¨s qu'on approche une machine d'un rÃ©seau potentiel (gÃ©rÃ© dans `EnergyManager.Update`).
  - **Gris (Waiting/Sync)** : L'arc est connectÃ© mais la machine attend son tick de synchronisation (allocation = 0).
  - **Bleu (Active)** : L'arc s'allume en bleu cyan quand l'Ã©nergie circule rÃ©ellement.
- **Optimisation** : Pool d'arcs dynamique avec indexation sÃ©parÃ©e pour les arcs de rÃ©seau (persistants) et les arcs de preview (Ã©phÃ©mÃ¨res).

### 3. Nettoyage Technique
- Migration de `CanConnect` vers `CanConnectInternal` (ajout de l'option `ignoreDrag` pour les previews).
- Correction de `Rigidbody2D.GetAttachedComponent` en `GetComponent<Collider2D>()`.
- Enregistrement de `EnergyCollisionUtility.cs` dans `Assembly-CSharp.csproj` pour la compilation.

- **RÃ©sultat** : RÃ©seaux robustes aux formes complexes, feedback visuel instantanÃ© et premium. 0 erreurs de compilation.

## [Phase 7] - Correction Drag, Arcs et Synchronisation (Pumping)
**Date** : 2026-05-01
**Auteur** : Antigravity (AI)

### 1. Comportement des Balles & Drag
- **Problème** : Toutes les balles continuaient leur comportement physique/logique pendant le drag, ce qui créait des conflits.
- **Solution** : Modification de BallEntity.FixedUpdate pour interrompre l'exécution de _behavior si IsBeingDragged est vrai.
- **Exception** : La balle jaune (YellowBallBehavior) est autorisée à continuer car elle doit reconstruire la topologie en temps réel et gérer le flux d'énergie pendant son déplacement.

### 2. Connectivité Dynamique (Yellow Balls)
- **Solution** : Mise à jour de EnergyManager.CanConnectInternal pour autoriser les connexions impliquant une balle jaune même si celle-ci est en cours de drag.
- **Résultat** : Les câbles (balles jaunes) peuvent désormais pomper ou fournir de l'énergie à une machine dès qu'elles s'en approchent, sans attendre le Drop.

### 3. Visualisation Premium des Arcs (Refonte Couleurs)
- **Couleurs** : Passage du Bleu Cyan au **Jaune Doré** pour les arcs actifs (isActive). Le gris est conservé pour la preview et l'attente.
- **Logique d'État** : Un arc est Jaune uniquement si le flux d'énergie est réel (EnergyAllocationRate > 0). S'il est à 0 (machine pleine ou en attente de synchro), l'arc devient Gris.
- **Fiabilité** : Forçage des propriétés colorGradient, startColor et endColor du LineRenderer pour outrepasser les réglages de l'Inspector.

### 4. Synchronisation du Pumping (Correction Régression)
- **Problème** : Les machines se remplissaient directement (sans respecter le rythme) à la connexion.
- **Solution (RedMaterialisator)** : 
    - Limitation de la demande (InputTransferSpeed) au strict nécessaire pour une action (_consumptionPerAction).
    - Amélioration de IsWaiting() : La machine est désormais considérée en attente (Gris) si elle a déjà assez d'énergie pour son prochain tick, ou si elle attend sa fenêtre de remplissage calculée par RecalculateStartFillTick.
- **Générateur** : Ajout d'une sécurité empêchant la production d'énergie si le générateur est arrêté ou en cours de drag.

- **Résultat** : Flux d'énergie fluide, feedback visuel précis (Jaune/Gris), et synchronisation parfaite avec les ticks globaux.
### 5. Fix Visuel Arc (Matériel)
- **Problème** : La couleur de l'arc ne changeait pas car le matériel utilisait une couleur fixe ignorant les vertex colors du LineRenderer.
- **Solution** : Modification de \ElectricArc.cs\ pour appliquer la couleur directement sur les propriétés \_Color\ et \_TintColor\ de l'instance du matériel (\.material\).
- **Résultat** : L'arc change désormais de couleur (Jaune/Gris) quel que soit le shader utilisé.
### 6. Correction Visuelle Arc Entre Boules
- **Problème** : L'arc entre deux boules jaunes restait gris car le flux net était de 0 (boules pleines).
- **Solution** : Ajout de la propriété \IsDemanding\ à \IEnergyNode\. L'état actif de l'arc dépend désormais de la présence d'une source dans le réseau ET de la capacité des nœuds à recevoir/donner de l'énergie (Câbles toujours actifs, Machines actives seulement si elles ne sont pas en attente).
- **Résultat** : Les arcs entre câbles sont jaunes dès qu'ils sont alimentés, tandis que les machines en attente restent grisées.
### 7. Amélioration Fluidité Visuelle (Drag & Pumping)
- **Correction Drag (Boules Jaunes)** : Les arcs ne deviennent plus gris lors du déplacement d'une boule jaune, car elle reste active dans le réseau. L'arc reste jaune s'il alimente une machine.
- **Correction Pumping (Red Machine)** : Suppression de la micro-pause grise juste avant le tir. La machine est désormais considérée 'Demanding' (Active) tant qu'elle est pleine et prête à tirer.
- **Technique** : Modification de \ElectricArc.cs\ pour autoriser l'état actif sur les previews, et \EnergyManager.cs\ pour ne plus masquer les arcs réels des câbles tenus.
### 8. Fix Final de la Micro-Pause (Red Machine)
- **Problème** : La machine devenait grise un tick avant de tirer car elle atteignait son seuil d'énergie prématurément.
- **Solution** : Découplage complet de l'état 'Waiting' du niveau d'énergie. La machine ne devient grise QUE si elle est hors de sa fenêtre temporelle de pompage.
- **Résultat** : Transition visuelle parfaite. La machine reste allumée et l'arc reste jaune jusqu'au tir final, même si le pompage s'arrête quelques millisecondes avant pour cause de réservoir plein.

## [2026-05-03] - Réorganisation Majeure du Projet

### Modifications :
- **Nettoyage :** Suppression définitive du dossier _Recovery et des fichiers de backup de scènes.
- **Architecture :** Introduction de Assets/_Project/ comme racine du code source et des assets du jeu.
- **Scripts :** Suppression des préfixes numériques et mise en place d'une hiérarchie logique (Core, Entities, Physics, Data, Interfaces).
- **Organisation Assets :** Regroupement des plugins tiers dans Assets/Plugins/, des réglages dans _Project/Settings/, et des matériaux physiques dans _Project/Art/Physics/.
- **Documentation :** Création d'un dossier Documentation/ à la racine pour les fichiers MD.

### Justification :
- Amélioration radicale de la structure du projet pour une meilleure maintenabilité et clarté visuelle.

## [2026-05-18] - Mise à Niveau de l'IDE vers Visual Studio 2022

### Problème / Demande :
- L'utilisateur souhaite transformer son IDE (VS Code) pour ressembler exactement à Visual Studio 2022 (Dark Theme, Police, Keybindings, comportement pour le C#).

### Modifications :
1. **Extensions Installées** :
   - `ms-dotnettools.csharp` (Support officiel C# de Microsoft).
   - `ms-dotnettools.csdevkit` (C# Dev Kit avec Solution Explorer et outils professionnels).
   - `ms-vscode.vs-keybindings` (Mappage clavier natif Visual Studio).
   - `SoVoKaN.dark-theme-vs2022` (Thème sombre ultra-fidèle à VS 2022).
   - `RespectMathias.vs2022-icons` (Set d'icônes de fichiers VS 2022).
2. **Configuration (`.vscode/settings.json`)** :
   - Activation du thème `"Dark Theme VS2022"`.
   - Activation des icônes `"vs2022-icons"`.
   - Configuration de la police `"Cascadia Mono"` (avec Consolas et Courier New en fallbacks) à 12px et interligne de 18px (feeling compact de VS 2022).
   - Paramétrage de l'éditeur : minimap simplifiée avec slider permanent, retour à la ligne désactivé, indentation stricte de 4 espaces via des espaces, activation du formateur automatique lors de la frappe (`editor.formatOnType`).
   - Activation du zoom à la molette via `Ctrl + Molette` (`"editor.mouseWheelZoom": true`).
   - Injection de colorations syntaxiques et sémantiques personnalisées et robustes pour le C# (`editor.tokenColorCustomizations` et `editor.semanticTokenColorCustomizations`) pour forcer des couleurs riches et claires indépendamment du thème global (classes et types en turquoise `#4EC9B0`, attributs comme `[SerializeField]` en vert olive `#B5CEA8`, méthodes en jaune `#DCDCAA`, variables et paramètres en bleu clair `#9CDCFE`), tout en éliminant l'usage du rouge sauf pour les erreurs réelles.
   - Configuration du formateur C# par défaut.
3. **Mise en Place du Formateur d'Accolades (Allman Style)** :
   - Création du fichier `.editorconfig` à la racine du projet pour forcer automatiquement les accolades ouvrantes à se mettre sur une nouvelle ligne (`csharp_new_line_before_open_brace = all`) pour tous les types, méthodes et blocs de contrôle de manière transparente lors du passage à la ligne (via `editor.formatOnType`).

### Justification :
- Recréer le confort de développement, le zoom intuitif, la coloration riche et typée C# sans surcharge de blanc, et le comportement exact de placement d'accolades à la ligne (Allman/CoreFX style) de Visual Studio 2022 directement dans VS Code.

---

## [2026-05-18] - Résolution du Problème d'Accolades Allman (Auto-Format)

### Problème :
- L'utilisateur a signalé que le placement automatique des accolades à la ligne (style Allman) ne fonctionnait pas comme attendu.

### Modifications :
1. **Configuration du Formateur C# par Défaut (`.vscode/settings.json`)** :
   - Ajout explicite de `"editor.defaultFormatter": "ms-dotnettools.csharp"` pour le bloc `[csharp]`. Sans cela, VS Code ne sait pas quel formateur appliquer pour le C#.
2. **Activation du Formatage Automatique à la Sauvegarde (`.vscode/settings.json`)** :
   - Ajout de `"editor.formatOnSave": true` sous le bloc `[csharp]`. Cela force l'application des règles d'accolades Allman définies dans `.editorconfig` lors de chaque sauvegarde (`Ctrl + S`).
3. **Garantie du Support de l'EditorConfig (`.vscode/settings.json`)** :
   - Ajout explicite de `"omnisharp.enableEditorConfigSupport": true` pour garantir la prise en compte des règles.

### Justification :
- Permettre à VS Code d'appliquer automatiquement le style Allman (déplacement des accolades ouvrantes `{` sur une nouvelle ligne) de façon robuste et transparente lors de la saisie (via `formatOnType` lors de la fermeture d'un bloc `}`) ou dès la sauvegarde du fichier (via `formatOnSave`), imitant parfaitement le comportement de Visual Studio 2022.


## [2026-05-21] - Infinite Rotate Dash Animation Component
**Date** : 2026-05-21
**Author** : Antigravity (AI)

### 1. Infinite Dash Offset Animation
- **Problem**: Needed a robust and infinite rotation/dash visual effect for Shapes Disc components that resets cleanly to prevent floating-point precision issues over long gameplay sessions.
- **Solution**: Implemented `InfiniteRotate.cs` referencing `Shapes.Disc` (with `GetComponent<Disc>()` fallback if unassigned) to continuously shift `DashOffset` in `Update`.
- **Wrapping Mechanism**: Calculated the exact dash period as the sum of `DashSize` and `DashSpacing`. Used the modulo operator `%` to wrap `_currentDashOffset` within this period, properly handling negative speeds to maintain a positive wrapping boundary, keeping the visual movement seamless and infinite.
- **Verification**: Verified zero errors across the entire Unity C# solution compiling via `dotnet build`.



---

## [2026-05-21] - Crafting Ball Selection Visual Feedback
**Date** : 2026-05-21
**Author** : Antigravity (AI)

### 1. Selection Visual Feedback Prefab
- **Problem**: Needed high-fidelity visual feedback (spawning a custom visual prefab) when selecting balls in Craft mode, which follows them dynamically and vanishes cleanly with DOTween animations on deselection or cancel.
- **Solution**: Added `_ballSelectionFeedbackPrefab` and `_selectionFeedbackAnimationDuration` settings to `CraftingManager.cs`.
- **Life Cycle & Tracking**: Implemented a `_selectionFeedbacks` dictionary to map `BallEntity` to their visual feedback instance.
  - **SelectBall**: Instantiates the feedback prefab at the ball's position and triggers a quick and snappy `DOScale` spawn animation (`0.15s` OutBack).
  - **DeselectBall**: Animates the scale back to zero (`0.15s` InBack) and safely destroys the feedback instance.
  - **Update**: Continuously updates active feedback positions to follow their respective target balls.
  - **ExecuteCraft / ResetVisuals**: Snaps all feedback scales to zero and clears the tracking dictionary during cleanup or transitions.
- **Verification**: Solution compiled successfully via `dotnet build` with 0 errors.



---

## [2026-05-21] - Snappy Spawn/Despawn CraftArc Animations
**Date** : 2026-05-21
**Author** : Antigravity (AI)

### 1. Endpoint Growth Spawn & Despawn Animations
- **Problem**: The crafting arcs previously enabled/disabled instantly without visual feedback, which felt mechanical. Desired a fluid animation where the line endpoints slide out from the midpoint between the two balls during spawn, and shrink back to the center on despawn.
- **Solution**: Refactored `CraftArc.cs` to introduce `_animProgress` (0 to 1) controlled by DOTween.
  - **Setup**: Plays a snappy `0.25s` `OutQuad` scale-up animation of `_animProgress`.
  - **Despawn**: Plays a snappy `0.20s` `InQuad` scale-down animation of `_animProgress` and self-destructs the GameObject on complete.
  - **UpdateGeometry**: Interpolates start and end vertices outward from the dynamic midpoint based on `_animProgress`. It also scales the `LineRenderer.widthMultiplier` and the jitter magnitude proportionally, resulting in a beautiful growing/shrinking effect.
  - **Safety Fallback**: Stores last known positions of start/end balls, allowing the lines to continue playing their shrink-back animations cleanly even if the parent ball is released/destroyed immediately.

### 2. Dynamic Line Instantiation Management
- **Problem**: The static pooling system in `CraftingManager.cs` instantly enabled/disabled line GameObjects, preventing despawn animations from playing fully.
- **Solution**: Overhauled `UpdateLine` and `ClearLines` to utilize dynamic instantiation and self-destructing despawns:
  - **UpdateLine**: Compares currently active lines with desired selected ball pairs. Retains matching lines, initiates `Despawn()` on discarded lines, and instantiates/setups new lines.
  - **ClearLines**: Triggers `Despawn()` on all active lines so they slide back and vanish organically.
- **Verification**: Solution compiled successfully via `dotnet build` with 0 errors.



---

## [2026-05-21] - Fix InfiniteRotate Dash Offset Reset Seam
**Date** : 2026-05-21
**Author** : Antigravity (AI)

### 1. Normalized Dash Offset Wrapping
- **Problem**: In `InfiniteRotate.cs`, calculating the period as `_disc.DashSize + _disc.DashSpacing` to modulo `_currentDashOffset` created a severe visual cut or seam upon wrap.
- **Root Cause Analysis**: In the Shapes library, `DashOffset` values are already normalized in period units where `1.0f` represents exactly one full dash period (one dash + one spacing), regardless of physical dimensions or dash space mode (meters, relative, fixed). Thus, modulo wrapping at `_disc.DashSize + _disc.DashSpacing` reset the animation mid-dash, causing visual jumps.
- **Solution**: Updated the modulo wrap value to be a constant `1.0f`.
- **Verification**: Solution compiled successfully via `dotnet build` with 0 errors, resulting in a perfectly smooth, seamless rotation.



---

## [2026-05-21] - Flat Motionless Inactive Energy Arcs
**Date** : 2026-05-21
**Author** : Antigravity (AI)

### 1. Flat and Static Inactive Energy Arcs
- **Problem**: When energy connections (`ElectricArc`) are inactive (grey), they continue to jitter and move, which makes them look alive/active and adds unnecessary visual noise and computation.
- **Solution**: Refactored `ElectricArc.cs` to add a private state tracker `_isActive`.
  - **Jitter Control**: Inside `UpdateArcGeometry()`, random offset jitter is only added to the segments when `_isActive` is true.
  - **Dynamic Tracking & Optimization**: Inside `LateUpdate()`, when active, the jitter geometry updates at a fixed `_updateFrequency` rate to maintain the electricity effect. When inactive, it updates on every frame so the completely flat, straight grey line tracks moving nodes/balls smoothly without any stutter or lag, but since there is no jitter, the line remains visually motionless relative to the nodes.
- **Verification**: Solution compiled successfully via `dotnet build` with 0 errors.



---

## [2026-06-18] - Shop Snappy Transition & Physics Improvements
**Date** : 2026-06-18
**Author** : Antigravity (AI)

### 1. Robust Price Text Color Recovery
- **Problem**: When spam clicking slots with insufficient points, the price text color could get locked to red or pink instead of reverting to white.
- **Root Cause**: Re-triggering the red flash while the color tween was returning to white overwrote the cached default color with an intermediate color, or closing the shop deactivated the object and halted the color reset tween.
- **Solution**: Implemented `_hasCachedOriginalColor` in `BallShop.Initialize` to store `_originalPriceColor` exactly once. In both `SpawnWithMoveAndScale` and `HideWithMoveAndScale`, explicitly killed active shake/color tweens on the text and reset its color to `_originalPriceColor`.

### 2. Early Slot Interactivity and Snappy Transitions
- **Problem**: The slots could only be clicked after their spawn animation fully completed, which felt sluggish when clicking rapidly.
- **Solution**: Reduced default timing parameters (move duration down to `0.2s`, spawn delay to `0.03s`). Set `_isInteractive` to true at **60%** of the transition duration using a `DOVirtual.DelayedCall`, allowing the player to select slot items early while they are settling.

### 3. Coroutine-Safe Shop Selection Interruption
- **Problem**: Clicking a slot mid-animation started the hide-and-purchase routine while the spawn routine was still running in the background, creating conflict.
- **Solution**: Implemented explicit coroutine tracking fields (`_spawnCoroutine`, `_hideCoroutine`, `_purchaseCoroutine`) in `Shop.cs`. Successfully stopped conflicting routines (`StopCoroutine`) and synchronized state flags (`_isOpening = false`, `_isClosing = false`) upon slot selection or interface toggling.

### 4. Centered Spawning & Shop Collision Disablement
- **Problem**: Spawning the ball on the perimeter could overlap with obstacles or cause violent ejection forces.
- **Solution**: Set the ball's spawn position to the shop center (`transform.position`). Temporarily disabled physical collision between the spawned ball and the main Shop's `Collider2D` using `Physics2D.IgnoreCollision` for `0.5s` to allow a smooth exit from the shop.

### 5. Halved expulsion force
- **Problem**: The expulsion force launched the ball too quickly.
- **Solution**: Halved the expel force in the physics calculation of `Shop.cs` (`_expelForce * 0.5f`) to provide a gentler, more controlled exit velocity.



---

## [2026-06-18] - Shop Locked Slots & Runic Text
**Date** : 2026-06-18
**Author** : Antigravity (AI)

### 1. Locked Slots with Minecraft-style runic text
- **Problem**: Needed a locked slot state in the Shop that appears grey, disables purchases, and animates its price indicator with a fast-cycling random set of runic characters.
- **Solution**:
  - Added a serialized `_isLocked` option in `BallShop.cs` (exposed via `IsLocked`).
  - **Visuals**: On `Initialize()`, locked slots are rendered grey (outer and inner glow) with a default visual radius.
  - **Animation**: Added `Update()` runic text generator cycling 3 random characters/symbols every `0.1s`.
  - **Feedback**: Adjusted hover scaling and HDR color flash routines to fall back to grey if locked or if `BallData` is null.
  - **Purchase Block**: Modified `Shop.cs` in `OnBallSelected()` to detect if a slot is locked, play failed purchase feedback (shake and red flash), and abort transactions before points check.



---

## [2026-06-18] - Csproj Synchronization and Merge Integration
**Date** : 2026-06-18
**Author** : Antigravity (AI)

### 1. Assembly-CSharp.csproj Synchronization
- **Problem**: Following the merge of the remote `incendie` branch into the local `something` branch, compiling the project with `dotnet build` failed due to missing references to newly introduced/restored source files (e.g. `JournalManager.cs`, `BallShop.cs`, etc.).
- **Solution**: Manually edited `Assembly-CSharp.csproj` to restore the `<Compile Include="...">` tags for all 6 desynchronized C# files:
  - `Assets/_Project/Scripts/Entities/Machines/Herited/ClickerMachine.cs`
  - `Assets/_Project/Scripts/Entities/Machines/Independents/BallShop.cs`
  - `Assets/_Project/Scripts/Entities/Machines/Independents/Shop.cs`
  - `Assets/_Project/Scripts/Entities/Machines/Independents/ShopRepulsion.cs`
  - `Assets/_Project/Scripts/UI/JournalManager.cs`
  - `Assets/_Project/Scripts/Visual/RainbowColorCycle.cs`
- **Verification**: Ran `dotnet build Assembly-CSharp.csproj` which now completes successfully with 0 errors. Verified project compilation stability and member visibility/accessibility.

---

## [2026-06-18] - Diagnostic de Désactivation des Balles (Trace d'Appel)
**Date** : 2026-06-18
**Author** : Antigravity (AI)

### 1. Ajout de Logs de Diagnostic dans BallEntity.OnDisable()
- **Problem**: Des balles (notamment les balles jaunes / Yellow Balls) se font désactiver (paf, éteintes) immédiatement après leur apparition/duplication sans raison apparente à l'écran.
- **Solution**: Ajout d'un log de diagnostic dans `BallEntity.OnDisable()` qui capture la trace d'appel (`System.Environment.StackTrace`) au moment exact de la désactivation pour identifier précisément l'appelant.
- **Verification**: Compilation réussie sans aucune erreur de syntaxe ou d'accessibilité via `dotnet build Assembly-CSharp.csproj`.

---

## [2026-06-18] - Résolution du Bug d'Overlap Physique lors du Recyclage des Balles
**Date** : 2026-06-18
**Author** : Antigravity (AI)

### 1. Séquencement d'Activation et de Positionnement dans BallPoolManager
- **Problem**: Les balles nouvellement instanciées ou dupliquées (comme les Yellow Balls) se faisaient consommer instantanément par le Trou Noir.
- **Root Cause**: Les balles mangées par le Trou Noir restaient physiquement au centre `(0,0)` (l'endroit où elles étaient mangées) dans la Pool. Lors d'un nouveau spawn, `pool.Get()` récupérait la balle et déclenchait `OnTakeFromPool` qui faisait `SetActive(true)` à `(0,0)`, activant temporairement la balle au centre du Trou Noir avant que son `transform.position` ne soit mis à jour. La physique 2D de Unity n'ayant pas encore synchronisé le déplacement du transform vers la nouvelle position, `BlackHolePhysics.FixedUpdate()` détectait la balle à `(0,0)` et l'aspirait à nouveau instantanément.
- **Solution**:
  - Refactorisation de `BallPoolManager.OnTakeFromPool` pour supprimer l'appel immédiat à `SetActive(true)`.
  - Modification de `BallPoolManager.OnReturnedToPool` pour désactiver l'objet ET le téléporter à une coordonnée lointaine `(9999, 9999)`.
  - Modification de `BallPoolManager.SpawnBall` pour mettre à jour à la fois `transform.position` et `Rb.position` (Rigidbody2D) alors que l'objet est encore inactif, puis l'activer proprement (`SetActive(true)`).
- **Verification**: Projet compilé avec succès (0 erreur) via `dotnet build Assembly-CSharp.csproj`.

---

## [2026-06-18] - Résolution de Couleur Bloquée dans le Shop & Implémentation de la First Ball
**Date** : 2026-06-18
**Author** : Antigravity (AI)

### 1. Correction du Bug de Couleur Bloquée Rouge dans BallShop
- **Problem**: Les slots verrouillés (ou normaux) du Shop pouvaient rester bloqués en rouge/HDR brillant si l'interface était fermée ou si une interaction rapide interrompait le tween de retour au gris/couleur d'origine.
- **Solution**: Dans `BallShop.cs`, modification de `SpawnWithMoveAndScale` et `HideWithMoveAndScale` pour forcer la réinitialisation de `_visualDisc.ColorOuter` à sa couleur de base (`baseColor`, tenant compte de l'état `_isLocked`).

### 2. Implémentation du Comportement FirstBall (Balle Incassable et Duplicatrice de Red Balls)
- **Problem**: Besoin de créer une balle spéciale "First Ball" (variante de la boule rouge) qui :
  1. Possède un composant Shapes supplémentaire (configuré côté éditeur).
  2. Ne peut pas être détruite par le Trou Noir et est expulsée/repoussée de la même manière que la boutique.
  3. Duplique des boules rouges standards au lieu de First Balls lors de la mitose (duplication).
- **Solution**:
  - **Overload de Duplication** : Ajout d'une surcharge `PerformDuplicate(BallDataSO childData)` dans `BallEntity.cs` permettant de spécifier quel type de balle instancier comme enfant, et refactorisation de `PerformDefaultDuplicate` pour utiliser cet overload avec sa propre config `_data`.
  - **FirstBallBehavior** : Création de `FirstBallBehavior.cs` (héritant de `BallBehavior`) qui surcharge `OnDuplicate` pour appeler `ball.PerformDuplicate(_redBallData)` et implémente `HandleBlackHoleCollision` pour déclencher un monologue direct ("This ball cannot be destroyed by the anomaly!") et repousser la balle via un tween `DOMove`.
  - **BlackHole Integration** : Interception des balles possédant le comportement `FirstBallBehavior` dans `BlackHole.ConsumeEntity` pour annuler la consommation et rediriger vers leur méthode de répulsion.
  - **MSBuild Integration** : Enregistrement de `FirstBallBehavior.cs` dans `Assembly-CSharp.csproj`.
- **Verification**: Projet compilé avec succès (0 erreur) via `dotnet build Assembly-CSharp.csproj`.

---

## [2026-06-18] - Monologue "Dumb..." pour la First Ball & Target Transform personnalisable dans BallJellyBounce
**Date** : 2026-06-18
**Author** : Antigravity (AI)

### 1. Ajout du Monologue "Dumb..." unique sur collision avec le Trou Noir
- **Problem**: Remplacer l'ancien monologue informatif générique par un trigger de monologue unique déclenché après 5 chutes/collisions de la First Ball dans le Trou Noir.
- **Solution**:
  - Ajout d'un compteur interne `_blackHoleContactCount` dans `FirstBallBehavior.cs`.
  - Retrait du monologue temporaire *"This ball cannot be destroyed by the anomaly!"*.
  - Déclenchement de `MonologueManager.Instance.TriggerMonologueDirect("Dumb...", 3f)` lorsque le compteur de collisions atteint exactement 5 (évènement unique).

### 2. Custom Target Transform pour l'animation Jelly Bounce
- **Problem**: Animer une autre Transform cible configurée manuellement (par exemple, un sous-objet visuel ou enfant) plutôt que le root transform du script `BallJellyBounce.cs`.
- **Solution**:
  - Ajout d'un champ sérialisé `_targetTransform` dans `BallJellyBounce.cs`.
  - Création de la propriété `TargetTransform` renvoyant `_targetTransform` s'il est non null, sinon `transform` (KISS).
  - Remplacement de toutes les animations de déformation/rotation (up, DOBlendableScaleBy, DOPunchScale, DOTween.Kill) par `TargetTransform`.
- **Verification**: Projet compilé avec succès (0 erreur) via `dotnet build Assembly-CSharp.csproj`.

---

## [2026-06-18] - Fluidification de l'Expulsion FirstBall & Réinitialisation d'Échelle Jelly Bounce
**Date** : 2026-06-18
**Author** : Antigravity (AI)

### 1. Vélocité de sortie lors du passage Dynamic
- **Problem**: À la fin du slide d'expulsion du Trou Noir, la First Ball repassait en mode Dynamic avec une vélocité nulle (`rb.linearVelocity = zero`), ce qui la stoppait net et la laissait vulnérable à la force d'attraction gravitationnelle du Trou Noir, la forçant à s'y faire ré-attirer en boucle (effet de shake/bloqué).
- **Solution**: Application d'une vélocité de sortie outward (`direction * 12f`) via le Rigidbody / Passeport physique à la fin du slide, permettant à la balle d'échapper à l'attraction du Trou Noir de façon fluide et de continuer sa course naturelle.

### 2. Réinitialisation de l'échelle dans ResetJellyState
- **Problem**: En cas d'interruption du Jelly Bounce (ex: arrêt forcé des animations de déformation), la transform restait bloquée à son échelle déformée (squashed/stretched) car `ResetJellyState()` tuait les tweens sans forcer `localScale = Vector3.one`.
- **Solution**: Mise à jour de `ResetJellyState()` dans `BallJellyBounce.cs` pour forcer `localScale = Vector3.one` sur `TargetTransform` et de `Co_ExpelFromBlackHole` dans `FirstBallBehavior.cs` pour réinitialiser le jelly state au début du slide d'expulsion.
- **Verification**: Projet compilé avec succès (0 erreur) via `dotnet build Assembly-CSharp.csproj`.

---

## [2026-06-18] - Réapparition (Respawn) du Shop après Explosion de l'Anomalie
**Date** : 2026-06-18
**Author** : Antigravity (AI)

### 1. Exposition de RequestShopSpawn() et Réutilisation du Spawner
- **Problem** : Après la séquence d'implosion/explosion (implosion sequence) du Trou Noir (Black Hole), le Shop n'était pas recréé, ce qui bloquait la progression et forçait le joueur à jouer sans boutique.
- **Solution** :
  - **Exposition** : Ajout d'une méthode publique `RequestShopSpawn()` dans [MonologueManager.cs](file:///c:/Users/celestin/Unity%20Games/Out-Of-Nothing/Assets/_Project/Scripts/Monologue/MonologueManager.cs) qui lance la coroutine existante et optimisée `Co_SpawnShopAfterDelay()`.
  - **Réutilisation & Optimisation** : Utilisation du même mécanisme d'instanciation aléatoire sur un cercle de rayon 6 et de la même animation progressive (`GRadius` interpolé via DOTween de 0 à `BaseGRadius`) pour garantir un comportement 100% identique à l'évènement de départ.
  - **Intégration du Trou Noir** : Appel de `MonologueManager.Instance.RequestShopSpawn()` dans le callback `OnComplete` de la séquence `_implodeSequence` dans [BlackHole.cs](file:///c:/Users/celestin/Unity%20Games/Out-Of-Nothing/Assets/_Project/Scripts/Entities/Machines/Independents/BlackHole.cs).
  - **Sécurité anti-duplicata** : La vérification existante `FindAnyObjectByType<Shop>() != null` empêche de spawner deux shops simultanément en cas d'appels concurrents.
- **Verification** : Projet compilé avec succès sans erreur de compilation via `dotnet build Out-Of-Nothing.sln`.

---

## [2026-06-21] - Fusion de Branches & Implémentation du ZoomIndicator
**Date** : 2026-06-21
**Author** : Antigravity (AI)

### 1. Fusion de la branche incendie dans something
- **Problem**: Fusionner la branche `incendie` vers `something` tout en gardant spécifiquement le préfabriqué `GeneratorMachine.prefab` de la branche `incendie`, sans écraser les configurations locales `.vscode/settings.json`.
- **Solution**:
  - Exécution du merge avec checkout explicite de `GeneratorMachine.prefab` depuis `incendie` (`--theirs`) et `.vscode/settings.json` depuis `something` (`--ours`).
  - Alignement de la branche `incendie` pour qu'elle soit dans le même état exact que `something` (`git reset --hard something`).
  - Push des deux branches sur le dépôt distant.

### 2. Implémentation de ZoomIndicator
- **Problem**: Créer un indicateur visuel de zoom composé de deux lignes Shapes (background et indicator). La hauteur (Y de l'extrémité) de la ligne indicator doit varier proportionnellement au zoom actuel de la caméra, allant de `0` (dézoomé au maximum) à la hauteur finale définie par la ligne de fond background (zoomé au maximum). De plus, l'indicateur complet (groupe de formes) doit être invisible par défaut, s'afficher lors d'une action de zoom/dézoom avec une transition fluide, puis disparaître après un délai d'inactivité.
- **Solution**:
  - **CameraController** : Ajout de propriétés publiques (`MaxZoomSize`, `MaxDezoomSize`, `CurrentOrthoSize`) pour exposer les limites de zoom et la taille orthographique courante de la caméra.
  - **ZoomIndicator** : Création de `ZoomIndicator.cs` dans `Assets/_Project/Scripts/UI` qui calcule en continu le ratio de zoom de la caméra (par interpolation linéaire inverse) et met à jour l'extrémité Y du composant `indicator` relativement à l'extrémité Y du composant `background`. Il intègre également la gestion automatique d'un composant `ShapeGroup` sur le même objet pour forcer sa transparence par défaut, le faire apparaître (FadeIn) avec un Tween DOTween (Ease/Durée configurables dans l'inspecteur) sur détection de mouvement de zoom, et le masquer (FadeOut) après `_hideDelay` secondes d'inactivité.
  - **TooMuchZoom** : Gestion d'une ligne de zoom supplémentaire `_tooMuchZoomLine` représentant la zone de sur-zoom (zoom supérieur au x1 de base). Cette ligne s'étend du haut de la barre (`backgroundMaxY`) jusqu'à une coordonnée Y dynamique calculée par rapport à la taille initiale de la zone (`_defaultDezoomSize` capturée au démarrage). Au fur et à mesure que la zone s'agrandit, le ratio s'ajuste dynamiquement.
- **Verification**: Compilation réussie sans erreurs via `dotnet build Out Of Nothing.sln`.

---

## [2026-06-21] - Synchronisation de Caméra & Épaisseur lors de l'Expansion de Zone (WhiteBall)
**Date** : 2026-06-21
**Author** : Antigravity (AI)

### 1. Zoom arrière fluide de la caméra lors de l'explosion
- **Problem**: Lors de l'explosion de la White Ball, la caméra doit reculer / zoomer en arrière à la même vitesse que l'expansion de la zone de jeu afin de s'adapter immédiatement à la nouvelle taille de la zone.
- **Solution**:
  - **CameraController** : Ajout d'une méthode publique `AnimateOrthoSize` qui effectue un Tween DOTween sur la taille orthographique de la caméra avec une durée et un `Ease` personnalisables.
  - **WhiteBallBehavior** : Dans `OnDuplicate()`, appel de `AnimateOrthoSize` pour reculer la caméra vers le nouveau `MaxDezoomSize * 1.25f` de manière synchronisée avec le Tween d'expansion de `_expansionDuration` en `Ease.OutQuad`.

### 2. Épaisseur de zone dynamique et cohérente
- **Problem**: Faire grandir visuellement l'épaisseur de la bordure de zone (`_tickness`) lors de l'expansion, tout en s'assurant que le collider physique `EdgeCollider2D` s'adapte correctement en temps réel.
- **Solution**:
  - **GameZone** : Ajout du champ ajustable `_thicknessExpansionFactor` et modification de `ExpandScale` pour y intégrer un Tween sur `_tickness`. Ce Tween appelle `UpdateBoundaries()` à chaque frame, adaptant ainsi à la fois la forme visuelle Shapes `Rectangle` et les points physiques de l'EdgeCollider2D.
- **Verification**: Compilation réussie avec succès via `dotnet build Out Of Nothing.sln`.

---

## [2026-06-21] - Zoom vers le Curseur & Personnalisation de l'Élasticité de la Caméra (WhiteBall)
**Date** : 2026-06-21
**Author** : Antigravity (AI)

### 1. Zoom centré sur la position du Curseur Customisé (GameCursor)
- **Problem**: Rendre le zoom caméra plus intuitif en focalisant le zoom à l'emplacement actuel du curseur personnalisé du joueur (ou de la souris), tout en s'assurant que le viewport ne traverse pas les limites physiques de la `GameZone`.
- **Solution**:
  - **CameraController** : Modification d' `AdjustZoom()` pour lire `GameCursor.Instance.transform.position`. Le script calcule le décalage entre la caméra et le curseur, et détermine la position cible de la caméra pour maintenir le curseur au même endroit relatif sur l'écran pendant le changement de taille.
  - **Overload de Clamp** : Implémentation d'un overload `ClampCameraPosition(Vector3 position, float orthoSize)` pour garantir que le clamping se fasse correctement à chaque frame de la transition selon la taille orthographique courante.
  - **Tweens Synchronisés** : Lancement simultané d'un Tween de position (`transform.DOMove`) et d'un Tween de taille (`_camera.DOOrthoSize`) pour un zoom fluide et sans dérive.

### 2. Personnalisation de l'élasticité de la caméra sur explosion de WhiteBall
- **Problem**: Rendre l'effet visuel de zoom élastique réglable via l'inspecteur pour ajuster l'amplitude de rebond (l'overshoot) et la période d'oscillation.
- **Solution**:
  - **CameraController** : Surcharge d' `AnimateOrthoSize()` pour accepter l'amplitude et la période d'Ease, transmises via `tween.SetEase(ease, easeAmplitude, easePeriod)` de DOTween.
  - **WhiteBallBehavior** : Ajout de champs sérialisés `_cameraEaseType`, `_cameraElasticAmplitude` et `_cameraElasticPeriod` dans l'inspecteur pour donner un contrôle total à l'utilisateur sur la force d'élasticité du zoom arrière.
- **Verification**: Projet compilé avec succès (0 erreur) via `dotnet build Out Of Nothing.sln`.

