using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Atelier;

/// <summary>
/// Construit, par le code, les modèles 3D des grands ensembles (Poor Dream, Clos des Tilleuls, Pool Résidence)
/// et de la desserte (gare ferroviaire, aéroport). Chacun devient un prefab ordinaire. Les bâtiments sont ceux
/// des packs du projet (immeubles à balcons, aérogare, tour de contrôle, hangar, piste, avions) ; l'atelier
/// dessine le terrain (parkings, pelouses, bassin, allées, mobilier) et la gare, qui n'est plus celle du pack. Relancer l'outil réécrit maillages,
/// matériaux et prefabs sans changer leurs identifiants.
/// </summary>
public static class FabriqueQuartiers
{
    const string Modeles = "Assets/Modeles";
    const string Materiaux = "Assets/Modeles/Materiaux";
    const string Arbres = "Assets/SimplePoly World/Prefab/Natures/Tree/";
    const string Voitures = "Assets/Prefabs/Vehicules/Voitures/";
    const string Immeubles = "Assets/SimplePoly World/Prefab/Urban/Buildings/";
    const string Aerodrome = "Assets/SimplePoly World/Prefab/Urban/Airport/";
    const string Avions = "Assets/SimplePoly World/Prefab/Urban/Vehicles/Air/";
    const string GareDuPack = "Assets/SimplePoly World/Prefab/Urban/Train Station/";
    const string Mobilier = "Assets/SimplePoly World/Prefab/Urban/Props/City Props/";
    const float sol = 0.3f;

    static readonly Dictionary<string, Color> couleurs = new Dictionary<string, Color>
    {
        { "Beton", new Color(0.62f, 0.62f, 0.63f) },
        { "Bitume", new Color(0.30f, 0.31f, 0.34f) },
        { "Pave", new Color(0.70f, 0.66f, 0.60f) },
        { "Enduit", new Color(0.90f, 0.88f, 0.83f) },
        { "Pierre", new Color(0.88f, 0.85f, 0.78f) },
        { "Brique", new Color(0.70f, 0.27f, 0.21f) },
        { "BrunNoir", new Color(0.24f, 0.19f, 0.17f) },
        { "Toit", new Color(0.33f, 0.35f, 0.40f) },
        { "Tuile", new Color(0.72f, 0.36f, 0.25f) },
        { "Vitre", new Color(0.42f, 0.55f, 0.66f) },
        { "Sombre", new Color(0.20f, 0.20f, 0.23f) },
        { "Metal", new Color(0.55f, 0.57f, 0.60f) },
        { "Herbe", new Color(0.47f, 0.62f, 0.35f) },
        { "Haie", new Color(0.28f, 0.45f, 0.25f) },
        { "Gravier", new Color(0.72f, 0.70f, 0.64f) },
        { "Jaune", new Color(0.88f, 0.74f, 0.26f) },
        { "Rouge", new Color(0.80f, 0.16f, 0.13f) },
        { "Blanc", new Color(0.95f, 0.95f, 0.93f) },
        { "Bleu", new Color(0.20f, 0.38f, 0.62f) },
        { "Creme", new Color(0.93f, 0.88f, 0.72f) },
        { "TuileOrange", new Color(0.82f, 0.43f, 0.27f) },
        { "Ocre", new Color(0.91f, 0.82f, 0.64f) },
        { "BoisClair", new Color(0.74f, 0.50f, 0.28f) },
        { "Zinc", new Color(0.44f, 0.54f, 0.53f) },
        { "Fonte", new Color(0.20f, 0.36f, 0.30f) },
        { "BriqueSombre", new Color(0.50f, 0.20f, 0.17f) },
        { "ToitClair", new Color(0.82f, 0.79f, 0.70f) },
        { "Turquoise", new Color(0.30f, 0.62f, 0.62f) },
        { "Garde", new Color(0.72f, 0.87f, 0.87f) },
        { "Piscine", new Color(0.25f, 0.66f, 0.80f) },
        { "PierreChaude", new Color(0.80f, 0.72f, 0.60f) },
        { "TuileRose", new Color(0.80f, 0.50f, 0.44f) },
        { "BrunRouge", new Color(0.50f, 0.24f, 0.20f) },
        { "TuileBrune", new Color(0.52f, 0.38f, 0.30f) },
        { "Bois", new Color(0.62f, 0.44f, 0.28f) },
        { "Ardoise", new Color(0.36f, 0.42f, 0.50f) },
    };

    static void Fabriquer(string dossier, string cheminPrefab, string nomCatalogue, int taille, int niveau, Type type, System.Action dessin, System.Action<Transform> ajouts = null)
    {
        Commencer();
        dessin();
        int sommets;
        GameObject racine = Assembler(dossier, Modeles + "/" + dossier, Materiaux, couleurs, out sommets);
        if (ajouts != null) ajouts(racine.transform);
        Enregistrer(racine, cheminPrefab, nomCatalogue, taille, niveau, type, sommets);
    }

    [MenuItem("City ShowDown/Construire les grands ensembles, la gare et l'aéroport")]
    public static void Construire()
    {
        Fabriquer("PoorDream", "Assets/Prefabs/Logements/Ouvriere/PoorDream.prefab", "Poor Dream", 6, 3, Type.Logement, DessinerPoorDream, InstallerPoorDream);
        Fabriquer("ClosDesTilleuls", "Assets/Prefabs/Logements/Moyenne/ClosDesTilleuls.prefab", "Clos des Tilleuls", 6, 3, Type.Logement, DessinerLeClos, PlanterLeClos);
        Fabriquer("PoolResidence", "Assets/Prefabs/Logements/Aisee/PoolResidence.prefab", "Pool Résidence", 9, 3, Type.Logement, DessinerPoolResidence, PlanterLaResidence);
        Fabriquer("GareFerroviaire", "Assets/Prefabs/Tertiaire/Tourisme/GareFerroviaire.prefab", "Gare ferroviaire", 4, 2, Type.Tourisme, DessinerLaGare, InstallerLaGare);
        Fabriquer("Aeroport", "Assets/Prefabs/Tertiaire/Tourisme/Aeroport.prefab", "Aéroport", 10, 3, Type.Tourisme, DessinerLAeroport, InstallerLAeroport);
    }

    /// <summary>Un lampadaire : un mât sombre et sa lanterne.</summary>
    static void Lampadaire(float x, float z, float versX, float versZ)
    {
        Cylindre("Sombre", x, sol, z, 0.1f, 5.5f, 6);
        Pose("Sombre", x + versX * 0.6f, sol + 5.4f, z + versZ * 0.6f, 0.2f + Mathf.Abs(versX) * 1.2f, 0.12f, 0.2f + Mathf.Abs(versZ) * 1.2f);
        Pose("Jaune", x + versX * 1.1f, sol + 5.28f, z + versZ * 1.1f, 0.4f, 0.12f, 0.4f);
    }

    /// <summary>Un banc de bois sur deux pieds de fonte (l'assise est à 0,45 m).</summary>
    static void Banc(float x, float z, bool leLongDeX)
    {
        float l = leLongDeX ? 2.2f : 0.6f, p = leLongDeX ? 0.6f : 2.2f;
        Pose("Sombre", x - (leLongDeX ? 0.8f : 0f), sol, z - (leLongDeX ? 0f : 0.8f), 0.14f, 0.4f, 0.14f);
        Pose("Sombre", x + (leLongDeX ? 0.8f : 0f), sol, z + (leLongDeX ? 0f : 0.8f), 0.14f, 0.4f, 0.14f);
        Pose("BrunNoir", x, sol + 0.38f, z, l, 0.1f, p);
    }

    /// <summary>Un massif : une bordure de pierre, de la terre, des fleurs.</summary>
    static void Massif(float x, float z, float largeur, float profondeur, string fleurs)
    {
        Pose("Pierre", x, sol, z, largeur, 0.3f, profondeur);
        Pose("Haie", x, sol + 0.3f, z, largeur - 0.4f, 0.25f, profondeur - 0.4f);
        for (float dx = -largeur / 2f + 0.7f; dx <= largeur / 2f - 0.6f; dx += 1.1f)
            Pose(fleurs, x + dx, sol + 0.55f, z, 0.45f, 0.22f, Mathf.Min(0.45f, profondeur - 0.6f));
    }

    static void Immeuble(Transform racine, string modele, string nom, float longueur, float x, float z, float cap)
    {
        AjouterModele(racine, Immeubles + modele + ".prefab", nom, longueur, new Vector3(x, sol, z), cap, false);
    }

    static void Arbre(Transform racine, string essence, string nom, float taille, float x, float z, float cap)
    {
        AjouterModele(racine, Arbres + "SPW_Natures_" + essence + ".prefab", nom, taille, new Vector3(x, sol, z), cap);
    }

    static readonly float[] QuatreCaps = { 0f, 180f, -90f, 90f };

    /// <summary>Une grille : des poteaux et deux lisses, d'un point à l'autre.</summary>
    static void Grille(string materiau, float x0, float z0, float x1, float z1, float hauteur, float pas = 3.6f)
    {
        float l = Mathf.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
        int n = Mathf.Max(1, Mathf.RoundToInt(l / pas));
        for (int i = 0; i <= n; i++)
            Pose(materiau, Mathf.Lerp(x0, x1, i / (float)n), sol, Mathf.Lerp(z0, z1, i / (float)n), 0.12f, hauteur, 0.12f);
        bool enX = Mathf.Abs(x1 - x0) > Mathf.Abs(z1 - z0);
        foreach (float y in new[] { hauteur - 0.12f, hauteur * 0.45f })
            Pose(materiau, (x0 + x1) / 2f, sol + y, (z0 + z1) / 2f, enX ? l : 0.06f, 0.06f, enX ? 0.06f : l);
    }

    #region Poor Dream (6 × 6 cases) : quatre tours de brique en croix, un terrain de basket

    /// <summary>Une tour de brique en croix : toit plat clair derrière son acrotère, édicule, fenêtres serrées.</summary>
    static void TourDeBrique(float x, float z, int etages)
    {
        const float pas = 2.7f;
        float H = etages * pas + 0.9f;
        Batiment(x, z);
        Pose("Brique", 0f, sol, 0f, 13f, H, 7f);
        Pose("Brique", 0f, sol, 0f, 7f, H, 13f);
        Pose("BriqueSombre", 0f, sol, 0f, 13.12f, 1.0f, 7.12f);
        Pose("BriqueSombre", 0f, sol, 0f, 7.12f, 1.0f, 13.12f);
        Pose("BriqueSombre", 0f, sol + H - 0.3f, 0f, 13.12f, 0.3f, 7.12f);
        Pose("BriqueSombre", 0f, sol + H - 0.3f, 0f, 7.12f, 0.3f, 13.12f);
        Pose("ToitClair", 0f, sol + H, 0f, 12.3f, 0.05f, 6.3f);
        Pose("ToitClair", 0f, sol + H, 0f, 6.3f, 0.05f, 12.3f);
        Pose("Brique", 0f, sol + H - 0.2f, 0f, 4.6f, 3.0f, 4.6f);
        Pose("ToitClair", 0f, sol + H + 2.8f, 0f, 4.9f, 0.14f, 4.9f);
        Pose("Metal", 4.4f, sol + H - 0.1f, 0.8f, 1.1f, 0.8f, 1.1f);
        Pose("Metal", -1.0f, sol + H - 0.1f, -4.6f, 0.9f, 0.6f, 1.3f);
        foreach (float cap in QuatreCaps)
        {
            // Le bout de chaque aile : trois fenêtres par étage ; la porte est au pied de l'aile côté rue.
            FacadeDe(13f, 13f, cap);
            for (int f = 0; f < etages; f++)
                foreach (float u in new[] { -2.2f, 0f, 2.2f })
                {
                    if (cap == 0f && f == 0 && u == 0f) continue;
                    Baie(u, sol + 1.3f + f * pas, 1.0f, 1.35f, "ToitClair");
                }
            // Les flancs, de part et d'autre du croisement : une fenêtre par étage.
            FacadeDe(7f, 7f, cap);
            for (int f = 0; f < etages; f++)
                foreach (float u in new[] { -5f, 5f })
                    Baie(u, sol + 1.3f + f * pas, 1.0f, 1.35f, "ToitClair");
        }
        Facade(0f, -6.5f, 0f);
        Plaque("Sombre", 0f, sol, 1.9f, 2.4f, -0.04f);
        Plaque("Vitre", 0f, sol + 0.2f, 1.3f, 2.0f, -0.06f);
        Pose("Beton", 0f, sol + 2.5f, -0.7f, 2.8f, 0.16f, 1.4f);
        RepereNormal();
    }

    static void DessinerPoorDream()
    {
        // Le trottoir fait le tour ; à l'intérieur, la pelouse pelée de la cité et ses allées de dalles.
        Pose("Pave", 0f, 0f, 0f, 57.6f, sol, 57.6f);
        Pose("Herbe", 0f, sol, 1.9f, 54.4f, 0.05f, 51.8f);
        Pose("Pave", 0.5f, sol, -7.2f, 2.0f, 0.08f, 34f);
        Pose("Pave", -6.5f, sol, 9.8f, 39f, 0.08f, 1.8f);
        Pose("Pave", -19f, sol, -7.6f, 1.8f, 0.08f, 6.2f);
        Pose("Pave", -9.2f, sol, -10.6f, 21.4f, 0.08f, 1.8f);
        Pose("Pave", 9f, sol, -11.6f, 1.8f, 0.08f, 6.4f);
        Pose("Pave", 20.5f, sol, -3.2f, 1.8f, 0.08f, 24f);
        Pose("Pave", -3f, sol, 11.1f, 1.8f, 0.08f, 1.0f);

        TourDeBrique(-19f, 2f, 14);
        TourDeBrique(-3f, 18f, 13);
        TourDeBrique(9f, -2f, 15);
        TourDeBrique(20.5f, 15.5f, 12);

        // Le terrain de basket, derrière son grillage.
        Pose("Bitume", -9f, sol, -18f, 16f, 0.09f, 9f);
        Pose("Blanc", -9f, sol + 0.09f, -22.2f, 15.2f, 0.02f, 0.12f);
        Pose("Blanc", -9f, sol + 0.09f, -13.8f, 15.2f, 0.02f, 0.12f);
        Pose("Blanc", -16.6f, sol + 0.09f, -18f, 0.12f, 0.02f, 8.4f);
        Pose("Blanc", -1.4f, sol + 0.09f, -18f, 0.12f, 0.02f, 8.4f);
        Pose("Blanc", -9f, sol + 0.09f, -18f, 0.12f, 0.02f, 8.4f);
        foreach (float cote in new[] { -1f, 1f })
        {
            float px = -9f + cote * 7.1f;
            Pose("Blanc", px - cote * 1.6f, sol + 0.09f, -18f, 0.12f, 0.02f, 3.2f);
            Pose("Blanc", px - cote * 0.8f, sol + 0.09f, -19.6f, 1.7f, 0.02f, 0.12f);
            Pose("Blanc", px - cote * 0.8f, sol + 0.09f, -16.4f, 1.7f, 0.02f, 0.12f);
            Pose("Metal", px, sol, -18f, 0.16f, 3.2f, 0.16f);
            Pose("Metal", px - cote * 0.45f, sol + 3.05f, -18f, 0.9f, 0.1f, 0.1f);
            Pose("Blanc", px - cote * 0.9f, sol + 2.6f, -18f, 0.08f, 1.0f, 1.5f);
            Pose("Rouge", px - cote * 1.25f, sol + 2.75f, -18f, 0.6f, 0.06f, 0.6f);
        }
        Grille("Metal", -17.4f, -22.9f, -1.6f, -22.9f, 3.2f, 2.6f);
        Grille("Metal", -17.4f, -13.1f, -0.6f, -13.1f, 3.2f, 2.6f);
        Grille("Metal", -17.4f, -22.9f, -17.4f, -13.1f, 3.2f, 2.45f);
        Grille("Metal", -0.6f, -19.6f, -0.6f, -13.1f, 3.2f, 2.2f);

        // Le parking, ouvert sur la rue.
        Pose("Bitume", 17.5f, sol, -19.9f, 21f, 0.06f, 10.2f);
        for (float x = 9f; x <= 26f; x += 3.4f)
            Pose("Blanc", x, sol + 0.06f, -17.6f, 0.14f, 0.02f, 4.8f);

        // La grille noire de la cité, des bancs, des lampadaires.
        Grille("Sombre", -27.6f, -24f, -1.2f, -24f, 1.7f);
        Grille("Sombre", 2.4f, -24f, 6.6f, -24f, 1.7f, 2.1f);
        Grille("Sombre", -27.6f, -24f, -27.6f, 27.6f, 1.7f);
        Grille("Sombre", 27.6f, -14.4f, 27.6f, 27.6f, 1.7f);
        Grille("Sombre", -27.6f, 27.6f, 27.6f, 27.6f, 1.7f);
        Banc(-6f, 8.2f, true);
        Banc(3.6f, 8.2f, true);
        Banc(2.4f, -9f, false);
        Lampadaire(2.2f, -22.6f, -1f, 0f);
        Lampadaire(-12f, 11.4f, 0f, -1f);
        Lampadaire(14f, 8f, -1f, 0f);
        Lampadaire(22.6f, -13.4f, 0f, -1f);
    }

    static void InstallerPoorDream(Transform racine)
    {
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture 1", 4.3f, new Vector3(10.7f, sol, -17.6f), 0f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color02.prefab", "Voiture 2", 4.3f, new Vector3(17.5f, sol, -17.6f), 180f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Pick Up Truck_Color02.prefab", "Voiture 3", 4.6f, new Vector3(24.3f, sol, -17.6f), 0f);
        float[,] arbres = { { -24f, -17f, 5.5f }, { -11f, -5f, 6.5f }, { -9f, 4f, 5f }, { -3.6f, 3.4f, 6f }, { -14f, 17f, 6f }, { -23f, 21f, 5f }, { 8.5f, 14f, 6.5f }, { 9f, 23.5f, 5f }, { 24f, 3f, 5.5f }, { 15.5f, -9.5f, 5f }, { 24.5f, -9f, 4.5f }, { -24f, -8f, 4.5f }, { 4.5f, -20f, 4f } };
        for (int i = 0; i < arbres.GetLength(0); i++)
            Arbre(racine, i % 3 == 0 ? "Tree_02" : i % 3 == 1 ? "Tree_01" : "Tree_03", "Arbre " + (i + 1), arbres[i, 2], arbres[i, 0], arbres[i, 1], i * 53f);
        AjouterModele(racine, Mobilier + "SPW_Urban_Props_Dumpster_01.prefab", "Benne 1", 2.2f, new Vector3(8.4f, sol, -23.6f), 0f);
        AjouterModele(racine, Mobilier + "SPW_Urban_Props_Dumpster_02.prefab", "Benne 2", 2.2f, new Vector3(11.2f, sol, -23.6f), 0f);
    }

    #endregion

    #region Clos des Tilleuls (6 × 6 cases) : un hameau de maisons toutes différentes autour d'un jardin

    /// <summary>
    /// Une maison : soubassement, murs, toit à deux pans, fenêtres sur les quatre faces et porte sur la façade.
    /// Le rez-de-chaussée peut avoir sa propre matière ; les fenêtres de façade peuvent porter des jardinières.
    /// </summary>
    static float Maison(float x, float z, float cap, float l, float p, int etages, float pas, string mur, string rez, string toit, float hToit, bool pignonSurRue, string volets, string fleurs)
    {
        float H = etages * pas;
        Batiment(x, z, cap);
        Pose("Pierre", 0f, sol, 0f, l + 0.16f, 0.5f, p + 0.16f);
        Pose(mur, 0f, sol, 0f, l, H, p);
        if (rez != null) Pose(rez, 0f, sol, 0f, l + 0.08f, pas, p + 0.08f);
        Toit(toit, mur, 0f, sol + H, 0f, l, p, hToit, pignonSurRue);
        foreach (float c in QuatreCaps)
        {
            float w = FacadeDe(l, p, c);
            float recul = rez != null ? -0.04f : 0f;
            int n = Mathf.Max(1, Mathf.RoundToInt(w / 3.2f));
            for (int i = 0; i < n; i++)
            {
                float u = (i + 0.5f) / n * w - w / 2f;
                for (int f = 0; f < etages; f++)
                {
                    float z0 = f == 0 ? recul : 0f, bas = sol + 1.0f + f * pas;
                    if (c == 0f && f == 0 && i == n / 2)
                    {
                        Arche("Pierre", u, sol, z0 - 0.03f, 1.6f, 2.5f);
                        Arche("BoisClair", u, sol, z0 - 0.06f, 1.25f, 2.33f);
                        continue;
                    }
                    if (c == 180f) { Baie(u, bas, 1.0f, 1.45f, "Blanc"); continue; }
                    Fenetre(u, bas, z0, 1.0f, 1.45f, "Blanc", volets);
                    if (fleurs != null && c == 0f)
                    {
                        Pose("BrunNoir", u, bas - 0.42f, z0 - 0.3f, 1.2f, 0.22f, 0.3f);
                        Pose(fleurs, u, bas - 0.2f, z0 - 0.3f, 1.05f, 0.16f, 0.24f);
                    }
                }
            }
        }
        Corps();
        return H;
    }

    static void DessinerLeClos()
    {
        Pose("Herbe", 0f, 0f, 0f, 57.6f, sol, 57.6f);
        // Les allées de gravier : de la rue au jardin, puis vers chaque porte.
        Pose("Gravier", 0f, sol, -13.4f, 2.4f, 0.05f, 30.8f);
        Pose("Gravier", -2f, sol, 2f, 26f, 0.05f, 2.2f);
        Pose("Gravier", -7f, sol, 6.6f, 2f, 0.05f, 7.4f);
        Pose("Gravier", -4.6f, sol, -14f, 9.4f, 0.05f, 1.8f);
        Pose("Gravier", 3.7f, sol, -15.4f, 7.6f, 0.05f, 1.8f);
        // La cour pavée où l'on gare les voitures.
        Pose("Pave", -20.4f, sol, -21.6f, 13.6f, 0.06f, 11.6f);

        // La grande maison de pierre : trois étages, volets, jardinières, pignon à colombages sur la rue.
        float H = Maison(11f, 9f, 0f, 14f, 11f, 3, 3.1f, "PierreChaude", null, "TuileRose", 5.6f, true, "BrunRouge", "Rouge");
        Facade(0f, -5.5f, 0f);
        Triangle("Creme", new Vector3(-6.7f, sol + H + 0.1f, -0.02f), new Vector3(6.7f, sol + H + 0.1f, -0.02f), new Vector3(0f, sol + H + 5.35f, -0.02f), Vector3.back);
        Plaque("BrunNoir", 0f, sol + H, 13.6f, 0.28f, -0.05f);
        foreach (float u in new[] { -4.4f, -2.2f, 0f, 2.2f, 4.4f })
            Plaque("BrunNoir", u, sol + H, 0.24f, 5.3f * (1f - Mathf.Abs(u) / 6.9f) - 0.1f, -0.05f);
        Plaque("BrunNoir", 0f, sol + H + 2.9f, 6.2f, 0.22f, -0.05f);
        Fenetre(-1.1f, sol + H + 1.1f, -0.04f, 0.8f, 1.2f, "Blanc", "BrunRouge");
        Fenetre(1.1f, sol + H + 1.1f, -0.04f, 0.8f, 1.2f, "Blanc", "BrunRouge");
        Corps();
        Cheminee("Brique", "Pierre", -4.2f, sol + H + 1.6f, 2.5f, 3.4f);
        Cheminee("Brique", "Pierre", 4.2f, sol + H + 1.6f, -1.5f, 3.4f);
        // Sa terrasse, sur une aile basse : balustrade de bois, table et parasol.
        Pose("PierreChaude", 9.2f, sol, -2.6f, 4.4f, 3.0f, 5.6f);
        Pose("Pierre", 9.2f, sol + 3.0f, -2.6f, 4.6f, 0.14f, 5.8f);
        Pose("BoisClair", 9.2f, sol + 3.14f, -5.4f, 4.6f, 0.85f, 0.1f);
        Pose("BoisClair", 11.45f, sol + 3.14f, -2.6f, 0.1f, 0.85f, 5.8f);
        Pose("Blanc", 9.4f, sol + 3.14f, -3f, 1.5f, 0.75f, 0.9f);
        Cylindre("Metal", 9.4f, sol + 3.14f, -3f, 0.05f, 2.3f, 6);
        Cone("Bleu", 9.4f, sol + 5.0f, -3f, 1.3f, 0.6f, 8);
        Facade(9.2f, -5.4f, 0f);
        Arche("BoisClair", 0f, sol, -0.03f, 1.3f, 2.3f);
        RepereNormal();

        // Le chalet : rez-de-chaussée de pierre, étage de bois, grand balcon sous le débord du toit.
        H = Maison(-7f, 15f, 0f, 12f, 9f, 2, 3.0f, "Bois", "Pierre", "TuileBrune", 3.4f, false, "BrunNoir", null);
        Pose("BoisClair", 0f, sol + 3.0f, -5.2f, 12.4f, 0.16f, 1.4f);
        Pose("BoisClair", 0f, sol + 3.16f, -5.85f, 12.4f, 0.9f, 0.1f);
        foreach (float u in new[] { -6f, -2f, 2f, 6f })
            Pose("BoisClair", u, sol, -5.8f, 0.2f, 3.0f, 0.2f);
        Cheminee("Brique", "Pierre", 3.4f, sol + H + 1.4f, 1.6f, 2.6f);
        RepereNormal();

        // Trois maisons claires à toit d'ardoise, de tailles différentes.
        H = Maison(-19f, 3f, -90f, 10f, 8f, 2, 3.0f, "Enduit", null, "Ardoise", 2.4f, false, null, null);
        Pose("Blanc", 0f, sol + 3.0f, -4.7f, 6.4f, 0.16f, 1.4f);
        Pose("Garde", 0f, sol + 3.16f, -5.35f, 6.4f, 0.85f, 0.06f);
        Pose("Garde", -3.17f, sol + 3.16f, -4.7f, 0.06f, 0.85f, 1.3f);
        Pose("Garde", 3.17f, sol + 3.16f, -4.7f, 0.06f, 0.85f, 1.3f);
        RepereNormal();
        H = Maison(-9f, -9f, 0f, 9f, 7f, 2, 2.8f, "Enduit", null, "Ardoise", 2.6f, true, null, null);
        Pose("Blanc", 0f, sol + 2.5f, -4.1f, 3.2f, 0.14f, 1.3f);
        Pose("Blanc", -1.45f, sol, -4.6f, 0.14f, 2.5f, 0.14f);
        Pose("Blanc", 1.45f, sol, -4.6f, 0.14f, 2.5f, 0.14f);
        RepereNormal();
        H = Maison(7f, -11f, 0f, 7f, 6f, 2, 2.7f, "Creme", null, "Ardoise", 2.2f, false, "Ardoise", null);
        Cheminee("Brique", "Pierre", 2f, sol + H + 0.9f, 1f, 1.8f);
        RepereNormal();

        // Le jardin du milieu : un banc, une lanterne, quelques rochers.
        Banc(-2f, 4.2f, true);
        Lampadaire(2.6f, 0.2f, -1f, 0f);
        Pyramide("Pierre", 22.5f, sol, -16f, 1.6f, 1.1f);
        Pyramide("Pierre", 23.6f, sol, -15f, 1.0f, 0.7f);
        Pyramide("Pierre", -3.4f, sol, 23.5f, 1.4f, 0.9f);
        Pyramide("Pierre", 2.4f, sol, -24.4f, 1.1f, 0.8f);
        // Sur la rue : une barrière blanche à gauche, une haie taillée à droite ; des haies basses autour.
        Grille("Blanc", -12.8f, -27.8f, -1.8f, -27.8f, 1.1f, 2.2f);
        Pose("Haie", 15f, sol, -27.6f, 26f, 1.1f, 1.1f);
        Pose("Haie", -28f, sol, 6.6f, 0.9f, 0.9f, 43f);
        Pose("Haie", 28f, sol, 0.6f, 0.9f, 0.9f, 55f);
        Pose("Haie", 0f, sol, 28f, 55f, 0.9f, 0.9f);
        Massif(18f, -8.6f, 5f, 1.6f, "Jaune");
    }

    static void PlanterLeClos(Transform racine)
    {
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color03.prefab", "Voiture 1", 4.3f, new Vector3(-23.4f, sol, -20.4f), 0f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture 2", 4.3f, new Vector3(-17.6f, sol, -20.4f), 180f);
        Arbre(racine, "Tree_Fir_01", "Arbre 1", 3.6f, -24.5f, -9.6f, 0f);
        Arbre(racine, "Tree_Fir_02", "Arbre 2", 2.6f, -3.4f, -19.5f, 40f);
        Arbre(racine, "Tree_Fir_01", "Arbre 3", 2.4f, 13.4f, -20.4f, 90f);
        Arbre(racine, "Tree_01", "Tilleul 1", 6.5f, 22f, -19.6f, 10f);
        Arbre(racine, "Tree_01", "Tilleul 2", 6f, -22.5f, 21.5f, 70f);
        Arbre(racine, "Tree_01", "Tilleul 3", 5.5f, 3.6f, 23.4f, 130f);
        Arbre(racine, "Tree_01", "Tilleul 4", 6f, 23.6f, 22.6f, 200f);
        Arbre(racine, "Tree_02", "Arbre 4", 4.2f, 3.6f, -21.4f, 30f);
        Arbre(racine, "Tree_02", "Arbre 5", 4.4f, 23.8f, 0.6f, 160f);
        Arbre(racine, "Tree_03", "Arbre 6", 4f, -10.6f, 4.6f, 250f);
        Arbre(racine, "Tree_03", "Arbre 7", 3.6f, 0.4f, 8.4f, 300f);
        float[,] buissons = { { -13.6f, -15.6f }, { 2.6f, -6.4f }, { 12.4f, -15.6f }, { -24f, 11f }, { 16f, 19.6f }, { -1.4f, 12f }, { 21.4f, -4.6f } };
        for (int i = 0; i < buissons.GetLength(0); i++)
            Arbre(racine, "Bush_01", "Buisson " + (i + 1), 2.2f + (i % 3) * 0.4f, buissons[i, 0], buissons[i, 1], i * 47f);
    }

    #endregion

    #region Pool Résidence (9 × 9 cases) : trois tours blanches à balcons de verre autour d'une grande piscine

    /// <summary>Une tour blanche tournée vers la piscine : deux avancées, un balcon filant entre elles, des baies turquoise, un toit en gradins.</summary>
    static void TourBlanche(float x, float z, float cap, int etages)
    {
        const float pas = 3.4f;
        float H = etages * pas + 0.6f;
        Batiment(x, z, cap);
        Pose("Blanc", 0f, sol, 0.8f, 21f, H, 16f);
        foreach (float c in new[] { -1f, 1f })
        {
            Pose("Blanc", c * 7.8f, sol, -8.6f, 5.4f, H, 3.2f);
            Pose("Blanc", c * 7.8f, sol + H, -8.4f, 5.8f, 0.4f, 3.8f);
        }
        Pose("Blanc", 0f, sol + H, 0.8f, 21.6f, 0.4f, 16.6f);
        Pose("Blanc", -3.4f, sol + H + 0.4f, 1.6f, 10f, 3.0f, 9f);
        Pose("Blanc", 5.4f, sol + H + 0.4f, 0.4f, 6.4f, 1.9f, 7f);
        Pose("Blanc", -3.4f, sol + H + 3.4f, 2f, 5.6f, 1.4f, 5f);
        Pose("Turquoise", -3.4f, sol + H + 0.9f, -2.94f, 6f, 1.6f, 0.1f);
        for (int f = 1; f < etages; f++)
        {
            float y = sol + f * pas;
            Pose("Blanc", 0f, y, -8.5f, 10.2f, 0.22f, 2.6f);
            Pose("Garde", 0f, y + 0.22f, -9.75f, 10.2f, 0.95f, 0.07f);
            foreach (float c in new[] { -1f, 1f })
            {
                Pose("Blanc", c * 11.4f, y, -3.6f, 1.8f, 0.22f, 6f);
                Pose("Garde", c * 12.27f, y + 0.22f, -3.6f, 0.07f, 0.95f, 6f);
            }
        }
        Facade(0f, -7.2f, 0f);
        for (int f = 0; f < etages; f++)
            Baie(0f, sol + 0.55f + f * pas, 9.4f, 2.4f, "Turquoise");
        foreach (float c in new[] { -1f, 1f })
        {
            Facade(c * 7.8f, -10.2f, 0f);
            for (int f = 0; f < etages; f++)
                Baie(0f, sol + 0.7f + f * pas, 3.4f, 2.2f, "Turquoise");
            Facade(c * 10.5f, 0.8f, c > 0f ? -90f : 90f);
            for (int f = 0; f < etages; f++)
                foreach (float u in new[] { -4.6f, 0.4f, 5.2f })
                    Baie(u, sol + 0.7f + f * pas, 2.8f, 2.2f, "Turquoise");
        }
        Facade(0f, 8.8f, 180f);
        for (int f = 0; f < etages; f++)
            foreach (float u in new[] { -7.5f, -2.5f, 2.5f, 7.5f })
                Baie(u, sol + 0.9f + f * pas, 2.4f, 1.9f, "Turquoise");
        RepereNormal();
    }

    static void Transat(float x, float z, bool enX)
    {
        Pose("Blanc", x, sol + 0.14f, z, enX ? 2.0f : 0.75f, 0.3f, enX ? 0.75f : 2.0f);
        Pose("Garde", x + (enX ? -0.7f : 0f), sol + 0.44f, z + (enX ? 0f : 0.7f), enX ? 0.6f : 0.75f, 0.25f, enX ? 0.75f : 0.6f);
    }

    static void DessinerPoolResidence()
    {
        Pose("Herbe", 0f, 0f, 0f, 87.6f, sol, 87.6f);
        // La plage de pierre claire autour du bassin, et les allées qui mènent aux trois halls et à la rue.
        Pose("Pierre", 0f, sol, -12f, 31f, 0.14f, 41f);
        Pose("Pierre", 19f, sol, -23f, 9f, 0.14f, 19f);
        Pose("Pierre", 14f, sol, 2f, 8f, 0.14f, 13f);
        Pose("Pave", -2f, sol, 13f, 4.4f, 0.1f, 10f);
        Pose("Pave", 0f, sol, -38.2f, 4.4f, 0.1f, 11.2f);
        // Le bassin en équerre, sa margelle blanche.
        Pose("Piscine", 0f, sol + 0.14f, -12f, 24f, 0.08f, 34f);
        Pose("Piscine", 17f, sol + 0.14f, -23f, 10f, 0.08f, 12f);
        Pose("Blanc", 5f, sol + 0.14f, -29.25f, 34.5f, 0.2f, 0.5f);
        Pose("Blanc", -12.25f, sol + 0.14f, -12f, 0.5f, 0.2f, 34f);
        Pose("Blanc", 0f, sol + 0.14f, 5.25f, 25f, 0.2f, 0.5f);
        Pose("Blanc", 12.25f, sol + 0.14f, -5.75f, 0.5f, 0.2f, 22.5f);
        Pose("Blanc", 17.25f, sol + 0.14f, -16.75f, 10.5f, 0.2f, 0.5f);
        Pose("Blanc", 22.25f, sol + 0.14f, -23f, 0.5f, 0.2f, 12.5f);
        // Une île plantée dans le bassin, l'échelle, des lignes d'eau claires.
        Pose("Blanc", 4f, sol + 0.14f, -4f, 4.4f, 0.24f, 3.4f);
        Pose("Haie", 4f, sol + 0.38f, -4f, 3.8f, 0.3f, 2.8f);
        foreach (float z in new[] { -24f, -17f, -10f })
            Pose("Garde", -2f, sol + 0.22f, z, 16f, 0.01f, 0.25f);
        Cylindre("Metal", -11.6f, sol + 0.1f, -26f, 0.05f, 1.1f, 6);
        Cylindre("Metal", -11.6f, sol + 0.1f, -25.2f, 0.05f, 1.1f, 6);
        // Transats et parasols sur la plage.
        for (int i = 0; i < 4; i++)
        {
            Transat(-14f, -24f + i * 6f, true);
            Transat(-14f, -22.6f + i * 6f, true);
            Cylindre("Metal", -14.4f, sol + 0.14f, -23.3f + i * 6f, 0.05f, 2.3f, 6);
            Cone(i % 2 == 0 ? "Blanc" : "Turquoise", -14.4f, sol + 2.2f, -23.3f + i * 6f, 1.4f, 0.6f, 8);
        }
        for (int i = 0; i < 3; i++)
        {
            Transat(15.4f + i * 2.6f, -14f, false);
            Transat(-8f + i * 5f, 7.4f, false);
        }
        TourBlanche(-26f, -4f, -90f, 13);
        TourBlanche(-2f, 28f, 0f, 15);
        TourBlanche(27f, 2f, 90f, 12);

        // Le parking des résidents, à droite de l'entrée.
        Pose("Bitume", 29.6f, sol, -37.6f, 24f, 0.06f, 10.4f);
        for (float x = 19.6f; x <= 40f; x += 3.4f)
            Pose("Blanc", x, sol + 0.06f, -35.4f, 0.14f, 0.02f, 5f);
        // La haie qui ferme la résidence, les lanternes des allées.
        Pose("Haie", -22.6f, sol, -42.8f, 40.4f, 1.3f, 1.2f);
        Pose("Haie", 9.6f, sol, -42.8f, 13.6f, 1.3f, 1.2f);
        Pose("Haie", -43f, sol, 0.6f, 1.2f, 1.3f, 85f);
        Pose("Haie", 43f, sol, 6.2f, 1.2f, 1.3f, 74f);
        Pose("Haie", 0f, sol, 43f, 85f, 1.3f, 1.2f);
        Lampadaire(-3.4f, -36f, 1f, 0f);
        Lampadaire(3.4f, -40f, -1f, 0f);
        Lampadaire(-5.6f, 11f, 1f, 0f);
        Lampadaire(16.4f, -31.6f, 0f, 1f);
        Lampadaire(-15.6f, 8f, 1f, 0f);
    }

    static void PlanterLaResidence(Transform racine)
    {
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Muscle Car_Color01.prefab", "Voiture 1", 4.3f, new Vector3(21.3f, sol, -35.4f), 0f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color03.prefab", "Voiture 2", 4.3f, new Vector3(28.1f, sol, -35.4f), 180f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Muscle Car_Color03.prefab", "Voiture 3", 4.3f, new Vector3(34.9f, sol, -35.4f), 0f);
        float[,] palmiers = { { -9f, -33.6f, 4.6f }, { 9f, -33.6f, 4.2f }, { 4f, -4f, 3.6f }, { 14f, -12.6f, 4.4f }, { -6f, 9.6f, 4.8f }, { 4.6f, 10f, 4.2f }, { 24.6f, -31f, 4.6f }, { -17.6f, -30f, 4.4f }, { 19f, 10.4f, 4f }, { -13.6f, 11.6f, 4.4f }, { 25f, -14.6f, 4.2f }, { -36f, -36f, 4.8f }, { -30f, -22f, 4.2f }, { 14f, -38f, 4f } };
        for (int i = 0; i < palmiers.GetLength(0); i++)
            Arbre(racine, i % 3 == 0 ? "Tree_Palm_01" : i % 3 == 1 ? "Tree_Palm_02" : "Tree_Palm_03", "Palmier " + (i + 1), palmiers[i, 2], palmiers[i, 0], palmiers[i, 1], i * 61f);
        float[,] arbres = { { -37f, 18f, 6f }, { -30f, 34f, 6.5f }, { -18f, 36f, 5f }, { 16f, 36f, 6f }, { 34f, 34f, 6.5f }, { 38f, 20f, 5f }, { -38f, -14f, 5f }, { 38f, -22f, 5.5f }, { -24f, -36f, 5.5f }, { 12f, 22f, 4.5f }, { -14f, 20f, 5f } };
        for (int i = 0; i < arbres.GetLength(0); i++)
            Arbre(racine, i % 2 == 0 ? "Tree_02" : "Tree_01", "Arbre " + (i + 1), arbres[i, 2], arbres[i, 0], arbres[i, 1], i * 43f);
        float[,] buissons = { { -18f, -34f }, { -12f, -37f }, { -30f, -30f }, { -38f, -26f }, { -20f, 12f }, { -10f, 14.6f }, { 8f, 14f }, { 20f, 16f }, { 36f, -12f }, { 40f, -4f }, { 26f, -27f }, { 8.6f, -38.6f }, { -36f, 8f }, { -38f, 30f }, { 26f, 38f }, { -8f, 39.6f }, { 18f, -3f }, { -17f, -17.6f } };
        for (int i = 0; i < buissons.GetLength(0); i++)
            Arbre(racine, "Bush_01", "Buisson " + (i + 1), 2.6f + (i % 4) * 0.5f, buissons[i, 0], buissons[i, 1], i * 37f);
    }

    #endregion

    #region Gare ferroviaire (4 × 4 cases)

    static void DessinerLaGare()
    {
        Pose("Pave", 0f, 0f, 0f, 37.6f, sol, 37.6f);
        // Le parvis : une chaussée pour les taxis, deux massifs, des bancs, un plan de la ville.
        Pose("Bitume", 0f, sol, -15.4f, 36f, 0.05f, 5.6f);
        for (float x = -15f; x <= 15f; x += 5f)
            Pose("Blanc", x, sol + 0.05f, -15.4f, 2.4f, 0.03f, 0.18f);
        Massif(-11f, -10.6f, 7f, 1.6f, "Rouge");
        Massif(11f, -10.6f, 7f, 1.6f, "Jaune");
        Banc(-5.2f, -11.4f, true);
        Banc(5.2f, -11.4f, true);
        Lampadaire(-17f, -11.6f, 1f, 0f);
        Lampadaire(17f, -11.6f, -1f, 0f);
        Pose("Bleu", -15.4f, sol, -9f, 1.6f, 2.2f, 0.2f);
        Pose("Blanc", -15.4f, sol + 0.5f, -9.12f, 1.3f, 1.4f, 0.04f);
        foreach (float cote in new[] { -1f, 1f })
        {
            Pose("Herbe", cote * 16.4f, sol, 3f, 4.4f, 0.05f, 8.4f);
            Pose("Pierre", cote * 2.9f, sol, -2.6f, 0.7f, 0.5f, 0.7f);       // deux pots de part et d'autre de l'entrée
            Pose("Haie", cote * 2.9f, sol + 0.5f, -2.6f, 0.55f, 0.6f, 0.55f);
        }

        // Le pavillon central, à étage, pignon sur la rue : la grande porte cintrée, l'horloge au fronton.
        Pose("Pierre", 0f, sol, 3f, 10.15f, 0.5f, 8.55f);
        Pose("Ocre", 0f, sol, 3f, 10f, 7f, 8.4f);
        Pose("Pierre", 0f, sol + 3.6f, 3f, 10.1f, 0.18f, 8.5f);
        Pose("Pierre", 0f, sol + 6.8f, 3f, 10.3f, 0.25f, 8.7f);
        foreach (float x in new[] { -4.82f, 4.82f })
            foreach (float z in new[] { -1.02f, 7.02f })
                Pose("Pierre", x, sol, z, 0.42f, 6.9f, 0.42f);
        Toit("TuileOrange", "Ocre", 0f, sol + 7.05f, 3f, 10f, 8.4f, 2.8f, true);
        Cheminee("Brique", "Pierre", -3f, sol + 7.9f, 5f, 2.2f);
        Cheminee("Brique", "Pierre", 3f, sol + 7.9f, 1f, 2.2f);
        foreach (float cap in new[] { 0f, 180f })
        {
            Repere(0f, cap == 0f ? -1.2f : 7.2f, cap);
            Arche("Pierre", 0f, sol, -0.03f, 2.7f, 3.3f);
            Arche("Vitre", 0f, sol, -0.06f, 2.2f, 3.05f);
            Pose("BoisClair", 0f, sol, -0.08f, 0.1f, 3.0f, 0.04f);
            Pose("BoisClair", 0f, sol + 2.0f, -0.08f, 2.2f, 0.1f, 0.04f);
            Fenetre(-3.1f, sol + 1.0f, 0f, 1.2f, 1.9f, "Blanc", "Blanc");
            Fenetre(3.1f, sol + 1.0f, 0f, 1.2f, 1.9f, "Blanc", "Blanc");
            foreach (float u in new[] { -3.1f, 0f, 3.1f })
                Fenetre(u, sol + 4.3f, 0f, 1.1f, 1.7f, "Blanc", "Blanc");
            Disque("Sombre", 0f, sol + 8.1f, -0.04f, 0.72f);
            Disque("Blanc", 0f, sol + 8.1f, -0.07f, 0.6f);
            Pose("Sombre", 0f, sol + 8.1f, -0.09f, 0.07f, 0.46f, 0.02f);
            Pose("Sombre", 0.17f, sol + 8.07f, -0.09f, 0.36f, 0.07f, 0.02f);
        }
        // L'auvent de l'entrée, côté rue, sur deux colonnes de fonte.
        Repere(0f, -1.2f, 0f);
        Incline("Zinc", "Sombre", 0f, -1.1f, 4.6f, 2.2f, sol + 3.38f, sol + 3.58f);
        Pose("Fonte", -2.1f, sol, -2.0f, 0.14f, 3.36f, 0.14f);
        Pose("Fonte", 2.1f, sol, -2.0f, 0.14f, 3.36f, 0.14f);
        RepereNormal();

        // Les deux ailes basses : la salle d'attente et les guichets, sous leurs toits de tuiles.
        foreach (float cote in new[] { -1f, 1f })
        {
            float cx = cote * 9.4f;
            Pose("Pierre", cx, sol, 3f, 8.95f, 0.5f, 6.55f);
            Pose("Ocre", cx, sol, 3f, 8.8f, 4f, 6.4f);
            Pose("Pierre", cx, sol + 3.85f, 3f, 9f, 0.22f, 6.7f);
            Toit("TuileOrange", "Ocre", cx, sol + 4.07f, 3f, 8.8f, 6.4f, 1.9f);
            Cheminee("Brique", "Pierre", cote * 11.6f, sol + 4.9f, 3.8f, 1.6f);
            foreach (float cap in new[] { 0f, 180f })
            {
                Repere(cx, cap == 0f ? -0.2f : 6.2f, cap);
                foreach (float u in new[] { -2.8f, 0f, 2.8f })
                {
                    bool porte = cap == 180f && u == 0f;
                    Arche("Pierre", u, sol + (porte ? 0f : 0.85f), -0.03f, 1.8f, porte ? 3.2f : 2.55f);
                    Arche(porte ? "BoisClair" : "Vitre", u, sol + (porte ? 0f : 0.95f), -0.06f, 1.45f, porte ? 3.0f : 2.3f);
                    if (porte) Pose("Vitre", u, sol + 1.3f, -0.08f, 0.9f, 0.9f, 0.04f);
                    else
                    {
                        Pose("Blanc", u, sol + 0.95f, -0.08f, 0.07f, 2.3f, 0.04f);
                        Pose("Blanc", u, sol + 2.4f, -0.08f, 1.45f, 0.07f, 0.04f);
                        Pose("Pierre", u, sol + 0.75f, -0.1f, 1.95f, 0.12f, 0.24f);
                    }
                }
            }
            Repere(cote * 13.8f, 3f, cote > 0f ? -90f : 90f);
            Fenetre(0f, sol + 1.0f, 0f, 1.2f, 1.7f, "Blanc", "Blanc");
            Disque("Sombre", 0f, sol + 4.9f, -0.04f, 0.35f);
            RepereNormal();
        }

        // Côté voie : le quai, sa marquise sur colonnes de fonte, la bande jaune au bord.
        Pose("Beton", 0f, sol, 13f, 36f, 0.12f, 11.2f);
        Pose("Jaune", 0f, sol + 0.12f, 17.7f, 36f, 0.03f, 0.3f);
        Incline("Zinc", "Sombre", 0f, 9.7f, 28.4f, 6.2f, sol + 3.55f, sol + 3.05f);
        Pose("Zinc", 0f, sol + 2.86f, 12.8f, 28.4f, 0.2f, 0.08f);
        foreach (float x in new[] { -13.4f, -6.7f, 0f, 6.7f, 13.4f })
        {
            Pose("Fonte", x, sol + 0.12f, 12.4f, 0.16f, 2.85f, 0.16f);
            Pose("Fonte", x, sol + 2.7f, 12.4f, 0.9f, 0.1f, 0.1f);
        }
        Lampadaire(-16.6f, 15.6f, 0f, -1f);
        Lampadaire(16.6f, 15.6f, 0f, -1f);
    }

    /// <summary>Les panneaux de quai du pack, deux taxis qui attendent, des bancs sous la marquise, des arbres.</summary>
    static void InstallerLaGare(Transform racine)
    {
        AjouterModele(racine, GareDuPack + "SPW_Urban_Train Station_Platform Sign_02.prefab", "Panneau 1", 2.7f, new Vector3(-10f, sol + 0.12f, 16.2f), 90f, false);
        AjouterModele(racine, GareDuPack + "SPW_Urban_Train Station_Platform Sign_01.prefab", "Panneau 2", 1.4f, new Vector3(10f, sol + 0.12f, 16.2f), 90f, false);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Taxi.prefab", "Voiture 1", 4.3f, new Vector3(-7f, sol, -15.4f), 90f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Taxi.prefab", "Voiture 2", 4.3f, new Vector3(-1f, sol, -15.4f), 90f);
        Arbre(racine, "Tree_01", "Arbre 1", 3f, -16.4f, -6f, 0f);
        Arbre(racine, "Tree_02", "Arbre 2", 3f, 16.4f, -6f, 70f);
        Arbre(racine, "Tree_Fir_01", "Arbre 3", 2.2f, -16.4f, 4.6f, 0f);
        Arbre(racine, "Tree_Fir_02", "Arbre 4", 2.2f, 16.6f, 1.6f, 40f);
        Arbre(racine, "Tree_02", "Arbre 5", 3.4f, 16.2f, 5.4f, 120f);
        AjouterModele(racine, Mobilier + "SPW_Urban_Props_Bench_01.prefab", "Banc 1", 2f, new Vector3(-9.4f, sol + 0.12f, 8.6f), 0f, false);
        AjouterModele(racine, Mobilier + "SPW_Urban_Props_Bench_01.prefab", "Banc 2", 2f, new Vector3(9.4f, sol + 0.12f, 8.6f), 0f, false);
    }

    #endregion

    #region Aéroport (10 × 10 cases)

    static void DessinerLAeroport()
    {
        // Le socle s'arrête où commence la piste du pack, qui apporte sa propre pelouse : deux surfaces à la même
        // hauteur se disputaient l'affichage. Sous la piste, le socle reste plus bas.
        Pose("Herbe", 0f, 0f, -36.55f, 97.6f, sol, 24.5f);
        Pose("Herbe", 0f, 0f, 12.25f, 97.6f, sol - 0.1f, 73.1f);
        // Le dépose-minute, côté rue, et les deux parkings de part et d'autre du hall.
        Pose("Bitume", 0f, sol, -45.6f, 96f, 0.05f, 6f);
        for (float x = -44f; x <= 44f; x += 6f)
            Pose("Blanc", x, sol + 0.05f, -45.6f, 3f, 0.03f, 0.18f);
        Pose("Pave", 0f, sol, -41.6f, 30f, 0.07f, 2.2f);
        foreach (float cote in new[] { -1f, 1f })
        {
            Pose("Bitume", cote * 26.5f, sol, -35.4f, 21f, 0.05f, 13.6f);
            for (float x = 17.5f; x <= 35.5f; x += 3f)
                Pose("Blanc", cote * x, sol + 0.05f, -32.2f, 0.16f, 0.03f, 5f);
            Pose("Haie", cote * 26.5f, sol, -27.6f, 21f, 0.9f, 1f);
            Lampadaire(cote * 16.6f, -36f, cote, 0f);
            Lampadaire(cote * 36.4f, -36f, -cote, 0f);
        }
        // Le pied de la tour de contrôle et le grillage qui ferme les pistes.
        Pose("Beton", 43f, sol, -34f, 9f, 0.12f, 9f);
        for (float x = -47f; x <= 47f; x += 6f)
        {
            if (Mathf.Abs(x) < 27f) continue;
            Cylindre("Metal", x, sol, -26.6f, 0.06f, 2.2f, 6);
        }
        Pose("Metal", -37.5f, sol + 2.1f, -26.6f, 21f, 0.06f, 0.06f);
        Pose("Metal", 37.5f, sol + 2.1f, -26.6f, 21f, 0.06f, 0.06f);
        // La manche à air, au bord de la piste.
        Cylindre("Metal", 45f, sol + 0.1f, 30f, 0.1f, 5f, 6);
        Pose("Rouge", 46.2f, sol + 4.5f, 30f, 2.4f, 0.6f, 0.6f);
        Pose("Blanc", 46.2f, sol + 4.5f, 30f, 0.8f, 0.62f, 0.62f);
    }

    /// <summary>
    /// L'aéroport du pack, à l'échelle de la parcelle : la piste et son tarmac au fond, l'aérogare et ses passerelles
    /// face à la rue, deux avions à leur porte, la tour de contrôle, le hangar et un hélicoptère.
    /// </summary>
    static void InstallerLAeroport(Transform racine)
    {
        // La piste du pack est modelée dans la longueur de z, sa bande à l'ouest : tournée d'un quart, la bande passe au fond.
        AjouterModele(racine, Aerodrome + "SPW_Urban_Airport_Runway.prefab", "Piste", 97.4f, new Vector3(0f, sol, 12.2f), 90f, false);
        AjouterModele(racine, Aerodrome + "SPW_Urban_Airport_Terminal.prefab", "Aerogare", 50f, new Vector3(0f, sol + 0.1f, -25.2f), 0f, false);
        AjouterModele(racine, Aerodrome + "SPW_Urban_Airport_Tower.prefab", "Tour", 7.4f, new Vector3(43f, sol + 0.12f, -34f), 0f, false);
        AjouterModele(racine, Aerodrome + "SPW_Urban_Airport_Hangar.prefab", "Hangar", 22f, new Vector3(38.6f, sol + 0.1f, -9f), 0f, false);
        AjouterModele(racine, Avions + "SPW_Vehicle_Air_Airplane_01.prefab", "Avion 1", 21f, new Vector3(-16.4f, sol + 0.1f, 2.6f), 180f, false);
        AjouterModele(racine, Avions + "SPW_Vehicle_Air_Airplane_03.prefab", "Avion 2", 21f, new Vector3(6.4f, sol + 0.1f, 2.6f), 180f, false);
        AjouterModele(racine, Avions + "SPW_Vehicle_Air_Helicopter_01.prefab", "Helicoptere", 8.4f, new Vector3(-39f, sol + 0.1f, -10f), 40f, false);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Taxi.prefab", "Voiture 1", 4.3f, new Vector3(-8f, sol, -44.4f), 90f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Bus_Color01.prefab", "Voiture 2", 9.4f, new Vector3(8f, sol, -44.4f), 90f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color01.prefab", "Voiture 3", 4.3f, new Vector3(-28f, sol, -32.2f), 0f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color02.prefab", "Voiture 4", 4.3f, new Vector3(-22f, sol, -32.2f), 180f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Car_Color03.prefab", "Voiture 5", 4.3f, new Vector3(25f, sol, -32.2f), 0f);
        AjouterModele(racine, Voitures + "SPW_Vehicle_Land_Muscle Car_Color02.prefab", "Voiture 6", 4.3f, new Vector3(34f, sol, -32.2f), 180f);
        Arbre(racine, "Tree_02", "Arbre 1", 3f, -45.5f, -40f, 0f);
        Arbre(racine, "Tree_01", "Arbre 2", 3f, 37f, -41.4f, 80f);
    }

    #endregion
}
