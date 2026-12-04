using System.Collections.Generic;

namespace ProjectRoquesAndBuiBui
{
    public enum ModeDeJeu
    {
        /// <summary>La partie de référence : 30 minutes, 15 millions.</summary>
        ContreLaMontre,
        /// <summary>Partie courte de 10 minutes.</summary>
        Sprint,
        /// <summary>30 minutes avec un budget de départ réduit.</summary>
        Austerite,
        /// <summary>Sans chrono ni score, pour construire librement.</summary>
        BacASable,
        /// <summary>Partie longue d'une heure.</summary>
        Marathon
    }

    /// <summary>
    /// Règles optionnelles d'une partie. Toutes éteintes par défaut : c'est le socle sur lequel tournent
    /// les tests et le banc d'équilibrage. Le jeu les allume par <see cref="ConfigPartie.PourJouer"/>.
    /// </summary>
    public class OptionsPartie
    {
        /// <summary>Carte avec rivière et forêts.</summary>
        public bool Relief;
        /// <summary>Canicule, grève, incendie, visite officielle, festival.</summary>
        public bool Evenements;
        /// <summary>Objectifs intermédiaires chronométrés, avec prime.</summary>
        public bool Objectifs;
        /// <summary>Bâtiments débloqués par paliers de population.</summary>
        public bool Paliers;
        /// <summary>Entretien plus cher dans les derniers mois.</summary>
        public bool FinDeMandat;
        /// <summary>Tensions sociales : embourgeoisement des quartiers ouvriers, grèves qui débordent, demandes d'habitants.</summary>
        public bool Societe;
        /// <summary>Trois Prix du Jury d'urbanisme tirés pour la partie, décernés à la fin du mandat.</summary>
        public bool Jury;
        /// <summary>Mandat en quatre trimestres : bilans tamponnés, décrets d'urgence, cartes de l'UE, promesses ; demandes d'habitants aux mois 20, 50 et 85.</summary>
        public bool Trimestres;
        /// <summary>Graine du relief et des événements : une même graine redonne la même partie.</summary>
        public int Graine;
        /// <summary>Durée de la partie en mois (0 si elle n'a pas de fin).</summary>
        public int NombreDeTours;
    }

    /// <summary>Réglages d'une partie solo.</summary>
    public class ConfigPartie
    {
        public ModeDeJeu Mode { get; private set; }
        public string Nom { get; private set; }
        public string Description { get; private set; }
        /// <summary>Durée en secondes, 0 pour une partie sans limite de temps.</summary>
        public int DureeSecondes { get; private set; }
        public float ArgentDepart { get; private set; }
        /// <summary>Faux pour les modes dont le score n'entre pas dans les records.</summary>
        public bool ScoreEnregistre { get; private set; }
        /// <summary>Règles optionnelles (relief, événements, objectifs, paliers) ; toutes éteintes sauf via <see cref="PourJouer"/>.</summary>
        public OptionsPartie Options { get; private set; }

        public bool AUneLimiteDeTemps
        {
            get { return DureeSecondes > 0; }
        }

        /// <summary>Nombre de tours de simulation joués pendant la partie (0 si illimitée).</summary>
        public int NombreDeTours
        {
            get { return (int)(DureeSecondes / Equilibrage.DureeTourSecondes); }
        }

        ConfigPartie(ModeDeJeu mode, string nom, string description, int dureeSecondes, float argentDepart, bool scoreEnregistre)
        {
            Mode = mode;
            Nom = nom;
            Description = description;
            DureeSecondes = dureeSecondes;
            ArgentDepart = argentDepart;
            ScoreEnregistre = scoreEnregistre;
            Options = new OptionsPartie();
        }

        /// <summary>
        /// Réglages d'une partie telle que le joueur la joue : relief partout ; événements, objectifs,
        /// paliers et fin de mandat dans les modes chronométrés (le bac à sable reste libre).
        /// </summary>
        public static ConfigPartie PourJouer(ModeDeJeu mode, int graine)
        {
            ConfigPartie c = Pour(mode);
            bool chrono = c.AUneLimiteDeTemps;
            c.Options = new OptionsPartie
            {
                Relief = true,
                Evenements = chrono,
                Objectifs = chrono,
                Paliers = chrono,
                FinDeMandat = chrono,
                Societe = chrono,
                Jury = chrono,
                Trimestres = chrono,
                Graine = graine,
                NombreDeTours = c.NombreDeTours,
            };
            return c;
        }

        public static ConfigPartie Pour(ModeDeJeu mode)
        {
            switch (mode)
            {
                case ModeDeJeu.Sprint:
                    return new ConfigPartie(mode, "Sprint", "10 minutes pour bâtir la meilleure ville possible.", 600, Equilibrage.ArgentDepart, true);
                case ModeDeJeu.Austerite:
                    return new ConfigPartie(mode, "Austérité", "30 minutes avec seulement 6 millions au départ.", 1800, 6000000f, true);
                case ModeDeJeu.Marathon:
                    return new ConfigPartie(mode, "Marathon", "Une heure, 15 millions : la grande ville.", 3600, Equilibrage.ArgentDepart, true);
                case ModeDeJeu.BacASable:
                    return new ConfigPartie(mode, "Bac à sable", "Pas de chrono, 100 millions, aucun score enregistré.", 0, 100000000f, false);
                default:
                    return new ConfigPartie(ModeDeJeu.ContreLaMontre, "Contre-la-montre", "La partie classique : 30 minutes, 15 millions.", 1800, Equilibrage.ArgentDepart, true);
            }
        }

        public static List<ConfigPartie> Toutes()
        {
            return new List<ConfigPartie>
            {
                Pour(ModeDeJeu.ContreLaMontre),
                Pour(ModeDeJeu.Marathon),
                Pour(ModeDeJeu.Sprint),
                Pour(ModeDeJeu.Austerite),
                Pour(ModeDeJeu.BacASable),
            };
        }
    }
}
