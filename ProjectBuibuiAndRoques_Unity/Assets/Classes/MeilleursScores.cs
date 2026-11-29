using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>
    /// Meilleur score du joueur pour chaque mode de jeu, conservé dans un petit fichier texte
    /// (une ligne « Mode=score » par mode). Un fichier absent ou illisible équivaut à aucun record.
    /// </summary>
    public class MeilleursScores
    {
        readonly string chemin;
        readonly Dictionary<ModeDeJeu, int> scores = new Dictionary<ModeDeJeu, int>();

        public MeilleursScores(string cheminFichier)
        {
            chemin = cheminFichier;
            Charger();
        }

        /// <summary>Meilleur score connu pour ce mode, 0 s'il n'y en a pas.</summary>
        public int Meilleur(ModeDeJeu mode)
        {
            int valeur;
            return scores.TryGetValue(mode, out valeur) ? valeur : 0;
        }

        /// <summary>
        /// Enregistre le score s'il bat le record du mode.
        /// </summary>
        /// <returns>Vrai si c'est un nouveau record.</returns>
        public bool Proposer(ModeDeJeu mode, int score)
        {
            if (score <= Meilleur(mode)) return false;
            scores[mode] = score;
            Sauvegarder();
            return true;
        }

        void Charger()
        {
            scores.Clear();
            if (string.IsNullOrEmpty(chemin) || !File.Exists(chemin)) return;
            string[] lignes;
            try
            {
                lignes = File.ReadAllLines(chemin);
            }
            catch (IOException)
            {
                return;
            }
            foreach (string ligne in lignes)
            {
                string[] morceaux = ligne.Split('=');
                if (morceaux.Length != 2) continue;
                ModeDeJeu mode;
                int valeur;
                if (!Enum.TryParse(morceaux[0].Trim(), out mode)) continue;
                if (!int.TryParse(morceaux[1].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out valeur)) continue;
                if (valeur > Meilleur(mode)) scores[mode] = valeur;
            }
        }

        void Sauvegarder()
        {
            if (string.IsNullOrEmpty(chemin)) return;
            List<string> lignes = new List<string>();
            foreach (KeyValuePair<ModeDeJeu, int> paire in scores)
                lignes.Add(paire.Key + "=" + paire.Value.ToString(CultureInfo.InvariantCulture));
            string dossier = Path.GetDirectoryName(chemin);
            if (!string.IsNullOrEmpty(dossier)) Directory.CreateDirectory(dossier);
            File.WriteAllLines(chemin, lignes.ToArray());
        }
    }
}
