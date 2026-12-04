using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ProjectRoquesAndBuiBui
{
    /// <summary>Les trois ressources échangées à la bourse régionale, dans l'ordre des tableaux.</summary>
    public enum RessourceRegionale { Eau, Energie, Nourriture }

    public enum TypeJalon { Population, Bonheur, Gare, Hopital, TroisDefis, Excedent }

    /// <summary>
    /// Ce qu'une ville dit d'elle à la région à la fin de chaque mois. C'est tout ce qui circule en duel :
    /// chaque ville tourne chez son joueur, seules ces quelques grandeurs sont partagées.
    /// </summary>
    public class ResumeMensuel
    {
        public int Joueur;
        public string Nom = "";
        public int Tour;
        public int PopulationAisee, PopulationMoyenne, PopulationOuvriere;
        public float Bonheur;
        public int Score;
        /// <summary>Production moins consommation, par ressource : positif, c'est un surplus à vendre ; négatif, un besoin.</summary>
        public float[] Solde = new float[3];
        /// <summary>Ce qui attire les nouveaux arrivants : le bonheur, moins le poids de l'impôt.</summary>
        public float Attrait;
        /// <summary>Caps franchis ce mois-ci, un bit par <see cref="TypeJalon"/>.</summary>
        public int Jalons;
        /// <summary>Tampon du dernier bilan de trimestre : -1 aucun, 0 florissant, 1 sous tension.</summary>
        public int Tampon = -1;
        /// <summary>La ville accepte d'acheter à la bourse ce qui lui manque.</summary>
        public bool Importe = true;
        /// <summary>Mandat clos : le score est définitif.</summary>
        public bool Termine;

        public int Population { get { return PopulationAisee + PopulationMoyenne + PopulationOuvriere; } }

        public bool AFranchi(TypeJalon jalon) { return (Jalons & (1 << (int)jalon)) != 0; }

        public string Ecrire()
        {
            return string.Join(";", new[]
            {
                Joueur.ToString(), Trame.Proteger(Nom), Tour.ToString(), PopulationAisee.ToString(), PopulationMoyenne.ToString(), PopulationOuvriere.ToString(),
                Trame.Nombre(Bonheur), Score.ToString(), Trame.Nombre(Solde[0]), Trame.Nombre(Solde[1]), Trame.Nombre(Solde[2]), Trame.Nombre(Attrait),
                Jalons.ToString(), Tampon.ToString(), Importe ? "1" : "0", Termine ? "1" : "0",
            });
        }

        public static ResumeMensuel Lire(string texte)
        {
            string[] c = texte.Split(';');
            if (c.Length < 16) return null;
            try
            {
                ResumeMensuel r = new ResumeMensuel();
                r.Joueur = int.Parse(c[0]); r.Nom = c[1]; r.Tour = int.Parse(c[2]);
                r.PopulationAisee = int.Parse(c[3]); r.PopulationMoyenne = int.Parse(c[4]); r.PopulationOuvriere = int.Parse(c[5]);
                r.Bonheur = Trame.Lire(c[6]); r.Score = int.Parse(c[7]);
                r.Solde[0] = Trame.Lire(c[8]); r.Solde[1] = Trame.Lire(c[9]); r.Solde[2] = Trame.Lire(c[10]);
                r.Attrait = Trame.Lire(c[11]); r.Jalons = int.Parse(c[12]); r.Tampon = int.Parse(c[13]);
                r.Importe = c[14] == "1"; r.Termine = c[15] == "1";
                return r;
            }
            catch (FormatException) { return null; }
            catch (OverflowException) { return null; }
        }
    }

    /// <summary>Un objectif commun : le premier maire à le franchir rafle le tampon, et le verrouille pour les autres.</summary>
    public class Jalon
    {
        public TypeJalon Type;
        public string Nom;
        /// <summary>Numéro du joueur qui l'a remporté, ou -1 s'il est encore à prendre.</summary>
        public int Detenteur = -1;
        public string NomDuDetenteur = "";
        public int Tour;
    }

    /// <summary>Ce que la région rend à une ville pour le mois : ses échanges à la bourse et sa part des arrivants.</summary>
    public class PartRegionale
    {
        public int Joueur;
        /// <summary>Quantités reçues de la bourse, par ressource.</summary>
        public float[] Achete = new float[3];
        /// <summary>Quantités vendues à la bourse, par ressource.</summary>
        public float[] Vendu = new float[3];
        /// <summary>Recette nette du mois : ventes moins achats.</summary>
        public float Argent;
        /// <summary>Multiplicateur des arrivées d'habitants (1 = part normale).</summary>
        public float Migration = 1f;
    }

    /// <summary>Le verdict de la région pour un mois : prix, échanges, parts migratoires, jalons et état des villes.</summary>
    public class VerdictRegional
    {
        public int Tour;
        public float[] Prix = new float[3];
        public float[] Offre = new float[3];
        public float[] Demande = new float[3];
        public List<PartRegionale> Parts = new List<PartRegionale>();
        public List<Jalon> Jalons = new List<Jalon>();
        public List<ResumeMensuel> Villes = new List<ResumeMensuel>();

        public PartRegionale PartDe(int joueur)
        {
            foreach (PartRegionale p in Parts) if (p.Joueur == joueur) return p;
            return null;
        }

        public string Ecrire()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append(Tour);
            for (int r = 0; r < 3; r++) sb.Append(';').Append(Trame.Nombre(Prix[r])).Append(';').Append(Trame.Nombre(Offre[r])).Append(';').Append(Trame.Nombre(Demande[r]));
            sb.Append('#');
            for (int i = 0; i < Parts.Count; i++)
            {
                PartRegionale p = Parts[i];
                if (i > 0) sb.Append('/');
                sb.Append(p.Joueur);
                for (int r = 0; r < 3; r++) sb.Append(';').Append(Trame.Nombre(p.Achete[r])).Append(';').Append(Trame.Nombre(p.Vendu[r]));
                sb.Append(';').Append(Trame.Nombre(p.Argent)).Append(';').Append(Trame.Nombre(p.Migration));
            }
            sb.Append('#');
            for (int i = 0; i < Jalons.Count; i++)
            {
                Jalon j = Jalons[i];
                if (i > 0) sb.Append('/');
                sb.Append((int)j.Type).Append(';').Append(';').Append(j.Detenteur).Append(';').Append(Trame.Proteger(j.NomDuDetenteur)).Append(';').Append(j.Tour);
            }
            sb.Append('#');
            for (int i = 0; i < Villes.Count; i++)
            {
                if (i > 0) sb.Append('/');
                sb.Append(Villes[i].Ecrire());
            }
            return sb.ToString();
        }

        public static VerdictRegional Lire(string texte)
        {
            string[] blocs = texte.Split('#');
            if (blocs.Length < 4) return null;
            try
            {
                VerdictRegional v = new VerdictRegional();
                string[] c = blocs[0].Split(';');
                v.Tour = int.Parse(c[0]);
                for (int r = 0; r < 3; r++)
                {
                    v.Prix[r] = Trame.Lire(c[1 + r * 3]); v.Offre[r] = Trame.Lire(c[2 + r * 3]); v.Demande[r] = Trame.Lire(c[3 + r * 3]);
                }
                if (blocs[1].Length > 0)
                    foreach (string ligne in blocs[1].Split('/'))
                    {
                        string[] p = ligne.Split(';');
                        PartRegionale part = new PartRegionale { Joueur = int.Parse(p[0]) };
                        for (int r = 0; r < 3; r++) { part.Achete[r] = Trame.Lire(p[1 + r * 2]); part.Vendu[r] = Trame.Lire(p[2 + r * 2]); }
                        part.Argent = Trame.Lire(p[7]); part.Migration = Trame.Lire(p[8]);
                        v.Parts.Add(part);
                    }
                if (blocs[2].Length > 0)
                    foreach (string ligne in blocs[2].Split('/'))
                    {
                        string[] j = ligne.Split(';');
                        v.Jalons.Add(new Jalon { Type = (TypeJalon)int.Parse(j[0]), Nom = j[1], Detenteur = int.Parse(j[2]), NomDuDetenteur = j[3], Tour = int.Parse(j[4]) });
                    }
                if (blocs[3].Length > 0)
                    foreach (string ligne in blocs[3].Split('/'))
                    {
                        ResumeMensuel r = ResumeMensuel.Lire(ligne);
                        if (r != null) v.Villes.Add(r);
                    }
                return v;
            }
            catch (FormatException) { return null; }
            catch (IndexOutOfRangeException) { return null; }
            catch (OverflowException) { return null; }
        }
    }

    /// <summary>Écriture des messages du duel : des nombres sans virgule locale, des noms sans séparateur.</summary>
    public static class Trame
    {
        public static string Nombre(float v) { return v.ToString("0.###", CultureInfo.InvariantCulture); }

        public static float Lire(string s) { return float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture); }

        /// <summary>Retire d'un nom tout ce qui sert de séparateur dans les messages, et le borne à 20 caractères.</summary>
        public static string Proteger(string nom)
        {
            if (nom == null) return "";
            StringBuilder sb = new StringBuilder();
            foreach (char c in nom)
                if (c != ';' && c != '/' && c != '#' && c != '|' && c != ',' && c != ':' && c != '<' && c != '>' && !char.IsControl(c)) sb.Append(c);
            string propre = sb.ToString().Trim();
            return propre.Length > 20 ? propre.Substring(0, 20) : propre;
        }
    }

    /// <summary>
    /// L'arbitre du duel, tenu par l'hôte. Il ne voit pas les villes, seulement leurs résumés mensuels, et rend
    /// trois choses : les prix et les échanges de la bourse, la part de chaque ville dans les arrivées d'habitants,
    /// et l'attribution des jalons au premier arrivé.
    /// </summary>
    public class Region
    {
        readonly List<Jalon> jalons = new List<Jalon>();
        readonly int nombreDeTours;

        public List<Jalon> Jalons { get { return jalons; } }

        public Region(int graine, int nombreDeTours)
        {
            this.nombreDeTours = nombreDeTours;
            List<TypeJalon> paquet = new List<TypeJalon>((TypeJalon[])Enum.GetValues(typeof(TypeJalon)));
            Random hasard = new Random(graine * 31 + 977);
            // Toujours un jalon de taille, puis deux autres tirés par la graine.
            jalons.Add(new Jalon { Type = TypeJalon.Population, Nom = NomDuJalon(TypeJalon.Population, nombreDeTours) });
            paquet.Remove(TypeJalon.Population);
            for (int k = 0; k < 2; k++)
            {
                int i = hasard.Next(paquet.Count);
                jalons.Add(new Jalon { Type = paquet[i], Nom = NomDuJalon(paquet[i], nombreDeTours) });
                paquet.RemoveAt(i);
            }
        }

        /// <summary>Population à atteindre pour le jalon de taille : 2 000 habitants sur un mandat de 120 mois.</summary>
        public static int PopulationDuJalon(int nombreDeTours)
        {
            float echelle = nombreDeTours > 0 ? nombreDeTours / 120f : 1f;
            return Math.Max(100, (int)(Math.Round(Equilibrage.PopulationDuJalon * echelle / 50f) * 50));
        }

        /// <summary>Population qu'il faut pour que le jalon du bonheur compte : un hameau ravi ne suffit pas.</summary>
        public static int PopulationPourLeBonheur(int nombreDeTours)
        {
            return Math.Max(50, PopulationDuJalon(nombreDeTours) / 4);
        }

        public static string NomDuJalon(TypeJalon type, int nombreDeTours)
        {
            switch (type)
            {
                case TypeJalon.Population: return "Premier à " + Texte.Nombre(PopulationDuJalon(nombreDeTours)) + " habitants";
                case TypeJalon.Bonheur: return "Premier à " + Equilibrage.BonheurDuJalon + " % de bonheur avec " + Texte.Nombre(PopulationPourLeBonheur(nombreDeTours)) + " habitants";
                case TypeJalon.Gare: return "Premier à ouvrir une gare routière";
                case TypeJalon.Hopital: return "Premier à ouvrir un hôpital";
                case TypeJalon.TroisDefis: return "Premier à remporter trois défis";
                default: return "Premier à dégager " + Texte.Nombre(Equilibrage.ExcedentDuJalon) + " par mois";
            }
        }

        static float PrixLocal(int ressource)
        {
            return ressource == 0 ? Equilibrage.PrixEau : ressource == 1 ? Equilibrage.PrixEnergie : Equilibrage.PrixNourriture;
        }

        static float PrixALExport(int ressource)
        {
            return ressource == 0 ? Equilibrage.ExportEau : ressource == 1 ? Equilibrage.ExportEnergie : Equilibrage.ExportNourriture;
        }

        /// <summary>
        /// Prix d'une ressource à la bourse : son prix en ville, multiplié par la tension entre ce que les villes
        /// demandent et ce que les autres ont en trop. Sans demande, il retombe au prix de l'export.
        /// </summary>
        public static float PrixDeMarche(int ressource, float offre, float demande)
        {
            if (demande <= 0f) return PrixALExport(ressource);
            float tension = offre > 0f ? demande / offre : Equilibrage.TensionMaxDeLaBourse;
            float coef = Math.Max(Equilibrage.TensionMinDeLaBourse, Math.Min(Equilibrage.TensionMaxDeLaBourse, 0.5f + tension));
            return Math.Max(PrixALExport(ressource), PrixLocal(ressource) * coef);
        }

        /// <summary>Rend le verdict du mois à partir du dernier résumé connu de chaque ville encore en jeu.</summary>
        public VerdictRegional Juger(int tour, List<ResumeMensuel> villes)
        {
            VerdictRegional v = new VerdictRegional { Tour = tour };
            foreach (ResumeMensuel r in villes) v.Parts.Add(new PartRegionale { Joueur = r.Joueur });
            v.Villes.AddRange(villes);

            // La bourse : chaque surplus est vendu au prorata, chaque besoin servi au prorata.
            for (int res = 0; res < 3; res++)
            {
                float offre = 0f, demande = 0f;
                foreach (ResumeMensuel r in villes)
                {
                    if (r.Termine) continue;
                    if (r.Solde[res] > 0f) offre += r.Solde[res];
                    else if (r.Importe) demande += -r.Solde[res];
                }
                float prix = PrixDeMarche(res, offre, demande);
                v.Prix[res] = prix; v.Offre[res] = offre; v.Demande[res] = demande;
                float echange = Math.Min(offre, demande);
                if (echange <= 0f) continue;
                for (int i = 0; i < villes.Count; i++)
                {
                    ResumeMensuel r = villes[i];
                    if (r.Termine) continue;
                    PartRegionale part = v.Parts[i];
                    if (r.Solde[res] > 0f)
                    {
                        float q = echange * r.Solde[res] / offre;
                        part.Vendu[res] = q;
                        // Le surplus était déjà bradé à l'export : la bourse paie la différence.
                        part.Argent += q * (prix - PrixALExport(res));
                    }
                    else if (r.Importe && r.Solde[res] < 0f)
                    {
                        float q = echange * -r.Solde[res] / demande;
                        part.Achete[res] = q;
                        part.Argent -= q * prix;
                    }
                }
            }

            // Le tir à la corde migratoire : la part de chacun suit son attrait rapporté à la moyenne.
            float somme = 0f;
            int actifs = 0;
            foreach (ResumeMensuel r in villes)
                if (!r.Termine) { somme += Math.Max(Equilibrage.AttraitMin, r.Attrait); actifs++; }
            if (actifs >= 2)
            {
                float moyenne = somme / actifs;
                for (int i = 0; i < villes.Count; i++)
                    if (!villes[i].Termine)
                        v.Parts[i].Migration = Math.Max(Equilibrage.MigrationMin, Math.Min(Equilibrage.MigrationMax, Math.Max(Equilibrage.AttraitMin, villes[i].Attrait) / moyenne));
            }

            // Les jalons : au premier arrivé. Le même mois, le meilleur score l'emporte, puis l'ordre d'arrivée au salon.
            foreach (Jalon j in jalons)
            {
                if (j.Detenteur >= 0) continue;
                ResumeMensuel gagnant = null;
                foreach (ResumeMensuel r in villes)
                    if (r.AFranchi(j.Type) && (gagnant == null || r.Score > gagnant.Score || (r.Score == gagnant.Score && r.Joueur < gagnant.Joueur))) gagnant = r;
                if (gagnant == null) continue;
                j.Detenteur = gagnant.Joueur;
                j.NomDuDetenteur = gagnant.Nom;
                j.Tour = tour;
            }
            foreach (Jalon j in jalons)
                v.Jalons.Add(new Jalon { Type = j.Type, Nom = j.Nom, Detenteur = j.Detenteur, NomDuDetenteur = j.NomDuDetenteur, Tour = j.Tour });
            return v;
        }
    }
}
