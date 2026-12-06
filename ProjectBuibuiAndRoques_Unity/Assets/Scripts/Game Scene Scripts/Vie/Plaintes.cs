using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Ce dont la ville se plaint le plus, compté sur les agents que l'on suit vraiment : les personnes du registre
/// (emploi, longueur du trajet, voisinage), celles qui attendent de pouvoir partir, les camions de livraison sur
/// la chaussée et les bâtiments qu'ils n'ont pas atteints. Les nombres sont des agents, pas des pourcentages.
/// </summary>
public static class Plaintes
{
    public struct Plainte
    {
        public int nombre;
        /// <summary>« habitant », « camion » ou « bâtiment » : accordé au nombre à l'affichage.</summary>
        public string qui;
        public string motif;

        public string Texte
        {
            get { return nombre + " " + qui + (nombre > 1 ? "s" : "") + " : " + motif; }
        }
    }

    /// <summary>Agrément sous lequel un logement est tenu pour pénible à vivre.</summary>
    const float VoisinagePenible = -15f;

    static readonly Dictionary<Amenagement, int> loin = new Dictionary<Amenagement, int>();
    static readonly Dictionary<Amenagement, bool> penible = new Dictionary<Amenagement, bool>();
    static readonly Dictionary<string, int> attentes = new Dictionary<string, int>();
    static readonly List<Circulation.Livraison> camions = new List<Circulation.Livraison>();

    /// <summary>Les motifs les plus fréquents, du plus au moins répandu.</summary>
    public static List<Plainte> Calculer(Ville v, int combien = 3)
    {
        List<Plainte> liste = new List<Plainte>();
        if (v == null) return liste;

        // --- Les personnes du registre.
        loin.Clear();
        penible.Clear();
        int sansEmploi = 0, malLoges = 0;
        foreach (Habitant h in v.Registre.Habitants)
        {
            if (h.Logement == null) continue;
            if (h.Emploi == null) sansEmploi++;
            else if (Ville.Distance(h.Logement.PosX, h.Logement.PosY, h.Logement.Taille, h.Emploi) > Pietons.MarcheMax)
            {
                int n;
                loin.TryGetValue(h.Emploi, out n);
                loin[h.Emploi] = n + 1;
            }
            bool mal;
            if (!penible.TryGetValue(h.Logement, out mal))
            {
                mal = v.AgrementEn(h.Logement.PosX, h.Logement.PosY, h.Logement.Taille, h.Logement) < VoisinagePenible;
                penible[h.Logement] = mal;
            }
            if (mal) malLoges++;
        }
        if (sansEmploi > 0) liste.Add(new Plainte { nombre = sansEmploi, qui = "habitant", motif = "sans emploi" });
        if (malLoges > 0) liste.Add(new Plainte { nombre = malLoges, qui = "habitant", motif = "voisinage pénible (usine ou centrale trop près)" });
        foreach (KeyValuePair<Amenagement, int> paire in loin)
            liste.Add(new Plainte { nombre = paire.Value, qui = "habitant", motif = "trajet trop long vers « " + paire.Key.NomAffiche + " »" });

        // --- Celles qui attendent de pouvoir partir.
        if (Pietons.Instance != null)
        {
            attentes.Clear();
            Pietons.Instance.CompterLesAttentes(attentes);
            foreach (KeyValuePair<string, int> paire in attentes)
            {
                string motif = paire.Key.Contains("chaussée") ? "voiture bloquée à la porte, chaussée pleine"
                    : paire.Key.Contains("rue se dégage") ? "rue trop encombrée pour sortir"
                    : paire.Key;
                liste.Add(new Plainte { nombre = paire.Value, qui = "habitant", motif = motif });
            }
        }

        // --- Les camions retenus, et les bâtiments qu'ils n'ont pas atteints.
        if (Circulation.Instance != null)
        {
            Circulation.Instance.Livraisons(camions);
            int retenus = 0;
            Vector3 somme = Vector3.zero;
            foreach (Circulation.Livraison c in camions)
            {
                if (!c.retenu) continue;
                retenus++;
                somme += c.position;
            }
            if (retenus > 0) liste.Add(new Plainte { nombre = retenus, qui = "camion", motif = "retenu" + (retenus > 1 ? "s" : "") + " dans un bouchon, " + Secteur(v, somme / retenus) });
        }
        int aLArret = v.BatimentsALArret;
        if (aLArret > 0) liste.Add(new Plainte { nombre = aLArret, qui = "bâtiment", motif = "à l'arrêt, le camion n'arrive pas" });

        liste.Sort((a, b) => b.nombre.CompareTo(a.nombre));
        if (liste.Count > combien) liste.RemoveRange(combien, liste.Count - combien);
        return liste;
    }

    /// <summary>Où se trouve un point sur la carte, en clair : « au nord », « au sud-est », « au centre ».</summary>
    public static string Secteur(Ville v, Vector3 point)
    {
        float cote = v.Map.Taille * Placement.TailleCase;
        float x = point.x / cote - 0.5f, z = point.z / cote - 0.5f;
        string ns = z > 0.12f ? "nord" : z < -0.12f ? "sud" : "";
        string eo = x > 0.12f ? "est" : x < -0.12f ? "ouest" : "";
        if (ns == "" && eo == "") return "au centre";
        if (ns == "") return "à l'" + eo;
        return "au " + ns + (eo != "" ? "-" + eo : "");
    }
}
