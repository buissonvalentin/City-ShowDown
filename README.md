# City'ShowDown

Jeu de gestion de ville compétitif : chaque partie dure 30 minutes, on part de zéro et on fait
prospérer sa ville. Le score final mêle population, argent, revenu, bonheur et défis remportés.

Projet de Sébastien Roques et Valentin Buisson (2018-2019), repris en 2026.

## Ouvrir le projet

- Unity **6000.6** (Unity 6), projet dans `ProjectBuibuiAndRoques_Unity/`.
- Tout le jeu tient dans la scène `Assets/Scenes/MainScene.unity` (menu principal puis partie).
- Garder le projet hors d'un dossier synchronisé (OneDrive, Dropbox) : le dossier `Library` de Unity s'y prête mal.

## Organisation du code

| Dossier | Contenu |
| --- | --- |
| `Assets/Classes` | La simulation, sans dépendance à la scène : `Ville` (un tour = un mois = 15 s de jeu), `Catalogue` (caractéristiques de tous les bâtiments), `Equilibrage` (tous les réglages chiffrés), lois, bonus, défis, score, modes de jeu, état de sauvegarde. |
| `Assets/Scripts` | Les scripts Unity : `GameManager` (cadence des tours, chrono, fin de partie), `MouseRayCast` (pose, tracé des routes, démolition, caméra), sauvegardes. |
| `Assets/Scripts/Game Scene Scripts/Interface` | Toute l'interface de la partie, construite par le code : `InterfaceJeu` (bandeau, alertes, menu de construction, panneaux, fiche bâtiment, écran de fin), `Tutoriel`, `Fiche` (textes qui décrivent les bâtiments), `UiRuntime` (thème et fabriques), `BanqueInterface` (police, icônes, photos, voitures). |
| `Assets/Scripts/Game Scene Scripts/Vie` | Ce qui anime la ville : `Circulation` (véhicules sur la grille des routes : trajets des habitants, livraisons, cars, pompiers), `Habillage` (parcelles, fumée), `Ambiance` (course du soleil, fond sonore). |
| `Assets/Tests/EditMode` | Tests unitaires de la simulation et banc d'équilibrage (`Banc/`). |
| `Assets/Editor` | Outils du menu « City ShowDown » de l'éditeur. `Atelier` fournit de quoi modeler par le code (boîtes, cylindres, cônes, toits, copies de modèles des packs) ; `FabriqueCaserne` et `FabriqueServices` s'en servent pour construire la caserne et les huit bâtiments de services (maillages dans `Assets/Modeles`). C'est le patron à suivre pour ajouter un bâtiment sans modeleur 3D. |

Pour changer un prix, une capacité ou un coût : `Catalogue.cs`. Pour changer une règle chiffrée
(impôts, bonheur, score...) : `Equilibrage.cs`. Les prefabs ne portent plus que l'apparence.

## Règles en bref

- **Modes solo** : contre-la-montre (30 min, 15 M), sprint (10 min), austérité (30 min, 6 M), bac à sable (sans chrono ni score). Un record est gardé par mode.
- **Score** : 1 point par habitant, 1 point par 20 000 en caisse, 1 point par 2 000 de revenu mensuel, 40 points par point de bonheur (à plein à partir de 2 000 habitants), 600 points par défi.
- **Défis** : 1 000, 4 000 et 8 000 habitants, plein emploi, ville heureuse, trésor public, capitale culturelle, destination touristique, autosuffisance.
- **Lois** : onze lois, chacune avec un effet et une contrepartie.
- **Entrées** : chaque bâtiment a une entrée (deux pour la grande ferme), du côté où son modèle a sa porte (`Catalogue.Entrees`), et à l'endroit exact de cette porte sur la façade (`Catalogue.Porte` : décalage le long de la façade et profondeur ; `Fond` quand l'allée contourne un obstacle ; `Zone` pour la partie d'un lieu de plein air où l'on circule). Il ne fonctionne que si une route reliée à la sortie de la ville passe sur la case située devant chaque entrée (celle qui fait face à la porte du modèle ; les deux cases voisines quand la porte est à leur limite). À la pose il se tourne de lui-même vers la route, au hasard à un carrefour ; le joueur peut le tourner à la pose ou après coup (touche de rotation, ou bouton de la fiche). Les cases d'entrée sont marquées au sol, vertes si une route y passe, orange sinon.
- Au-delà de 2 000 habitants il faut une mairie (une seule par ville).
- **Services** (`Ville.Services.cs`) : la caserne contient les incendies, l'hôpital apporte de la santé et évite la baisse de moral des canicules, l'hôtel fait rapporter davantage festivals et visites officielles, la station d'épuration absorbe de la pollution et rend une part de l'eau, le marché couvert fait mieux vendre la nourriture des fermes, la gare routière retire 35 % des véhicules des routes, la médiathèque plaît à la classe moyenne, la banque verse un intérêt plafonné sur la caisse. Aucun n'agit sans route ; caserne, hôpital, gare et banque sont uniques.
- **Rien n'est décoratif** : quatre règles tiennent cette promesse. (1) *Les mêmes habitants d'un bout à l'autre* : `Registre` (dans `Recensement.cs`) garde chaque personne suivie, une pour dix habitants, avec son logement et son emploi tant que le bâtiment existe et garde de la place pour elle ; tout changement a une cause, écrite sur sa fiche (« a déménagé au mois 42 : « Immeuble » a été démoli »). (2) *Pas de déplacement sans trajet* : une personne ne change de lieu qu'à pied ou en voiture, sous les yeux du joueur ; si elle ne peut pas partir (rue pleine, chaussée pleine) elle attend là où elle est et sa fiche le dit. Les rares cas sans issue (bâtiment démoli avec quelqu'un dedans, rue coupée sans autre chemin, véhicule immobilisé) sont des « téléportations de secours », comptées (`Pietons.TeleportationsDeSecours`, et par cause dans les rapports d'essai) : l'objectif est zéro. (3) *Des livraisons réelles* : commerces, usines et fermes tiennent un stock (`Amenagement.Autonomie`, en mois). Quand il passe sous dix-huit mois, un camion entre en ville, roule jusqu'à la porte, s'arrête pour décharger ou charger, puis repart ; c'est son arrivée qui remplit le stock (`Ville.Livrer`). Un camion pris dans un bouchon, et le bâtiment finit à l'arrêt : plus d'impôt ni de ventes, une alerte rouge, un message au journal. Hors affichage (tests, banc d'essai) l'approvisionnement est tenu pour acquis (`Ville.LivraisonsParLaRue`). (4) *Des événements annoncés* : canicule, grève, incendie, visite et festival s'annoncent huit mois (deux minutes) à l'avance, avec ce qu'il y a à préparer (`Ville.EvenementAnnonce`, `ConseilAvantLEvenement`).
- **Chantier** (`Ville.Chantier.cs`, `MouseRayCast.cs`) : *pipette* — clic de molette bref ou touche Q (E si Q déplace déjà la caméra, ce qui est le réglage par défaut en ZQSD) sur un bâtiment ou une voie déjà posés, et le même modèle vient en main (`PrendreComme`). *Déplacement* — bouton de la fiche : le bâtiment se repose ailleurs pour 20 % de son prix (`Equilibrage.PartPrixDeplacement`, contre 40 % rendus par une démolition). C'est le même objet qui change de place (`Ville.Deplacer`) : habitants, employés, stock et réglages suivent, personne ne déménage ; la nouvelle place doit être libre et déjà reliée à la sortie. *Note au crayon* — avant de poser, une note suit la souris (`Ville.BilanDePose`) : places ou emplois apportés, effet moyen sur les logements voisins, pollution, part de la rue que le bâtiment prendrait une fois plein.
- **Lecture de la ville** : un clic sur un bâtiment dessine ses flux (`Flux.cs`) — une flèche courbe par logement d'où viennent ses employés (pour un logement : vers chaque lieu de travail de ses habitants), une par camion en route vers lui, rouge et plus épaisse si le camion est retenu. En marge, l'encart « On se plaint » (`Plaintes.cs`) donne les trois motifs les plus répandus, comptés sur les agents suivis : sans emploi, trajet trop long vers tel employeur (plus de 40 cases), voisinage pénible, voiture bloquée à la porte, camions retenus (avec le secteur de la carte), bâtiments à l'arrêt.
- **Circulation** : aucun véhicule ne roule sans raison. Un habitant qui travaille à plus de 40 cases (ou qui est en retard) prend sa voiture : on la voit quitter sa porte, rouler jusqu'à celle de son travail et s'y garer, puis refaire le chemin le soir ; sa fiche dit « va au travail en voiture ». Les camions sont ceux des livraisons (voir ci-dessus). Clients, visiteurs et techniciens vont et viennent entre la sortie et les activités, à proportion du trafic que la simulation leur compte (`Ville.TraficDe`) : voitures, taxis pour le tourisme, utilitaires pour les centrales ; moins la nuit et pendant une grève. Les cars ne roulent que s'il y a un dépôt (« Parking », tournée d'arrêts devant les grands logements) ou une gare routière (liaisons avec l'extérieur). Un incendie fait partir le camion de pompiers de la caserne, ou de l'extérieur s'il n'y en a pas. Côté conduite : voie de droite, distances de sécurité, priorité à qui est engagé dans un carrefour puis au premier arrivé, nœud défait sans retirer personne (après cinq secondes à l'arrêt, si des véhicules s'attendent en boucle, le plus engagé force le passage : `Circulation.Denouer`), itinéraire recalculé si la rue est démolie devant soi, arrêt pour un piéton qui traverse, ralentissement dans les rues saturées. Les parties d'essai comptent les véhicules par usage et signalent tout véhicule immobilisé ou hors de la route.
- **Habitants** : `Registre` suit une personne pour dix habitants, chacune avec son logement, sa classe et son emploi ou son chômage, la même d'un mois à l'autre. `Pietons` les fait vivre : sortie par la porte du logement le matin, marche le long des rues jusqu'à la porte du travail, retour le soir, voiture si le trajet dépasse 40 cases, promenade vers un parc ou un commerce pour qui n'a pas d'emploi. Dans un lieu de plein air (ferme, marché couvert, parc, ferme solaire, station d'épuration, gare routière) on les voit s'activer sur place ; dans un bâtiment fermé, la lanterne de l'entrée s'allume tant qu'il y a quelqu'un. Après le travail on sort selon ses goûts (culture pour les aisés, commerces et parcs pour les ouvriers), moins quand le moral de sa classe est bas. La ville réagit aux événements : piquet devant son lieu de travail ou manifestation devant la mairie pendant une grève, foule devant les monuments pendant un festival, curieux devant la mairie pour une visite officielle, parcs pendant une canicule, pas pressé pendant un incendie. Un clic sur une personne dit qui elle est et ce qu'elle fait. Les planches `-portes` de l'outil de captures montrent chaque modèle sous ses quatre faces, pour relever le côté de sa porte.
- **Ressources** : les habitants consomment eau, électricité et nourriture ; les activités aussi (irrigation des fermes, eau des usines et des centrales, électricité des postes de travail).
- **Rendement** : une ferme ou une centrale tourne à moitié sans personnel ; une ferme récolte moins si la ville manque d'eau ; un parc éolien donne entre 55 et 100 % de sa puissance selon le vent du mois ; une ferme solaire produit moins mais toujours à plein.
- **Pollution** : centrale à charbon, usines, grandes fermes en émettent ; parcs et forêts en absorbent. Elle se dilue avec la taille de la ville et pèse sur le bonheur et l'attractivité.
- **Diagnostic** : `Ville.FreinsCroissance()` et `Ville.DetailBonheur()` disent au joueur ce qui bloque sa ville ; l'interface les affiche (alertes, panneau Ville, infobulles).
- **Voisinage** (`Ville.Voisinage.cs`) : un bâtiment polluant gêne les logements proches, un parc, un monument, un lieu de culture ou un bois les valorise. L'agrément moyen de chaque classe pèse sur son bonheur ; les zones s'affichent au sol à la pose.
- **Attentes des classes** : les aisés veulent de la culture et du calme, les ouvriers des commerces et des transports, la classe moyenne un peu des deux.
- **Trafic** : chaque bâtiment charge son trajet vers la sortie. Une route sature vite, une avenue absorbe six fois plus ; les embouteillages coûtent du bonheur et des recettes. *Emprise au sol fixe* : l'avenue tient dans la même case que la route (10 unités de large). On la trace par-dessus une route sans rien démolir autour : la chaussée s'élargit aux dépens des trottoirs, quatre files au lieu de deux (`Circulation.FileDeGauche`/`FileDeDroite`, marquage dans `RouteOrientationManager.TracerLesVoies`), les piétons se serrent sur un trottoir étroit.
- **Stationnement** : une rue a la même chaussée élargie qu'une avenue (`RouteOrientationManager.TracerLesVoies`), une file par sens au milieu et une file de stationnement de chaque côté, deux places par case. La voiture d'un habitant ou d'un visiteur qui arrive se range sur une place libre, à droite, devant sa destination ou dans les trois cases qui la précèdent, et y reste (`Circulation.SeGarer`) ; c'est cette même voiture qui repart quand son conducteur la reprend (le soir pour un habitant, après 15 à 45 secondes pour un visiteur). Pas de place — avenue, carrefour, virage, rue pleine, plafond de 180 voitures garées — et la voiture s'efface comme avant.
- **Rythme de la journée** (`Pietons.cs`, `Ville.Societe.cs`) : tout le monde part travailler dans la même demi-minute (de 0,22 à 0,29 de la journée de six minutes). À 0,50, chaque employeur pointe les personnes suivies parties ce matin : celles arrivées après leur délai (1,6 fois le trajet normal plus vingt secondes) ou pas encore là sont en retard. `Ville.Productivite` en découle (de 50 % à 100 %) et pèse jusqu'au lendemain sur la récolte ou la production, l'impôt par employé, les loyers de bureaux et les ventes ; la fiche et une alerte le disent. En début de soirée (0,68 à 0,80), les actifs des classes moyenne et aisée sortent vers un lieu de culture, à pied ou en voiture, à l'heure où les commerces se font livrer (leurs camions ne partent que le soir, sauf quand il reste moins de douze mois en rayon).
- **Tensions sociales** (option `OptionsPartie.Societe`, allumée dans les modes chronométrés) : *bourse à l'emploi* — tous les six mois et à chaque pose, deux personnes de la même classe échangent leurs postes si elles y gagnent au moins quatre cases à elles deux et qu'aucune n'y perd (`Registre.Bourse`, toujours active) ; l'histoire de chacune le dit. *Embourgeoisement* — un logement ouvrier dont l'agrément reste à 30 ou plus pendant douze mois passe à la classe aisée avec 30 % de ses places (`Ville.ChangerDeMains`) ; ses habitants ouvriers se relogent au plus près, ou quittent la ville. *Grève* — elle dure cinq mois au lieu de trois ; sans réponse au bout de deux, les piquets débordent sur la chaussée (les véhicules les laissent passer) et le moral perd trois points de plus ; `Ville.NegocierLaGreve` y met fin contre 150 par habitant (100 000 au moins). *Demandes* — au quart, à la moitié et aux trois quarts du mandat, un habitant du registre réellement concerné demande un emploi, un voisinage vivable, un trajet plus court, un commerce ou un lieu de culture près de chez lui ; tenue dans les douze mois, elle vaut 300 points et trois points de bonheur à sa classe pendant un an ; manquée, rien. *Façades* (`Facades.cs`) — au-dessus de 70 % de bonheur local, jardinières, arbres et terrasse ; sous 40 %, hachures de suie et pancartes.
- **Tampon « Interdit aux camions »** (bouton de la barre de construction, `Reseau.InterdireLeTroncon`) : un clic frappe tout le tronçon, d'un carrefour au suivant ; un second le rouvre. Les camions de livraison calculent leur route sans ces cases (sauf pour livrer dans la rue elle-même) ; s'il ne reste aucun chemin, le bâtiment n'est plus livré et une alerte le signale. Le tampon et l'embourgeoisement sont sauvegardés ; les demandes en cours et la ponctualité du jour ne le sont pas.
- **Règles de partie** (`Ville.Progression.cs`, allumées par `ConfigPartie.PourJouer`) : relief avec rivière et bois, événements (canicule, grève, incendie, visite officielle, festival), objectifs intermédiaires avec prime, entretien plus cher en fin de mandat, bâtiments débloqués par paliers de population, améliorations sur place. Les tests et le banc d'équilibrage tournent sans ces options, sur le socle de règles.

## Style

L'interface est un carnet de croquis : pages de papier, traits de crayon, machine à écrire, annotations manuscrites au crayon rouge (thème dans `UiRuntime.cs`). Le décor 3D est étalonné dans les mêmes tons par un filtre sur la caméra (`Etalonnage.cs`). Les polices sont embarquées dans `Assets/Resources/Polices`, avec leur licence à côté : Special Elite (machine à écrire, Apache 2.0) et Kalam (manuscrite, OFL). Les polices du système (Courier New, Segoe Print) ne servent plus que de secours.

La page d'accueil montre une petite ville animée (`VitrineAccueil.cs`) : les modèles du jeu posés le long de deux rues, des voitures qui circulent, une caméra qui se promène, le tout sous le même filtre que la partie.

Plein écran ou fenêtre : bouton dans les paramètres, ou touche F11 à tout moment (`Affichage.cs`) ; le choix est gardé dans les réglages.

## Tests et équilibrage

Éditeur fermé, depuis la racine du dépôt :

```
"C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe" -batchmode -nographics ^
  -projectPath ProjectBuibuiAndRoques_Unity -runTests -testPlatform EditMode -testResults TestResults.xml
```

Ou dans l'éditeur : Window > General > Test Runner > EditMode.

Le banc d'équilibrage fait jouer des joueurs simulés (débutant, moyen, bon, expert, fiscaliste...)
sur des parties complètes dans chaque mode. Son rapport chiffré est écrit dans
`ProjectBuibuiAndRoques_Unity/Logs/equilibrage-rapport.txt` à chaque passage des tests, ou par le menu
City ShowDown > Banc d'équilibrage.

## Outils de l'éditeur (menu City ShowDown)

- **Éclaircir les arbres du décor** : ramène les forêts du prefab `Alentour` à une densité raisonnable.
- **Préparer la scène de jeu** : décor en place, éclairage d'ambiance et brume, banque de ressources de l'interface remplie (icônes, photos, voitures), menu principal au démarrage.
- **Compiler le jeu (Windows)** : build de développement dans `Build/`. Lancé avec `-captures <dossier>`, il se pilote seul et prend une capture d'écran de chaque étape (menu, tutoriel, construction, panneaux, fin) ; avec `-catalogue` en plus, il pose un exemplaire de chaque bâtiment pour vérifier les emprises.

Les scripts `tests.sh`, `unity.sh` et `captures.sh` à la racine lancent ces opérations depuis Git Bash, éditeur fermé.

### Parties d'essai automatiques

`./essais.sh [dossier] [premier] [dernier] [vitesse]` fait jouer au jeu compilé des parties contre-la-montre complètes, en accéléré (×20 : 30 minutes en 90 secondes). Un joueur automatique (`EssaisAuto.cs`) construit une ville, différemment selon le numéro de la partie, pendant que chaque habitant est contrôlé à chaque image : bloqué, hors de la rue, à travers un bâtiment, obstacle devant une porte, arrivé au travail après l'heure, état incohérent. Chaque partie écrit un rapport `essai-NN.txt` et quelques captures.

`./captures.sh dossier -entrees` produit les planches de contrôle des portes : pour chaque type de bâtiment, un habitant au bord de la rue puis à l'endroit où il disparaît, avec une règle graduée et le trajet d'entrée. C'est avec elles que les valeurs de `Catalogue.Porte` ont été relevées ; à refaire quand on ajoute ou retouche un modèle.

## État

Le solo est jouable de bout en bout. Le multijoueur est à réécrire : l'ancien matchmaking,
qui parlait directement à une base SQL, a été neutralisé.
