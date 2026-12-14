using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Atelier;

/// <summary>
/// Construit le modèle 3D de la caserne de pompiers, entièrement par le code, avec les formes de
/// l'<see cref="Atelier"/> : une remise à trois portes cintrées sous un toit de tuiles, une tour d'angle coiffée
/// d'un drapeau, une annexe à pan de bois. Le résultat est un prefab ordinaire
/// (Assets/Prefabs/Tertiaire/Administratif/Caserne.prefab), utilisé comme les autres.
/// Relancer l'outil réécrit maillages, matériaux et prefab sans changer leurs identifiants.
/// Les camions de la cour et les arbres sont ceux des packs.
/// </summary>
public static class FabriqueCaserne
{
    const string Dossier = "Assets/Modeles/Caserne";
    const string CheminPrefab = "Assets/Prefabs/Tertiaire/Administratif/Caserne.prefab";
    const string CheminCamion = "Assets/Prefabs/Vehicules/Voitures/SPW_Vehicle_Land_Fire Truck.prefab";
    const string Arbres = "Assets/SimplePoly World/Prefab/Natures/Tree/";
    public const string Nom = "Caserne de pompiers";
    const float sol = 0.3f;

    static readonly Dictionary<string, Color> couleurs = new Dictionary<string, Color>
    {
        { "Beton", new Color(0.66f, 0.65f, 0.62f) },
        { "Enduit", new Color(0.91f, 0.86f, 0.74f) },
        { "Pierre", new Color(0.80f, 0.76f, 0.67f) },
        { "Brique", new Color(0.70f, 0.27f, 0.21f) },
        { "TuileOrange", new Color(0.84f, 0.40f, 0.27f) },
        { "Creme", new Color(0.93f, 0.88f, 0.72f) },
        { "Bois", new Color(0.50f, 0.34f, 0.22f) },
        { "Metal", new Color(0.62f, 0.64f, 0.66f) },
        { "Vitre", new Color(0.42f, 0.55f, 0.66f) },
        { "Sombre", new Color(0.20f, 0.20f, 0.23f) },
        { "Rouge", new Color(0.80f, 0.16f, 0.13f) },
        { "Jaune", new Color(0.88f, 0.74f, 0.26f) },
        { "Blanc", new Color(0.95f, 0.95f, 0.93f) },
        { "Bleu", new Color(0.20f, 0.30f, 0.62f) },
        { "Haie", new Color(0.28f, 0.45f, 0.25f) },
    };

    /// <summary>Une lucarne sur le versant avant d'un toit : sa joue, sa petite fenêtre, son toit à deux pans.</summary>
    static void Lucarne(float x, float bas, float zFacade, float largeur)
    {
        Pose("Enduit", x, bas, zFacade + 0.8f, largeur, 1.3f, 1.6f);
        Toit("TuileOrange", "Enduit", x, bas + 1.3f, zFacade + 0.9f, largeur, 1.8f, 0.5f, true, 0.15f);
        Repere(x, zFacade, 0f);
        Fenetre(0f, bas + 0.5f, 0f, largeur - 0.45f, 0.65f, "Rouge", null, 0);
        RepereNormal();
    }

    /// <summary>
    /// Le dessin de la caserne. L'emprise fait deux cases de côté, centrée sur l'origine ; la façade et la cour
    /// donnent sur l'avant (z négatif).
    /// </summary>
    static void Dessiner()
    {
        // Dalle de la parcelle, et marquage de la cour devant les portes.
        Pose("Beton", 0f, 0f, 0f, 17.2f, sol, 17.2f);
        foreach (float x in new[] { -8.2f, -5.0f, -1.8f, 1.4f })
            Pose("Blanc", x, sol, -4.9f, 0.14f, 0.03f, 6.4f);

        // ----- La remise : trois portes cintrées, un étage de chambrées, un toit de tuiles à quatre pans -----
        const float cx = -3.4f, cz = 3.2f, facade = -1.0f;
        Pose("Pierre", cx, sol, cz, 9.75f, 0.6f, 8.55f);
        Pose("Enduit", cx, sol, cz, 9.6f, 6.6f, 8.4f);
        Pose("Pierre", cx, sol + 4.25f, cz, 9.75f, 0.22f, 8.55f);
        Pose("Pierre", cx, sol + 6.4f, cz, 10.0f, 0.3f, 8.8f);
        Croupe("TuileOrange", cx, sol + 6.7f, cz, 9.6f, 8.4f, 2.7f, 4.6f);
        Cheminee("Brique", "Pierre", -5.6f, sol + 8.3f, 4.2f, 1.9f);
        Cheminee("Brique", "Pierre", -1.2f, sol + 8.3f, 2.4f, 1.9f);
        Repere(cx, facade, 0f);
        foreach (float u in new[] { -3.2f, 0f, 3.2f })
        {
            Arche("Pierre", u, sol, -0.03f, 3.0f, 4.05f, 10);
            Arche("Rouge", u, sol, -0.06f, 2.6f, 3.85f, 10);
            foreach (float y in new[] { 0.9f, 1.8f })
                Pose("Sombre", u, sol + y, -0.07f, 2.6f, 0.06f, 0.04f);
            Pose("Vitre", u, sol + 2.1f, -0.08f, 2.0f, 0.5f, 0.04f);
            Pose("Rouge", u, sol + 2.1f, -0.1f, 0.07f, 0.5f, 0.04f);
        }
        foreach (float u in new[] { -3.9f, -2.3f, -0.8f, 0.8f, 2.3f, 3.9f })
            Fenetre(u, sol + 4.75f, 0f, 0.8f, 1.4f, "Rouge");
        foreach (float u in new[] { -1.6f, 1.6f })
        {
            Pose("Sombre", u, sol + 3.55f, -0.2f, 0.22f, 0.4f, 0.3f);
            Pose("Jaune", u, sol + 3.45f, -0.2f, 0.16f, 0.12f, 0.2f);
        }
        Repere(cx - 4.8f, cz, 90f);
        foreach (float u in new[] { -2.6f, 0f, 2.6f })
        {
            Fenetre(u, sol + 1.5f, 0f, 0.9f, 1.5f, "Rouge");
            Fenetre(u, sol + 4.75f, 0f, 0.8f, 1.4f, "Rouge");
        }
        Repere(cx, cz + 4.2f, 180f);
        foreach (float u in new[] { -3.2f, 0f, 3.2f })
            Fenetre(u, sol + 4.75f, 0f, 0.8f, 1.4f, "Rouge");
        RepereNormal();
        // Deux lucarnes, et au milieu le fronton de l'horloge.
        Lucarne(-6.3f, sol + 6.7f, facade + 0.2f, 1.0f);
        Lucarne(-0.5f, sol + 6.7f, facade + 0.2f, 1.0f);
        Pose("Enduit", cx, sol + 6.7f, facade + 0.4f, 1.9f, 1.7f, 1.2f);
        Toit("TuileOrange", "Enduit", cx, sol + 8.4f, facade + 0.5f, 1.9f, 1.4f, 0.7f, true, 0.2f);
        Repere(cx, facade - 0.2f, 0f);
        Disque("Pierre", 0f, sol + 7.55f, -0.03f, 0.64f);
        Disque("Blanc", 0f, sol + 7.55f, -0.05f, 0.5f);
        Pose("Sombre", 0f, sol + 7.55f, -0.07f, 0.05f, 0.38f, 0.02f);
        Pose("Sombre", 0.13f, sol + 7.53f, -0.07f, 0.3f, 0.05f, 0.02f);
        RepereNormal();

        // ----- La tour d'angle : la porte des bureaux, un balcon, un toit pointu, le drapeau -----
        const float tx = 3.2f, tz = 0.5f, hTour = 10.4f;
        Pose("Enduit", tx, sol, tz, 3.4f, hTour, 3.8f);
        foreach (int cote in new[] { -1, 1 })
            foreach (int bout in new[] { -1, 1 })
                Pose("Pierre", tx + cote * 1.55f, sol, tz + bout * 1.75f, 0.42f, hTour, 0.42f);
        Pose("Pierre", tx, sol + 4.25f, tz, 3.6f, 0.2f, 4.0f);
        Pose("Pierre", tx, sol + 7.4f, tz, 3.6f, 0.2f, 4.0f);
        Pose("Pierre", tx, sol + hTour - 0.15f, tz, 3.9f, 0.35f, 4.3f);
        Pyramide("TuileOrange", tx, sol + hTour + 0.2f, tz, 4.5f, 3.4f);
        Cylindre("Metal", tx, sol + hTour + 3.4f, tz, 0.05f, 2.6f, 6);
        Pose("Bleu", tx + 0.24f, sol + hTour + 5.2f, tz, 0.38f, 0.75f, 0.04f);
        Pose("Blanc", tx + 0.62f, sol + hTour + 5.2f, tz, 0.38f, 0.75f, 0.04f);
        Pose("Rouge", tx + 1.0f, sol + hTour + 5.2f, tz, 0.38f, 0.75f, 0.04f);
        Repere(tx, tz - 1.9f, 0f);
        Arche("Pierre", 0f, sol, -0.03f, 1.5f, 2.75f);
        Arche("Rouge", 0f, sol, -0.06f, 1.15f, 2.55f);
        Pose("Vitre", 0f, sol + 1.6f, -0.08f, 0.7f, 0.5f, 0.04f);
        Fenetre(0f, sol + 4.95f, 0f, 1.0f, 1.7f, "Rouge");
        Pose("Pierre", 0f, sol + 4.6f, -0.45f, 2.0f, 0.14f, 0.8f);
        Pose("Sombre", 0f, sol + 5.4f, -0.83f, 2.0f, 0.06f, 0.05f);
        foreach (float u in new[] { -0.97f, -0.5f, 0f, 0.5f, 0.97f })
            Pose("Sombre", u, sol + 4.74f, -0.83f, 0.05f, 0.7f, 0.05f);
        foreach (float u in new[] { -0.55f, 0.55f })
            Fenetre(u, sol + 8.0f, 0f, 0.6f, 1.4f, "Rouge");
        Repere(tx + 1.7f, tz, -90f);
        Fenetre(0f, sol + 4.95f, 0f, 0.9f, 1.6f, "Rouge");
        Fenetre(0f, sol + 8.0f, 0f, 0.8f, 1.4f, "Rouge");
        Repere(tx, tz + 1.9f, 180f);
        Fenetre(0f, sol + 8.0f, 0f, 0.8f, 1.4f, "Rouge");
        RepereNormal();
        Lucarne(tx, sol + hTour + 0.2f, tz - 1.9f, 0.95f);
        Cylindre("TuileOrange", tx - 1.0f, sol, tz - 2.3f, 0.26f, 0.45f, 8);
        Cylindre("Haie", tx - 1.0f, sol + 0.45f, tz - 2.3f, 0.32f, 0.4f, 7);
        Cylindre("TuileOrange", tx + 1.0f, sol, tz - 2.3f, 0.26f, 0.45f, 8);
        Cylindre("Haie", tx + 1.0f, sol + 0.45f, tz - 2.3f, 0.32f, 0.4f, 7);

        // ----- L'annexe : un garage sous un pignon à pan de bois -----
        const float ax = 6.75f, az = 2.6f;
        Pose("Pierre", ax, sol, az, 3.65f, 0.5f, 6.55f);
        Pose("Enduit", ax, sol, az, 3.5f, 3.4f, 6.4f);
        Toit("TuileOrange", "Creme", ax, sol + 3.4f, az, 3.5f, 6.4f, 2.0f, true, 0.2f);
        Repere(ax, az - 3.2f, 0f);
        Pose("Metal", 0f, sol, -0.05f, 2.5f, 2.4f, 0.08f);
        foreach (float y in new[] { 0.6f, 1.2f, 1.8f })
            Pose("Sombre", 0f, sol + y, -0.08f, 2.5f, 0.05f, 0.04f);
        Pose("Blanc", 0f, sol + 2.62f, -0.06f, 2.3f, 0.45f, 0.06f);
        Pose("Rouge", 0f, sol + 2.74f, -0.1f, 1.6f, 0.2f, 0.03f);
        Pose("Bois", 0f, sol + 3.4f, -0.04f, 3.5f, 0.14f, 0.06f);
        Pose("Bois", 0f, sol + 3.4f, -0.04f, 0.12f, 1.9f, 0.06f);
        foreach (float u in new[] { -0.95f, 0.95f })
            Pose("Bois", u, sol + 3.4f, -0.04f, 0.12f, 0.85f, 0.06f);
        Repere(ax + 1.75f, az, -90f);
        foreach (float u in new[] { -1.6f, 1.6f })
            Fenetre(u, sol + 1.2f, 0f, 0.9f, 1.3f, "Rouge");
        RepereNormal();

        // ----- La cour : borne d'incendie, haie taillée, muret -----
        Cylindre("Rouge", 1.9f, sol, -7.7f, 0.24f, 0.75f, 8);
        Cylindre("Rouge", 1.9f, sol + 0.75f, -7.7f, 0.15f, 0.2f, 8);
        Pose("Rouge", 1.9f, sol + 0.42f, -7.7f, 0.7f, 0.16f, 0.16f);
        Pose("Pierre", 6.8f, sol, -8.0f, 3.4f, 0.35f, 1.0f);
        Pose("Haie", 6.8f, sol + 0.35f, -8.0f, 3.2f, 0.8f, 0.8f);
        Pose("Pierre", -8.4f, sol, -4.8f, 0.3f, 0.9f, 7.2f);
    }

    static void Garer(Transform racine)
    {
        AjouterModele(racine, CheminCamion, "Camion 1", 6.2f, new Vector3(-6.6f, sol, -4.9f), 180f);
        AjouterModele(racine, CheminCamion, "Camion 2", 6.2f, new Vector3(-0.2f, sol, -5.3f), 180f);
        AjouterModele(racine, Arbres + "SPW_Natures_Tree_01.prefab", "Arbre 1", 2.2f, new Vector3(7.5f, sol, -5.4f), 0f);
        AjouterModele(racine, Arbres + "SPW_Natures_Tree_03.prefab", "Arbre 2", 2.0f, new Vector3(5.7f, sol, -6.0f), 70f);
    }

    [MenuItem("City ShowDown/Construire le modèle de la caserne")]
    public static void Construire()
    {
        Commencer();
        Dessiner();
        int sommets;
        GameObject racine = Assembler("Caserne", Dossier, Dossier, couleurs, out sommets);
        Garer(racine.transform);
        Enregistrer(racine, CheminPrefab, Nom, 2, 1, Type.BatimentAdministartif, sommets);
    }
}
