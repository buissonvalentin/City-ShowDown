using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ProjectRoquesAndBuiBui;
using UnityEditor;
using UnityEngine;

namespace CityShowdown.Tests.Banc
{
    /// <summary>
    /// Banc d'essai de l'équilibrage : fait jouer plusieurs profils de joueurs simulés dans chaque mode
    /// et écrit un rapport chiffré. À lancer depuis le menu « City ShowDown » de l'éditeur, ou en ligne
    /// de commande avec -executeMethod CityShowdown.Tests.Banc.BancEquilibrage.EcrireRapport.
    /// </summary>
    public static class BancEquilibrage
    {
        public const string CheminRapport = "Logs/equilibrage-rapport.txt";

        public static List<ProfilBot> Profils()
        {
            return new List<ProfilBot>
            {
                ProfilBot.Inactifs(),
                ProfilBot.Debutant(),
                ProfilBot.Moyen(),
                ProfilBot.Bon(),
                ProfilBot.Expert(),
                ProfilBot.BonServices(),
                ProfilBot.ExpertServices(),
                ProfilBot.ImpotsPlus5(),
                ProfilBot.Fiscaliste(),
                ProfilBot.SansServices(),
            };
        }

        [MenuItem("City ShowDown/Banc d'équilibrage")]
        public static void EcrireRapport()
        {
            string rapport = Rapport();
            File.WriteAllText(CheminRapport, rapport, Encoding.UTF8);
            Debug.Log("Rapport d'équilibrage écrit dans " + Path.GetFullPath(CheminRapport));
        }

        public static string Rapport()
        {
            StringBuilder sb = new StringBuilder();
            foreach (ModeDeJeu mode in new[] { ModeDeJeu.ContreLaMontre, ModeDeJeu.Sprint, ModeDeJeu.Austerite })
            {
                ConfigPartie config = ConfigPartie.Pour(mode);
                sb.AppendLine("==================== " + config.Nom + " (" + config.NombreDeTours + " tours, " + Texte.Nombre(config.ArgentDepart) + " au départ)");
                foreach (ProfilBot profil in Profils())
                    Decrire(sb, BotJoueur.Jouer(config, profil));
            }
            return sb.ToString();
        }

        static void Decrire(StringBuilder sb, ResultatPartie r)
        {
            Ville v = r.Ville;
            Score s = r.Score;
            sb.AppendLine();
            sb.AppendLine("--- " + r.Profil.Nom + " (" + r.Profil.ClicsParTour + " clics/tour, " + r.BatimentsConstruits + " bâtiments)");
            sb.AppendLine(string.Format("  SCORE {0}  = pop {1} + argent {2} + revenu {3} + bonheur {4} + défis {5}",
                Texte.Nombre(s.Total), Texte.Nombre(s.PointsPopulation), Texte.Nombre(s.PointsArgent), Texte.Nombre(s.PointsRevenu), Texte.Nombre(s.PointsBonheur), Texte.Nombre(s.PointsDefis)));
            sb.AppendLine(string.Format("  population {0} (aisés {1}, moyens {2}, ouvriers {3})  logements {4}  chômage {5}",
                Texte.Nombre(v.Population), Texte.Nombre(v.PopulationAisee), Texte.Nombre(v.PopulationMoyenne), Texte.Nombre(v.PopulationOuvriere), Texte.Nombre(v.CapaciteLogement), Texte.Nombre(v.PersonneChomage)));
            sb.AppendLine(string.Format("  argent {0} (minimum {1})  revenu {2}/tour",
                Texte.Nombre(v.Argent), Texte.Nombre(r.ArgentMinimum), Texte.NombreSigne(v.Revenu)));
            sb.AppendLine(string.Format("  bonheur {0} (aisés {1}, moyens {2}, ouvriers {3})  culture {4}  attractivité {5}",
                Texte.Pourcent(v.Bonheur), Texte.Pourcent(v.BonheurAisee), Texte.Pourcent(v.BonheurMoyenne), Texte.Pourcent(v.BonheurOuvriere), Texte.Pourcent(v.Culture), Texte.Pourcent(v.Attractivite)));

            StringBuilder defis = new StringBuilder();
            foreach (Defi d in v.Defis)
                if (d.Remporte) defis.Append(d.Nom + " (tour " + d.TourRemporte + "), ");
            sb.AppendLine("  défis : " + (defis.Length == 0 ? "aucun" : defis.ToString().TrimEnd(',', ' ')));

            StringBuilder suivi = new StringBuilder("  suivi : ");
            foreach (PointDeSuivi p in r.Suivi)
                if (p.Tour % 20 == 0)
                    suivi.Append(string.Format("t{0} pop {1} / {2}M / {3}k  ", p.Tour, p.Population, Math.Round(p.Argent / 1e6f, 1), Math.Round(p.Revenu / 1e3f)));
            sb.AppendLine(suivi.ToString());
        }
    }
}
