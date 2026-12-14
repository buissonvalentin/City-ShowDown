using System;
using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Référence unique des caractéristiques de tous les aménagements constructibles.
    /// Les prefabs Unity ne servent plus qu'à l'apparence : leurs chiffres sont remplacés
    /// par ceux du catalogue (voir AmenagementPrefab), ce qui permet d'équilibrer le jeu
    /// et de le simuler sans ouvrir l'éditeur. La taille doit rester celle du modèle 3D.
    /// </summary>
    public static class Catalogue
    {
        static readonly Dictionary<string, Func<Amenagement>> fabriques = new Dictionary<string, Func<Amenagement>>();
        static readonly List<string> noms = new List<string>();

        static void Ajouter(string nom, Func<Amenagement> fabrique)
        {
            fabriques[nom] = fabrique;
            noms.Add(nom);
        }

        /// <summary>Déclare la pollution émise (ou absorbée, si négative) par un aménagement déjà ajouté.</summary>
        static void Pollution(string nom, int points)
        {
            Func<Amenagement> fabrique = fabriques[nom];
            fabriques[nom] = () =>
            {
                Amenagement a = fabrique();
                a.Pollution = points;
                return a;
            };
        }

        static Catalogue()
        {
            // ----- Route -----
            Ajouter("Route", () => new Route("Route", 100, 1, false));
            Ajouter("Avenue", () => new Route("Avenue", 400, 1, false) { Capacite = Equilibrage.CapaciteAvenue });

            // ----- Logements : capacité, classe, (bonheur inutilisé), coût mensuel, nom, prix, taille, niveau -----
            Ajouter("maison d'ouvrier", () => new Logement(10, ClasseSocial.ouvriere, 0, 300, "maison d'ouvrier", 90000, 1, 1));
            Ajouter("Résidence Ouvrière", () => new Logement(30, ClasseSocial.ouvriere, 0, 900, "Résidence Ouvrière", 300000, 1, 2));
            Ajouter("Immeuble d'Ouvriers", () => new Logement(90, ClasseSocial.ouvriere, 0, 2500, "Immeuble d'Ouvriers", 920000, 1, 3));
            Ajouter("Maison Moyenne 2", () => new Logement(5, ClasseSocial.moyenne, 0, 300, "Maison Moyenne 2", 150000, 2, 1));
            Ajouter("Maison Moyenne 3", () => new Logement(5, ClasseSocial.moyenne, 0, 300, "Maison Moyenne 3", 150000, 2, 1));
            Ajouter("Résidence Moyenne", () => new Logement(15, ClasseSocial.moyenne, 0, 800, "Résidence Moyenne", 420000, 2, 2));
            Ajouter("Immeuble Moyenne", () => new Logement(45, ClasseSocial.moyenne, 0, 2200, "Immeuble Moyenne", 1000000, 3, 3));
            Ajouter("Maison Aisée", () => new Logement(3, ClasseSocial.aisee, 0, 400, "Maison Aisée", 200000, 3, 1));
            Ajouter("Immeuble de Luxe", () => new Logement(27, ClasseSocial.aisee, 0, 3500, "Immeuble de Luxe", 1600000, 4, 3));
            // Grands ensembles, débloqués en cours de partie : beaucoup de places d'un coup, sur une grande parcelle.
            Ajouter("Poor Dream", () => new Logement(420, ClasseSocial.ouvriere, 0, 7000, "Poor Dream", 2600000, 6, 3));
            Ajouter("Clos des Tilleuls", () => new Logement(200, ClasseSocial.moyenne, 0, 7000, "Clos des Tilleuls", 3200000, 6, 3));
            Ajouter("Pool Résidence", () => new Logement(130, ClasseSocial.aisee, 0, 11000, "Pool Résidence", 5200000, 9, 3));

            // ----- Fermes : ouvriers, classe moyenne, aisés, production max, coût mensuel, nom, prix, taille, niveau -----
            Ajouter("Ferme Bio", () => new Primaire(6, 4, 1, 1000, 1000, "Ferme Bio", 400000, 4, 1));
            Ajouter("Ferme t'a Bouc Heu", () => new Primaire(25, 20, 5, 3000, 2500, "Ferme t'a Bouc Heu", 1100000, 6, 2));
            Ajouter("Ferme Eau Jé Aime", () => new Primaire(170, 100, 25, 9000, 6000, "Ferme Eau Jé Aime", 3100000, 10, 3));

            // ----- Eau : production max, aisés, classe moyenne, ouvriers, coût mensuel, nom, prix, taille, niveau -----
            Ajouter("Tous Allo", () => new CompagnieEau(7000, 4, 12, 20, 1000, "Tous Allo", 1200000, 4, 2));
            Ajouter("Chateau d'O", () => new CompagnieEau(2000, 1, 3, 6, 400, "Chateau d'O", 450000, 1, 1));

            // ----- Électricité : mêmes paramètres que l'eau -----
            Ajouter("Parc Eolienne", () => new CompagnieElectricite(450000, 2, 14, 20, 3000, "Parc Eolienne", 750000, 2, 1));
            Ajouter("Centrale à Charbon", () => new CompagnieElectricite(2000000, 20, 100, 120, 15000, "Centrale à Charbon", 2200000, 4, 2));
            Ajouter("Centrale Nucléaire", () => new CompagnieElectricite(4000000, 50, 200, 250, 30000, "Centrale Nucléaire", 6500000, 8, 3));

            // ----- Transport : coût mensuel, nom, prix, taille, niveau -----
            Ajouter("Parking", () => new CompagnieTransport(3000, "Parking", 650000, 4, 1));

            // ----- Usines : aisés, classe moyenne, ouvriers, coût mensuel, nom, prix, taille, niveau -----
            Ajouter("Usine De recyclage", () => new Usine(6, 28, 50, 3000, "Usine De recyclage", 825000, 3, 1));
            Ajouter("Usine de Aime ST", () => new Usine(24, 88, 150, 8000, "Usine de Aime ST", 2300000, 6, 2));
            Ajouter("Usine A Monsieur Cocktail", () => new Usine(120, 400, 600, 22000, "Usine A Monsieur Cocktail", 6000000, 8, 3));

            // ----- Commerces : aisés, classe moyenne, ouvriers, coût mensuel, nom, prix, taille, niveau -----
            Ajouter("Caffe", () => new Commercant(4, 10, 6, 1500, "Caffe", 500000, 1, 1));
            Ajouter("Draugueux", () => new Commercant(6, 16, 12, 2200, "Draugueux", 650000, 2, 1));
            // La station-service : un petit commerce bon marché, qui salit un peu son coin.
            Ajouter("Station Essence", () => new Commercant(2, 6, 8, 1000, "Station Essence", 350000, 2, 2));
            Ajouter("SuperMarché", () => new Commercant(15, 60, 45, 5000, "SuperMarché", 1700000, 5, 2));

            // ----- Bureaux : places, loyer (inutilisé), coût mensuel, nom, prix, taille, niveau -----
            Ajouter("Petit Bureau", () => new Bureau(6, 0, 3000, "Petit Bureau", 1400000, 2, 1));
            Ajouter("Moyen Bureau", () => new Bureau(15, 0, 6000, "Moyen Bureau", 3000000, 2, 2));
            Ajouter("Grand Bureau", () => new Bureau(35, 0, 10000, "Grand Bureau", 5000000, 2, 3));

            // ----- Culture : niveau de culture, coût mensuel, nom, prix, taille, niveau -----
            Ajouter("Gym", () => new Culture(1, 1000, "Gym", 400000, 1, 1));
            Ajouter("Peau R Noeud", () => new Culture(2, 1400, "Peau R Noeud", 650000, 2, 1));
            Ajouter("Cinéma", () => new Culture(4, 2500, "Cinéma", 1100000, 3, 2));
            Ajouter("Ecole", () => new Culture(4, 2500, "Ecole", 900000, 4, 3));
            Ajouter("Eglise", () => new Culture(3, 1500, "Eglise", 750000, 4, 3));

            // ----- Tourisme : impact, coût mensuel, nom, prix, taille, niveau -----
            Ajouter("Petit parc", () => new Tourisme(1, 1000, "Petit parc", 300000, 1, 1));
            Ajouter("Maison Rhum Haine", () => new Tourisme(3, 2000, "Maison Rhum Haine", 550000, 2, 1));
            Ajouter("Foret", () => new Tourisme(2, 2000, "Foret", 550000, 2, 2));
            Ajouter("Centre 2C Minaire", () => new Tourisme(5, 3500, "Centre 2C Minaire", 1100000, 4, 2));
            Ajouter("Le Buisson", () => new Tourisme(8, 5000, "Le Buisson", 2200000, 4, 3));
            Ajouter("Le Roques", () => new Tourisme(8, 5000, "Le Roques", 2200000, 4, 3));
            Ajouter("The Hempire S'Tête Bulle Ding ", () => new Tourisme(14, 10000, "The Hempire S'Tête Bulle Ding ", 4000000, 4, 3));
            Ajouter("Groupe Hama Stade", () => new Tourisme(25, 20000, "Groupe Hama Stade", 7000000, 14, 25));
            Ajouter("Chat Haut", () => new Tourisme(30, 25000, "Chat Haut", 8500000, 18, 30));

            // ----- Administration : habitants nécessaires, coût mensuel, nom, prix, taille, niveau -----
            Ajouter("Merry Chrismas", () => new BatimentAdministratif(1000, 5000, "Merry Chrismas", 1500000, 4, 0));

            // ----- Secours : coût mensuel, nom, prix, taille, niveau -----
            Ajouter("Caserne de pompiers", () => new Caserne(2000, "Caserne de pompiers", 600000, 2, 1));

            // ----- Services (un seul hôpital, une seule gare, une seule banque) : coût mensuel, nom, prix, taille, niveau -----
            Ajouter("Hôpital", () => new Hopital(4500, "Hôpital", 1400000, 3, 2));
            Ajouter("Gare routière", () => new GareRoutiere(3000, "Gare routière", 1000000, 3, 2));
            Ajouter("Banque", () => new Banque(3000, "Banque", 1000000, 2, 2));
            Ajouter("Station d'épuration", () => new StationEpuration(2500, "Station d'épuration", 750000, 3, 1));
            // Hôtel : comme un lieu touristique. Médiathèque : comme un lieu de culture. Marché : comme un commerce. Ferme solaire : comme une centrale.
            // Deux hôtels : le palace, cher et attirant ; le Tapage, petit et bon marché, ouvert bien plus tôt.
            Ajouter("Palace Hôtel", () => new Hotel(4, 2500, "Palace Hôtel", 800000, 3, 2));
            Ajouter("Tapage Hôtel", () => new Hotel(2, 900, "Tapage Hôtel", 300000, 2, 1));
            // Desserte : la gare se pose contre la voie ferrée (bord est), l'aéroport où l'on veut. Impact touristique, coût mensuel, nom, prix, taille, niveau.
            Ajouter("Gare ferroviaire", () => new GareFerroviaire(6, 6000, "Gare ferroviaire", 2500000, 4, 2));
            Ajouter("Aéroport", () => new Aeroport(16, 30000, "Aéroport", 9000000, 10, 3));
            Ajouter("Médiathèque", () => new Mediatheque(2, 1500, "Médiathèque", 550000, 2, 2));
            Ajouter("Marché couvert", () => new MarcheCouvert(2, 8, 10, 1500, "Marché couvert", 500000, 2, 1));
            Ajouter("Ferme solaire", () => new FermeSolaire(350000, 1, 4, 4, 2500, "Ferme solaire", 800000, 4, 1));

            // ----- Pollution : ce qui produit beaucoup pour pas cher salit la ville ; parcs et forêts l'assainissent -----
            Pollution("Centrale à Charbon", 30);
            Pollution("Centrale Nucléaire", 5);
            Pollution("Usine De recyclage", 5);
            Pollution("Usine de Aime ST", 12);
            Pollution("Usine A Monsieur Cocktail", 25);
            Pollution("Ferme t'a Bouc Heu", 3);
            Pollution("Ferme Eau Jé Aime", 6);
            Pollution("Parking", 3);
            Pollution("Station Essence", 2);
            Pollution("Clos des Tilleuls", -2);
            Pollution("Petit parc", -2);
            Pollution("Foret", -6);
            Pollution("Station d'épuration", -15);
            Pollution("Aéroport", 8);

            // ----- Entrées : côté du modèle (non tourné) où se trouve sa porte, relevé sur les modèles 3D.
            // Sans mention, l'entrée est au sud, l'avant du modèle. Une route reliée doit passer devant chaque entrée.
            Entrees("maison d'ouvrier", Cote.Nord);          // le perron est derrière
            Entrees("Ecole", Cote.Nord);                     // la cour et le porche
            Entrees("Eglise", Cote.Nord);                    // le portail
            Entrees("Parking", Cote.Est);                    // la barrière
            Entrees("Station Essence", Cote.Est);            // on la traverse d'est en ouest
            Entrees("Chat Haut", Cote.Est);                  // le pont-levis
            Entrees("Ferme Eau Jé Aime", Cote.Sud, Cote.Nord);   // le chemin de terre la traverse de part en part

            // ----- Portes : où l'on entre exactement (décalage le long de la façade, profondeur), relevé sur les modèles.
            // PORTES-DEBUT
            Porte("maison d'ouvrier", 0f, 2.8f);
            Porte("Résidence Ouvrière", 0f, 0.7f);
            Porte("Immeuble d'Ouvriers", 0f, 0.7f);
            Porte("Maison Moyenne 2", 0.6f, 5.5f);
            Porte("Maison Moyenne 3", 3.3f, 5.4f);
            Porte("Résidence Moyenne", 0.3f, 5.1f);
            Porte("Immeuble Moyenne", 0.3f, 6.9f);
            Porte("Maison Aisée", -1f, 7f);
            Porte("Immeuble de Luxe", 5f, 13f);
            Porte("Ferme Bio", -5f, 3f);
            Porte("Ferme t'a Bouc Heu", 3f, 3f);
            Porte("Ferme Eau Jé Aime", -4f, 4f);
            Porte("Tous Allo", 6.5f, 3f);
            Porte("Chateau d'O", 0f, 3f);
            Porte("Parc Eolienne", 0f, 3f);
            Porte("Centrale à Charbon", -4.5f, 3f);
            Porte("Centrale Nucléaire", 14f, 4f);
            Porte("Parking", 2f, 4f);
            Porte("Usine De recyclage", -8f, 14f);
            Porte("Usine de Aime ST", -2.5f, 22.2f);
            Porte("Usine A Monsieur Cocktail", 25f, 20f);
            Porte("Caffe", 0f, 2.4f);
            Porte("Draugueux", 0.5f, 5.5f);
            Porte("SuperMarché", 2f, 35f);
            Porte("Peau R Noeud", 0.5f, 5.8f);
            Porte("Gym", 0f, 2.6f);
            Porte("Cinéma", 0.5f, 6.5f);
            Porte("Station Essence", -3.6f, 9f);
            Porte("Ecole", 10f, 22f);
            Porte("Eglise", 0f, 4.2f);
            Porte("Petit Bureau", -2f, 4.5f);
            Porte("Moyen Bureau", -2f, 4.5f);
            Porte("Grand Bureau", -2f, 4.5f);
            Porte("Maison Rhum Haine", 4.6f, 5f);
            Porte("Petit parc", 0f, 1.5f);
            Porte("Centre 2C Minaire", 0f, 21.7f);
            Porte("Foret", 0f, 1.5f);
            Porte("The Hempire S'Tête Bulle Ding ", 3.5f, 24f);
            Porte("Le Roques", 0f, 10.5f);
            Porte("Le Buisson", 0f, 10.5f);
            Porte("Groupe Hama Stade", 0f, 73f);
            Porte("Chat Haut", 4f, 20f);
            Porte("Merry Chrismas", 7f, 12f);
            Porte("Caserne de pompiers", 3.2f, 3f);
            Porte("Hôpital", 3.9f, 9.6f);
            Porte("Gare routière", 0.2f, 14.8f);
            Porte("Banque", -0.3f, 3.6f);
            Porte("Station d'épuration", 10.4f, 12f);
            Porte("Palace Hôtel", 0f, 9.2f);
            Porte("Tapage Hôtel", 2.9f, 8.6f);
            Porte("Médiathèque", -0.9f, 7.4f);
            Porte("Marché couvert", -0.8f, 5.0f);
            Porte("Ferme solaire", -14.3f, 3f);
            Porte("Ferme Eau Jé Aime", 4f, 4f, 1);                // l'autre bout du chemin de terre
            Fond("Ecole", 0.5f, 29f);                             // on longe la cour, la fontaine est au milieu
            Fond("Merry Chrismas", 0.3f, 17f);                    // on contourne la statue et ses haies
            Fond("Caserne de pompiers", 3.2f, 7.0f);              // la porte des bureaux, au pied de la tour
            // Lieux de plein air : où l'on va et vient sans traverser un hangar, un bassin ou un étal.
            Zone("Ferme Bio", -12f, -1f, 2f, 20f);
            Zone("Ferme t'a Bouc Heu", 0f, 7f, 2f, 40f);
            Zone("Ferme Eau Jé Aime", -6f, -2f, 2f, 60f);
            Zone("Petit parc", -3f, 3f, 0.8f, 2.2f);
            Zone("Foret", -8f, 8f, 0.8f, 2.5f);
            Zone("Gare routière", -0.9f, 1.0f, 3.2f, 14.6f);
            Zone("Station d'épuration", 9.2f, 11.6f, 1f, 17.5f);
            Zone("Marché couvert", -3.4f, 2.4f, 0.8f, 4.6f);
            Zone("Ferme solaire", -16f, -12.6f, 2f, 28f);
            // PORTES-FIN

            // ----- Paliers : population à atteindre pour débloquer un aménagement -----
            Palier("Avenue", 500);
            Palier("Résidence Ouvrière", 100);
            Palier("Résidence Moyenne", 100);
            Palier("Immeuble d'Ouvriers", 500);
            Palier("Immeuble Moyenne", 500);
            Palier("Immeuble de Luxe", 800);
            Palier("Poor Dream", 900);
            Palier("Clos des Tilleuls", 1200);
            Palier("Pool Résidence", 1500);
            Palier("Gare ferroviaire", 600);
            Palier("Aéroport", 2500);
            Palier("Ferme t'a Bouc Heu", 400);
            Palier("Ferme Eau Jé Aime", 1500);
            Palier("Centrale à Charbon", 300);
            Palier("Centrale Nucléaire", 2000);
            Palier("Parking", 300);
            Palier("Usine de Aime ST", 400);
            Palier("Usine A Monsieur Cocktail", 1500);
            Palier("SuperMarché", 500);
            Palier("Moyen Bureau", 400);
            Palier("Grand Bureau", 1200);
            Palier("Ecole", 200);
            Palier("Eglise", 200);
            Palier("Cinéma", 300);
            Palier("Centre 2C Minaire", 500);
            Palier("Caserne de pompiers", 200);
            Palier("Marché couvert", 150);
            Palier("Ferme solaire", 300);
            Palier("Médiathèque", 300);
            Palier("Station d'épuration", 400);
            Palier("Palace Hôtel", 600);
            Palier("Tapage Hôtel", 250);
            Palier("Hôpital", 800);
            Palier("Gare routière", 800);
            Palier("Banque", 1000);
            Palier("Merry Chrismas", 600);
            Palier("Le Buisson", 800);
            Palier("Le Roques", 800);
            Palier("The Hempire S'Tête Bulle Ding ", 1500);
            Palier("Groupe Hama Stade", 2500);
            Palier("Chat Haut", 3000);

            // ----- Améliorations sur place : niveau supérieur, même emprise -----
            ameliorations["maison d'ouvrier"] = "Résidence Ouvrière";
            ameliorations["Résidence Ouvrière"] = "Immeuble d'Ouvriers";
            ameliorations["Maison Moyenne 2"] = "Résidence Moyenne";
            ameliorations["Maison Moyenne 3"] = "Résidence Moyenne";
            ameliorations["Petit Bureau"] = "Moyen Bureau";
            ameliorations["Moyen Bureau"] = "Grand Bureau";
            // Agrandissements : le niveau supérieur occupe plus de cases, il lui faut de la place autour.
            ameliorations["Résidence Moyenne"] = "Immeuble Moyenne";
            ameliorations["Maison Aisée"] = "Immeuble de Luxe";
            ameliorations["Ferme Bio"] = "Ferme t'a Bouc Heu";
            ameliorations["Ferme t'a Bouc Heu"] = "Ferme Eau Jé Aime";
            ameliorations["Usine De recyclage"] = "Usine de Aime ST";
            ameliorations["Usine de Aime ST"] = "Usine A Monsieur Cocktail";
            ameliorations["Caffe"] = "Draugueux";
            ameliorations["Draugueux"] = "SuperMarché";
            ameliorations["Chateau d'O"] = "Tous Allo";
        }

        static readonly Dictionary<string, string> ameliorations = new Dictionary<string, string>();

        /// <summary>
        /// Noms montrés au joueur quand la clé du catalogue (aussi celle des modèles 3D et des sauvegardes) porte
        /// une faute, une majuscule de travers ou un numéro de série. Les jeux de mots voulus restent tels quels.
        /// </summary>
        static readonly Dictionary<string, string> nomsAffiches = new Dictionary<string, string>
        {
            { "maison d'ouvrier", "Maison d'ouvrier" },
            { "Maison Moyenne 2", "Maison moyenne" },
            { "Maison Moyenne 3", "Pavillon moyen" },
            { "Immeuble Moyenne", "Immeuble moyen" },
            { "Caffe", "Café" },
            { "SuperMarché", "Supermarché" },
            { "Parc Eolienne", "Parc éolien" },
            { "Chateau d'O", "Château d'O" },
            { "Usine De recyclage", "Usine de recyclage" },
            { "Ecole", "École" },
            { "Eglise", "Église" },
            { "Foret", "Forêt" },
            { "Petit Bureau", "Petit bureau" },
            { "Moyen Bureau", "Bureau moyen" },
            { "Grand Bureau", "Grand bureau" },
        };

        /// <summary>Nom à montrer au joueur pour une clé du catalogue (la clé elle-même, sans espaces autour, par défaut).</summary>
        public static string NomAffiche(string nom)
        {
            if (nom == null) return "";
            string affiche;
            return nomsAffiches.TryGetValue(nom, out affiche) ? affiche : nom.Trim();
        }

        /// <summary>
        /// Place la porte d'un aménagement déjà ajouté : décalage le long de la façade (vers la droite quand on le
        /// regarde depuis la rue) et profondeur depuis le bord de la parcelle, en unités (10 par case).
        /// </summary>
        static void Porte(string nom, float lateral, float profondeur, int entree = 0)
        {
            Func<Amenagement> fabrique = fabriques[nom];
            fabriques[nom] = () =>
            {
                Amenagement a = fabrique();
                a.PlacerLaPorte(entree, lateral, profondeur);
                return a;
            };
        }

        /// <summary>Allée qui tourne : entré tout droit jusqu'à la profondeur de la porte, on rejoint ce second point.</summary>
        static void Fond(string nom, float lateral, float profondeur, int entree = 0)
        {
            Func<Amenagement> fabrique = fabriques[nom];
            fabriques[nom] = () =>
            {
                Amenagement a = fabrique();
                a.PlacerLeFond(entree, lateral, profondeur);
                return a;
            };
        }

        /// <summary>Lieu de plein air : rectangle où l'on circule (décalages le long de la façade, profondeurs).</summary>
        static void Zone(string nom, float lateralMin, float lateralMax, float profondeurMin, float profondeurMax)
        {
            Func<Amenagement> fabrique = fabriques[nom];
            fabriques[nom] = () =>
            {
                Amenagement a = fabrique();
                a.ZoneLateralMin = lateralMin; a.ZoneLateralMax = lateralMax;
                a.ZoneProfondeurMin = profondeurMin; a.ZoneProfondeurMax = profondeurMax;
                return a;
            };
        }

        /// <summary>Déclare les côtés où se trouvent les entrées d'un aménagement déjà ajouté.</summary>
        static void Entrees(string nom, params Cote[] cotes)
        {
            Func<Amenagement> fabrique = fabriques[nom];
            fabriques[nom] = () =>
            {
                Amenagement a = fabrique();
                a.Entrees = cotes;
                return a;
            };
        }

        /// <summary>Déclare la population à atteindre pour débloquer un aménagement déjà ajouté.</summary>
        static void Palier(string nom, int population)
        {
            Func<Amenagement> fabrique = fabriques[nom];
            fabriques[nom] = () =>
            {
                Amenagement a = fabrique();
                a.PopulationRequise = population;
                return a;
            };
        }

        /// <summary>Nom de l'aménagement en lequel celui-ci s'améliore sur place, ou null.</summary>
        public static string Amelioration(string nom)
        {
            string suivant;
            return nom != null && ameliorations.TryGetValue(nom, out suivant) ? suivant : null;
        }

        /// <summary>Noms de tous les aménagements du catalogue.</summary>
        public static IList<string> Noms
        {
            get { return noms.AsReadOnly(); }
        }

        public static bool Contient(string nom)
        {
            return nom != null && fabriques.ContainsKey(nom);
        }

        /// <summary>Crée un nouvel exemplaire de l'aménagement demandé.</summary>
        /// <exception cref="ArgumentException">Le nom n'existe pas dans le catalogue.</exception>
        public static Amenagement Creer(string nom)
        {
            Func<Amenagement> fabrique;
            if (nom == null || !fabriques.TryGetValue(nom, out fabrique))
                throw new ArgumentException("Aménagement inconnu du catalogue : « " + nom + " »", "nom");
            return fabrique();
        }

        /// <summary>Crée l'aménagement et le positionne sur la grille.</summary>
        public static Amenagement Creer(string nom, int x, int y)
        {
            Amenagement a = Creer(nom);
            a.PosX = x;
            a.PosY = y;
            return a;
        }
    }
}
