using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static Atelier;

/// <summary>
/// Construit le modèle 3D de la caserne de pompiers, entièrement par le code, avec les formes de
/// l'<see cref="Atelier"/> : des boîtes, un toit en pyramide et quelques cylindres. Le résultat est un prefab
/// ordinaire (Assets/Prefabs/Tertiaire/Administratif/Caserne.prefab), utilisé comme les autres.
/// Relancer l'outil réécrit maillages, matériaux et prefab sans changer leurs identifiants.
/// Le camion garé dans la cour est celui du pack de véhicules.
/// </summary>
public static class FabriqueCaserne
{
    const string Dossier = "Assets/Modeles/Caserne";
    const string CheminPrefab = "Assets/Prefabs/Tertiaire/Administratif/Caserne.prefab";
    const string CheminCamion = "Assets/Prefabs/Vehicules/Voitures/SPW_Vehicle_Land_Fire Truck.prefab";
    public const string Nom = "Caserne de pompiers";

    static readonly Dictionary<string, Color> couleurs = new Dictionary<string, Color>
    {
        { "Beton", new Color(0.62f, 0.62f, 0.63f) },
        { "Brique", new Color(0.70f, 0.27f, 0.21f) },
        { "BriqueSombre", new Color(0.58f, 0.22f, 0.18f) },
        { "Pierre", new Color(0.88f, 0.85f, 0.78f) },
        { "Porte", new Color(0.80f, 0.79f, 0.74f) },
        { "Vitre", new Color(0.42f, 0.55f, 0.66f) },
        { "Sombre", new Color(0.20f, 0.20f, 0.23f) },
        { "Toit", new Color(0.33f, 0.35f, 0.40f) },
        { "Rouge", new Color(0.80f, 0.16f, 0.13f) },
        { "Jaune", new Color(0.88f, 0.74f, 0.26f) },
    };

    /// <summary>
    /// Le dessin de la caserne. L'emprise fait 20 × 20 (deux cases de côté), centrée sur l'origine ;
    /// la façade et la cour donnent sur l'avant (z négatif).
    /// </summary>
    static void Dessiner()
    {
        const float sol = 0.3f;      // dessus de la dalle
        const float facade = -1f;    // z de la façade
        const float fond = 8f;       // z du mur arrière

        // Dalle de la parcelle, et marquage de la cour devant les portes.
        Pose("Beton", 0f, 0f, 0f, 17.2f, sol, 17.2f);
        foreach (float x in new[] { -7.75f, -4.2f, -0.75f, 2.7f })
            Pose("Jaune", x, sol, -4.7f, 0.18f, 0.04f, 6.6f);

        // ----- Remise des véhicules : trois travées -----
        const float hRemise = 5.6f;
        Pose("Brique", -2.5f, sol, 3.5f, 11f, hRemise, fond - facade);
        Pose("Pierre", -2.5f, sol + hRemise, 3.5f, 11.3f, 0.45f, fond - facade + 0.3f);       // acrotère
        Pose("Toit", -2.5f, sol + hRemise + 0.45f, 3.5f, 10.5f, 0.06f, fond - facade - 0.5f);  // étanchéité
        Pose("Pierre", -2.5f, sol + 4.55f, facade - 0.1f, 10.4f, 0.5f, 0.2f);                  // bandeau au-dessus des portes
        foreach (float x in new[] { -5.95f, -2.5f, 0.95f })
        {
            Pose("Porte", x, sol, facade - 0.08f, 2.9f, 4.1f, 0.16f);
            foreach (float y in new[] { 1.0f, 2.0f })
                Pose("Sombre", x, sol + y, facade - 0.12f, 2.9f, 0.07f, 0.16f);                 // lames de la porte sectionnelle
            Pose("Vitre", x, sol + 2.9f, facade - 0.12f, 2.3f, 0.6f, 0.16f);                    // hublots
            Pose("Rouge", x, sol + 4.1f, facade - 0.1f, 3.1f, 0.22f, 0.2f);                     // linteau rouge
        }
        // Quelques blocs techniques sur le toit.
        Pose("Beton", -5f, sol + hRemise + 0.5f, 5f, 1.6f, 0.8f, 1.6f);
        Pose("Sombre", -5f, sol + hRemise + 1.3f, 5f, 1.2f, 0.12f, 1.2f);
        Pose("Beton", -0.5f, sol + hRemise + 0.5f, 2.5f, 1.0f, 0.6f, 2.2f);

        // ----- Aile des bureaux et du dortoir : deux niveaux -----
        const float hAile = 7.6f;
        Pose("Brique", 5.5f, sol, 3.5f, 5f, hAile, fond - facade);
        Pose("Pierre", 5.5f, sol + hAile, 3.5f, 5.3f, 0.45f, fond - facade + 0.3f);
        Pose("Toit", 5.5f, sol + hAile + 0.45f, 3.5f, 4.5f, 0.06f, fond - facade - 0.5f);
        Pose("Pierre", 5.5f, sol + 3.7f, facade - 0.06f, 5.1f, 0.25f, 0.12f);                   // bandeau d'étage
        // Façade : la porte d'entrée et une fenêtre, deux fenêtres à l'étage.
        Pose("Sombre", 4.3f, sol, facade - 0.06f, 1.3f, 2.5f, 0.12f);
        Pose("Pierre", 4.3f, sol + 2.5f, facade - 0.3f, 1.9f, 0.14f, 0.7f);                     // auvent
        Pose("Vitre", 6.7f, sol + 1.1f, facade - 0.06f, 1.5f, 1.5f, 0.12f);
        foreach (float x in new[] { 4.3f, 6.7f })
            Pose("Vitre", x, sol + 4.6f, facade - 0.06f, 1.5f, 1.6f, 0.12f);
        // Pignon : trois fenêtres par niveau.
        foreach (float z in new[] { 0.9f, 3.5f, 6.1f })
            foreach (float y in new[] { 1.1f, 4.6f })
                Pose("Vitre", 8.06f, sol + y, z, 0.12f, 1.5f, 1.4f);
        Pose("Pierre", 8.06f, sol + 3.7f, 3.5f, 0.12f, 0.25f, fond - facade + 0.1f);

        // ----- Tour de séchage des tuyaux, à l'arrière -----
        const float hTour = 13.2f;
        Pose("BriqueSombre", -6.4f, sol, 6.4f, 3.4f, hTour, 3.4f);
        Pose("Pierre", -6.4f, sol + hTour, 6.4f, 3.9f, 0.4f, 3.9f);
        Pyramide("Toit", -6.4f, sol + hTour + 0.4f, 6.4f, 4.3f, 2.3f);
        Pose("Pierre", -6.4f, sol + 9.2f, 6.4f, 3.6f, 0.25f, 3.6f);
        // Une baie sous le toit sur chaque face, et une meurtrière plus bas en façade.
        Pose("Sombre", -6.4f, sol + 10.4f, 6.4f - 1.72f, 1.3f, 2.0f, 0.1f);
        Pose("Sombre", -6.4f, sol + 10.4f, 6.4f + 1.72f, 1.3f, 2.0f, 0.1f);
        Pose("Sombre", -6.4f - 1.72f, sol + 10.4f, 6.4f, 0.1f, 2.0f, 1.3f);
        Pose("Sombre", -6.4f + 1.72f, sol + 10.4f, 6.4f, 0.1f, 2.0f, 1.3f);
        Pose("Sombre", -6.4f + 1.72f, sol + 7.2f, 6.4f, 0.1f, 1.3f, 0.5f);
        Pose("Sombre", -6.4f, sol + 7.2f, 6.4f - 1.72f, 0.5f, 1.3f, 0.1f);

        // ----- Cour : mât et fanion, borne d'incendie, muret -----
        Cylindre("Pierre", 7.6f, sol, -7.2f, 0.09f, 8.2f, 6);
        Pose("Rouge", 6.75f, sol + 7.0f, -7.2f, 1.6f, 1.0f, 0.05f);
        Cylindre("Rouge", 5.4f, sol, -7.6f, 0.24f, 0.75f, 8);
        Cylindre("Rouge", 5.4f, sol + 0.75f, -7.6f, 0.15f, 0.2f, 8);
        Pose("Rouge", 5.4f, sol + 0.42f, -7.6f, 0.7f, 0.16f, 0.16f);
        Pose("Pierre", 8.3f, sol, 3.5f - 6.2f, 0.3f, 0.9f, 3.2f);
        Pose("Pierre", -8.3f, sol, -4.7f, 0.3f, 0.9f, 7f);
    }

    /// <summary>Gare le camion du pack dans la travée du milieu, le nez vers la rue, ramené à une longueur donnée.</summary>
    static void GarerLeCamion(Transform racine)
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(CheminCamion);
        if (source == null) { Debug.LogWarning("Camion de pompiers introuvable : " + CheminCamion); return; }
        GameObject camion = Object.Instantiate(source);
        camion.name = "Camion";
        // Seule l'apparence nous intéresse : ni conduite, ni collisions.
        foreach (MonoBehaviour script in camion.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(script);
        foreach (Collider collision in camion.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collision);
        foreach (Rigidbody corps in camion.GetComponentsInChildren<Rigidbody>(true)) Object.DestroyImmediate(corps);

        camion.transform.position = Vector3.zero;
        camion.transform.rotation = Quaternion.identity;
        Bounds volume;
        if (!Placement.Volume(camion, out volume)) { Object.DestroyImmediate(camion); return; }
        bool enLong = volume.size.z >= volume.size.x;
        camion.transform.rotation = Quaternion.Euler(0f, enLong ? 180f : 90f, 0f);
        camion.transform.localScale *= 6.2f / Mathf.Max(volume.size.x, volume.size.z);
        Placement.Volume(camion, out volume);
        Vector3 cible = new Vector3(-2.5f, 0.3f, -5.2f);
        camion.transform.position += new Vector3(cible.x - volume.center.x, cible.y - volume.min.y, cible.z - volume.center.z);
        camion.transform.SetParent(racine, true);
        Debug.Log("Caserne : camion garé, volume " + volume.size);
    }

    [MenuItem("City ShowDown/Construire le modèle de la caserne")]
    public static void Construire()
    {
        Commencer();
        Dessiner();
        int sommets;
        GameObject racine = Assembler("Caserne", Dossier, Dossier, couleurs, out sommets);
        GarerLeCamion(racine.transform);
        Enregistrer(racine, CheminPrefab, Nom, 2, 1, Type.BatimentAdministartif, sommets);
    }
}
