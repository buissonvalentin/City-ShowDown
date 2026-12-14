using System.Collections.Generic;
using ProjectRoquesAndBuiBui;
using UnityEngine;

/// <summary>
/// Fond animé de la page d'accueil : une petite ville posée derrière le menu, faite des modèles du jeu
/// (dont les bâtiments de services), où des voitures circulent pendant que la caméra se promène lentement.
/// La vue passe par le même filtre « carnet de croquis » que la partie. Tout est construit à l'ouverture
/// du menu, loin de la carte, et disparaît avec lui quand la partie commence.
/// </summary>
public class VitrineAccueil : MonoBehaviour
{
    /// <summary>Coin de la vitrine dans le monde : loin de la carte de jeu.</summary>
    static readonly Vector3 Origine = new Vector3(-6000f, 0f, -6000f);
    const int RueY = 10, RueArriereY = 15, Longueur = 42, TraverseX = 19;
    static readonly Color Papier = new Color(0.93f, 0.89f, 0.78f);

    class Voiture
    {
        public Transform t;
        public float vitesse;
        public bool versLEst;
        public float voie;
    }

    Transform racine;
    Camera vue;
    readonly List<Voiture> voitures = new List<Voiture>();
    float fogDebut, fogFin, distanceOmbres;
    Color fogCouleur;
    bool reglagesGardes;

    void OnEnable()
    {
        // Le script du menu est sur son canvas ; la caméra du menu est à côté, sous le même objet racine.
        vue = transform.root.GetComponentInChildren<Camera>(true);
        BanqueInterface banque = BanqueInterface.Instance;
        if (vue == null || banque == null)
        {
            Debug.LogWarning("Vitrine d'accueil : " + (vue == null ? "pas de caméra dans le menu" : "banque de modèles introuvable") + ", l'image fixe reste en place.");
            return;
        }
        if (racine == null) Construire(banque);
        racine.gameObject.SetActive(true);

        // La brume fond le sol dans le papier ; les réglages de la partie sont remis à la fermeture du menu.
        fogDebut = RenderSettings.fogStartDistance;
        fogFin = RenderSettings.fogEndDistance;
        fogCouleur = RenderSettings.fogColor;
        distanceOmbres = QualitySettings.shadowDistance;
        reglagesGardes = true;
        RenderSettings.fogStartDistance = 330f;
        RenderSettings.fogEndDistance = 950f;
        RenderSettings.fogColor = Papier;
        QualitySettings.shadowDistance = 420f;
    }

    void OnDisable()
    {
        if (racine != null) racine.gameObject.SetActive(false);
        if (!reglagesGardes) return;
        reglagesGardes = false;
        RenderSettings.fogStartDistance = fogDebut;
        RenderSettings.fogEndDistance = fogFin;
        RenderSettings.fogColor = fogCouleur;
        QualitySettings.shadowDistance = distanceOmbres;
    }

    static Vector3 Monde(float caseX, float caseY, float hauteur)
    {
        return Origine + new Vector3(caseX * Placement.TailleCase, hauteur, caseY * Placement.TailleCase);
    }

    void Construire(BanqueInterface banque)
    {
        racine = new GameObject("Vitrine").transform;
        racine.SetParent(transform.root, false);

        // L'ancienne image fixe laisse la place à la vue 3D.
        Transform image = transform.root.Find("Canvas/Background");
        if (image != null) image.gameObject.SetActive(false);

        vue.clearFlags = CameraClearFlags.SolidColor;
        vue.backgroundColor = Papier;
        // La caméra du menu ne regardait que l'interface : elle voit maintenant le décor (sauf le studio des croquis).
        vue.cullingMask = ~(1 << 31);
        vue.fieldOfView = 30f;
        vue.nearClipPlane = 2f;
        vue.farClipPlane = 1500f;
        if (vue.GetComponent<Etalonnage>() == null)
        {
            Etalonnage filtre = vue.gameObject.AddComponent<Etalonnage>();
            filtre.lavis = 0.10f;
            filtre.vignette = 0.5f;
        }

        // Un seul soleil : les lumières que le menu avait pour son ancienne image s'éteignent.
        foreach (Light autre in FindObjectsOfType<Light>())
            if (autre.isActiveAndEnabled) autre.enabled = false;
        Light soleil = new GameObject("Soleil").AddComponent<Light>();
        soleil.transform.SetParent(racine, false);
        soleil.type = LightType.Directional;
        soleil.transform.rotation = Quaternion.Euler(46f, -38f, 0f);
        soleil.color = new Color(1f, 0.96f, 0.86f);
        soleil.intensity = 1.0f;
        soleil.shadows = LightShadows.Soft;
        soleil.shadowStrength = 0.75f;

        // Le sol : une prairie qui se perd dans la brume couleur papier.
        Bloc("Sol", Monde(Longueur / 2f, RueY, -0.5f), new Vector3(3000f, 1f, 3000f), new Color(0.50f, 0.62f, 0.36f));

        // Les rues : la grand-rue, une rue arrière et une traverse.
        Color bitume = new Color(0.36f, 0.36f, 0.39f), marquage = new Color(0.92f, 0.90f, 0.82f);
        float longueur = (Longueur + 30) * Placement.TailleCase;
        foreach (int y in new[] { RueY, RueArriereY })
        {
            Bloc("Rue", Monde(Longueur / 2f, y + 0.5f, 0.02f), new Vector3(longueur, 0.12f, Placement.TailleCase), bitume);
            for (float x = -14f; x < Longueur + 14; x += 1f)
                Bloc("Tiret", Monde(x + 0.5f, y + 0.5f, 0.09f), new Vector3(3.2f, 0.02f, 0.28f), marquage);
        }
        Bloc("Traverse", Monde(TraverseX + 0.5f, RueY + 0.5f, 0.03f), new Vector3(Placement.TailleCase, 0.12f, 60 * Placement.TailleCase), bitume);

        // Côté nord de la grand-rue : les façades donnent sur elle.
        Rangee(banque, RueY + 1, false, new[] { "Médiathèque", "Marché couvert", "Palace Hôtel", "Banque", "Merry Chrismas", null, "Hôpital", "Caserne de pompiers", "Gare routière", "Cinéma", "Immeuble Moyenne" });
        // Côté sud : logements et commerces, retournés vers la rue.
        Rangee(banque, RueY, true, new[] { "Maison Moyenne 2", "Résidence Moyenne", "Caffe", "Draugueux", "Résidence Ouvrière", "Petit parc", "Eglise", null, "Ecole", "Petit Bureau", "Immeuble d'Ouvriers", "Gym", "Maison Aisée", "Petit parc", "Maison Moyenne 3" });
        // Derrière la rue arrière : ce qui prend de la place.
        Rangee(banque, RueArriereY + 1, false, new[] { "Ferme solaire", "Station d'épuration", "Parc Eolienne", "Usine De recyclage", null, "Ferme Bio", "Foret", "Chateau d'O", "Parc Eolienne", "Foret" });

        // Quelques arbres en lisière.
        System.Random hasard = new System.Random(7);
        for (int i = 0; i < 46 && banque.arbres.Count > 0; i++)
        {
            float x = -10f + (float)hasard.NextDouble() * (Longueur + 20);
            float y = hasard.Next(2) == 0 ? -3.5f - (float)hasard.NextDouble() * 9f : RueArriereY + 7f + (float)hasard.NextDouble() * 10f;
            GameObject arbre = Instantiate(banque.arbres[hasard.Next(banque.arbres.Count)], racine);
            Depouiller(arbre);
            arbre.transform.position = Monde(x, y, 0f);
            arbre.transform.rotation = Quaternion.Euler(0f, hasard.Next(360), 0f);
            arbre.transform.localScale *= 0.9f + (float)hasard.NextDouble() * 0.5f;
        }

        // La circulation : des voitures dans les deux sens sur la grand-rue et la rue arrière.
        Transform garage = new GameObject("Garage").transform;
        garage.SetParent(racine, false);
        garage.gameObject.SetActive(false);
        for (int i = 0; i < 14 && banque.voitures.Count > 0; i++)
        {
            GameObject modele = banque.voitures[hasard.Next(banque.voitures.Count)];
            if (modele == null) continue;
            // Copiée sous un parent éteint : le modèle porte un agent de navigation qui chercherait un terrain à l'éveil.
            GameObject go = Instantiate(modele, garage);
            Depouiller(go);
            go.transform.SetParent(racine, false);
            Voiture v = new Voiture { t = go.transform, versLEst = i % 2 == 0, vitesse = 13f + (float)hasard.NextDouble() * 9f };
            float y = i % 5 == 4 ? RueArriereY : RueY;
            v.voie = Monde(0f, y + 0.5f, 0f).z + (v.versLEst ? -2.3f : 2.3f);
            float depart = -14f + (float)hasard.NextDouble() * (Longueur + 28);
            v.t.position = new Vector3(Monde(depart, 0f, 0f).x, 0.1f, v.voie);
            v.t.rotation = Quaternion.LookRotation(v.versLEst ? Vector3.right : Vector3.left);
            voitures.Add(v);
        }
    }

    /// <summary>Pose une rangée de bâtiments le long d'une rue ; null laisse la place de la traverse.</summary>
    void Rangee(BanqueInterface banque, int y, bool auSud, string[] noms)
    {
        int x = 1;
        foreach (string nom in noms)
        {
            if (nom == null) { x = Mathf.Max(x, TraverseX) + 2; continue; }
            if (!Catalogue.Contient(nom)) continue;
            GameObject prefab = null;
            foreach (BanqueInterface.Batiment entree in banque.batiments)
            {
                AmenagementPrefab lien = entree != null && entree.prefab != null ? entree.prefab.GetComponent<AmenagementPrefab>() : null;
                if (lien != null && lien.nom == nom) { prefab = entree.prefab; break; }
            }
            if (prefab == null) continue;
            Amenagement a = Catalogue.Creer(nom);
            // Rien ne doit chevaucher la traverse.
            if (x <= TraverseX && x + a.Taille > TraverseX) x = TraverseX + 2;
            a.PosX = x;
            a.PosY = auSud ? y - a.Taille : y;
            if (auSud) a.Rotation = new Vector3(0f, 180f, 0f);

            GameObject modele = Instantiate(prefab, racine);
            Depouiller(modele);
            Placement.Poser(modele, a);
            Habillage.Installer(modele, a);
            modele.transform.position += Origine;
            x += a.Taille + 1;
        }
    }

    /// <summary>Ne garde d'un modèle que son apparence : ni scripts de jeu, ni collisions.</summary>
    static void Depouiller(GameObject go)
    {
        foreach (MonoBehaviour script in go.GetComponentsInChildren<MonoBehaviour>(true)) DestroyImmediate(script);
        foreach (UnityEngine.AI.NavMeshAgent agent in go.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) DestroyImmediate(agent);
        foreach (Collider collision in go.GetComponentsInChildren<Collider>(true)) DestroyImmediate(collision);
        foreach (Rigidbody corps in go.GetComponentsInChildren<Rigidbody>(true)) DestroyImmediate(corps);
        foreach (AudioSource son in go.GetComponentsInChildren<AudioSource>(true)) DestroyImmediate(son);
    }

    static readonly Dictionary<Color, Material> materiaux = new Dictionary<Color, Material>();

    void Bloc(string nom, Vector3 centre, Vector3 taille, Color couleur)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nom;
        DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(racine, false);
        go.transform.position = centre;
        go.transform.localScale = taille;
        Material m;
        if (!materiaux.TryGetValue(couleur, out m) || m == null)
        {
            m = new Material(Shader.Find("Standard"));
            m.color = couleur;
            m.SetFloat("_Glossiness", 0f);
            materiaux[couleur] = m;
        }
        MeshRenderer rendu = go.GetComponent<MeshRenderer>();
        rendu.sharedMaterial = m;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void Update()
    {
        if (racine == null || vue == null) return;
        float t = Time.unscaledTime;

        // La caméra longe la grand-rue, aller et retour en deux minutes et demie, en se balançant un peu.
        float avancee = 0.5f - 0.5f * Mathf.Cos(t * Mathf.PI * 2f / 150f);
        float x = Mathf.Lerp(9f, Longueur - 9f, avancee);
        Vector3 cible = Monde(x, RueY + 2.2f, 5f);
        Vector3 recul = new Vector3(70f + 14f * Mathf.Sin(t * 0.11f), 64f + 6f * Mathf.Sin(t * 0.07f), -128f);
        vue.transform.position = cible + recul;
        vue.transform.rotation = Quaternion.LookRotation(cible - vue.transform.position);

        // Les voitures roulent et reviennent par l'autre bout de la rue.
        float gauche = Monde(-14f, 0f, 0f).x, droite = Monde(Longueur + 14f, 0f, 0f).x;
        foreach (Voiture v in voitures)
        {
            Vector3 p = v.t.position;
            p.x += (v.versLEst ? 1f : -1f) * v.vitesse * Time.unscaledDeltaTime;
            if (p.x > droite) p.x = gauche;
            if (p.x < gauche) p.x = droite;
            v.t.position = p;
        }
    }
}
