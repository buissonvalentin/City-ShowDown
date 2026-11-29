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
        BacASable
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
        }

        public static ConfigPartie Pour(ModeDeJeu mode)
        {
            switch (mode)
            {
                case ModeDeJeu.Sprint:
                    return new ConfigPartie(mode, "Sprint", "10 minutes pour bâtir la meilleure ville possible.", 600, Equilibrage.ArgentDepart, true);
                case ModeDeJeu.Austerite:
                    return new ConfigPartie(mode, "Austérité", "30 minutes avec seulement 6 millions au départ.", 1800, 6000000f, true);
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
                Pour(ModeDeJeu.Sprint),
                Pour(ModeDeJeu.Austerite),
                Pour(ModeDeJeu.BacASable),
            };
        }
    }
}
