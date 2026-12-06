using System.Collections.Generic;
using UnityEngine;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Donne à une case de route la bonne forme (impasse, ligne droite, virage, carrefour à trois ou quatre
/// branches) et la bonne orientation selon ses voisines. La forme n'est recalculée que si le voisinage change.
/// </summary>
public class RouteOrientationManager : MonoBehaviour {

    public GameObject routeDroite;
    public GameObject routeAngle;
    public GameObject route3sortie;
    public GameObject routeImpasse;
    public GameObject route4sorties;

    // Voisines : « top » vers les x décroissants, « left » vers les y décroissants.
    bool top, left, bot, right;
    int dernierVoisinage = -1;
    Transform voies;
    readonly Mesh[] couches = new Mesh[3];
    bool detachee;
    AmenagementPrefab lien;
    MeshFilter filtre;

    void Awake()
    {
        lien = GetComponent<AmenagementPrefab>();
        filtre = GetComponent<MeshFilter>();
        // Les anciens repères de navigation ne servent plus.
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform enfant = transform.GetChild(i);
            if (enfant.GetComponent<Renderer>() == null) enfant.gameObject.SetActive(false);
        }
    }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("forme des routes", chrono);
    }

    void Actualiser()
    {
        UpdateOrientation();
    }

    public void UpdateOrientation()
    {
        int sorties = NombresDeSorties();
        Ville ville = GameManager.VilleActive;
        bool avenue = ville != null && lien != null && lien.Amenagement != null && Reseau.EstAvenue(ville.Map, lien.Amenagement.PosX, lien.Amenagement.PosY);
        int voisinage = (top ? 1 : 0) | (left ? 2 : 0) | (bot ? 4 : 0) | (right ? 8 : 0) | (avenue ? 16 : 0);
        if (voisinage == dernierVoisinage) return;
        dernierVoisinage = voisinage;

        float angle = 0f;
        GameObject forme;
        if (sorties <= 1)
        {
            forme = routeImpasse;
            if (left) angle = -90f;
            else if (bot) angle = 180f;
            else if (right) angle = 90f;
        }
        else if (sorties == 2)
        {
            if (top && bot) forme = routeDroite;
            else if (left && right) { forme = routeDroite; angle = 90f; }
            else
            {
                forme = routeAngle;
                if (top && right) angle = 90f;
                else if (left && bot) angle = -90f;
                else if (bot && right) angle = 180f;
            }
        }
        else if (sorties == 3)
        {
            forme = route3sortie;
            if (!top) angle = -90f;
            else if (!left) angle = 180f;
            else if (!bot) angle = 90f;
        }
        else forme = route4sorties;

        if (forme != null && filtre != null) filtre.sharedMesh = forme.GetComponent<MeshFilter>().sharedMesh;
        transform.rotation = Quaternion.Euler(0f, angle, 0f);
        TracerLesVoies(avenue);
    }

    /// <summary>Demi-largeur de la chaussée (rue ou avenue) : il reste 0,3 de bordure de chaque côté de la case.</summary>
    public const float DemiChausseeAvenue = 4.7f;

    static Material bitume, peinture, peintureAxe;
    static Material[] matieres;
    readonly List<Vector3>[] sommets = { new List<Vector3>(), new List<Vector3>(), new List<Vector3>() };

    /// <summary>
    /// Rue ou avenue, la case est la même et la chaussée aussi : elle est élargie sur les trottoirs.
    /// - une rue a une file par sens au milieu et une file de stationnement de chaque côté (axe en pointillés,
    ///   places délimitées) ;
    /// - une avenue a deux files par sens et pas de stationnement (axe plein jaune).
    /// La chaussée et son marquage sont posés par-dessus la dalle de la route, en un maillage par matière.
    /// </summary>
    void TracerLesVoies(bool avenue)
    {
        EffacerLesVoies();
        for (int m = 0; m < 3; m++)
        {
            if (couches[m] != null) Destroy(couches[m]);
            couches[m] = null;
        }
        if (lien != null && lien.Amenagement is Route && ((Route)lien.Amenagement).EstSortie) return;
        if (bitume == null)
        {
            bitume = Silhouette.Materiau(new Color(0.27f, 0.27f, 0.31f));
            peinture = Silhouette.Materiau(new Color(0.93f, 0.92f, 0.88f));
            peintureAxe = Silhouette.Materiau(new Color(0.93f, 0.80f, 0.36f));
        }
        if (matieres == null || matieres[0] != bitume) matieres = new[] { bitume, peinture, peintureAxe };
        Renderer dalle = GetComponent<Renderer>();
        float h = (dalle != null ? dalle.bounds.max.y : transform.position.y) + 0.012f;
        foreach (List<Vector3> liste in sommets) liste.Clear();

        // Dans le repère du monde : « top » vers les x décroissants, « bot » vers les x croissants,
        // « left » vers les z décroissants, « right » vers les z croissants.
        float w = DemiChausseeAvenue, demi = 5f;
        bool aucune = !top && !bot && !left && !right;
        Plaque(new Vector3(0, h, 0), new Vector3(2 * w, 0.02f, 2 * w), 0);
        if (top || aucune) Plaque(new Vector3(-(demi + w) / 2f, h, 0), new Vector3(demi - w, 0.02f, 2 * w), 0);
        if (bot || aucune) Plaque(new Vector3((demi + w) / 2f, h, 0), new Vector3(demi - w, 0.02f, 2 * w), 0);
        if (left) Plaque(new Vector3(0, h, -(demi + w) / 2f), new Vector3(2 * w, 0.02f, demi - w), 0);
        if (right) Plaque(new Vector3(0, h, (demi + w) / 2f), new Vector3(2 * w, 0.02f, demi - w), 0);

        // Le marquage ne se trace que sur les tronçons droits (et les impasses) : un carrefour reste nu.
        bool selonX = (top || bot || aucune) && !left && !right;
        bool selonZ = (left || right) && !top && !bot;
        if (selonX || selonZ)
        {
            float hp = h + 0.014f;
            if (avenue)
            {
                Ligne(selonX, 0f, -demi, demi, 0.2f, hp, 2);
                for (int cote = -1; cote <= 1; cote += 2)
                    for (int i = 0; i < 3; i++)
                    {
                        float centre = -demi + demi / 3f + i * 2f * demi / 3f;
                        Ligne(selonX, cote * w / 2f, centre - 0.85f, centre + 0.85f, 0.14f, hp, 1);
                    }
            }
            else
            {
                // Axe en pointillés ; de chaque côté, la file de stationnement et ses deux places par case.
                for (int i = 0; i < 3; i++)
                {
                    float centre = -demi + demi / 3f + i * 2f * demi / 3f;
                    Ligne(selonX, 0f, centre - 0.9f, centre + 0.9f, 0.14f, hp, 1);
                }
                for (int cote = -1; cote <= 1; cote += 2)
                {
                    Ligne(selonX, cote * w / 2f, -demi, demi, 0.08f, hp, 1);
                    for (int k = 0; k < 2; k++)
                    {
                        float le = k == 0 ? -demi + 0.04f : 0f;
                        Vector3 centre = selonX ? new Vector3(le, hp, cote * w * 0.75f) : new Vector3(cote * w * 0.75f, hp, le);
                        Plaque(centre, selonX ? new Vector3(0.08f, 0.02f, w / 2f) : new Vector3(w / 2f, 0.02f, 0.08f), 1);
                    }
                }
            }
        }

        for (int m = 0; m < 3; m++)
        {
            if (sommets[m].Count == 0) continue;
            Mesh maillage = new Mesh();
            maillage.name = "Voies";
            maillage.SetVertices(sommets[m]);
            int[] triangles = new int[sommets[m].Count / 4 * 6];
            for (int q = 0; q < sommets[m].Count / 4; q++)
            {
                triangles[q * 6] = q * 4; triangles[q * 6 + 1] = q * 4 + 1; triangles[q * 6 + 2] = q * 4 + 2;
                triangles[q * 6 + 3] = q * 4; triangles[q * 6 + 4] = q * 4 + 2; triangles[q * 6 + 5] = q * 4 + 3;
            }
            maillage.triangles = triangles;
            maillage.RecalculateNormals();
            couches[m] = maillage;
        }
        MontrerLesVoies();
    }

    /// <summary>
    /// Affiche les couches de la chaussée : confiées aux lots du quartier, ou portées par la case elle-même quand
    /// elle doit pouvoir changer de couleur seule (survol de la démolition).
    /// </summary>
    void MontrerLesVoies()
    {
        if (matieres == null) return;
        Vector3 origine = new Vector3(transform.position.x, 0f, transform.position.z);
        if (Lots.Actif && !detachee)
        {
            // La dalle aussi, quand son maillage s'y prête (lisible, une seule matière, pas de teinte propre).
            MeshRenderer dalle = GetComponent<MeshRenderer>();
            Mesh forme = filtre != null ? filtre.sharedMesh : null;
            if (dalle != null && forme != null && forme.isReadable && forme.subMeshCount == 1 && dalle.sharedMaterial != null
                && !dalle.HasPropertyBlock() && transform.localToWorldMatrix.determinant > 0f)
            {
                Lots.Poser(this, dalle.sharedMaterial, forme, transform.localToWorldMatrix);
                dalle.enabled = false;
            }
            for (int m = 0; m < 3; m++)
                if (couches[m] != null) Lots.Poser(this, matieres[m], couches[m], Matrix4x4.Translate(origine));
            return;
        }
        voies = new GameObject("Voies").transform;
        voies.SetParent(transform, false);
        voies.position = origine;
        voies.rotation = Quaternion.identity;
        voies.localScale = new Vector3(1f / transform.lossyScale.x, 1f / transform.lossyScale.y, 1f / transform.lossyScale.z);
        for (int m = 0; m < 3; m++)
        {
            if (couches[m] == null) continue;
            GameObject go = new GameObject("Couche" + m);
            go.transform.SetParent(voies, false);
            go.AddComponent<MeshFilter>().sharedMesh = couches[m];
            MeshRenderer rendu = go.AddComponent<MeshRenderer>();
            rendu.sharedMaterial = matieres[m];
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }

    void EffacerLesVoies()
    {
        Lots.Retirer(this);
        // La dalle redevient une pièce de la case : sa hauteur se relit, et elle peut changer de couleur seule.
        MeshRenderer dalle = GetComponent<MeshRenderer>();
        if (dalle != null) dalle.enabled = true;
        if (voies != null) Destroy(voies.gameObject);
        voies = null;
    }

    /// <summary>Sort la chaussée de cette case des lots du quartier (vrai), ou l'y remet (faux).</summary>
    public void Detacher(bool oui)
    {
        if (detachee == oui) return;
        detachee = oui;
        EffacerLesVoies();
        MontrerLesVoies();
    }

    void OnDestroy()
    {
        Lots.Retirer(this);
        for (int m = 0; m < 3; m++) if (couches[m] != null) Destroy(couches[m]);
    }

    void Ligne(bool selonX, float ecart, float de, float a, float largeur, float h, int matiere)
    {
        float milieu = (de + a) / 2f, longueur = a - de;
        if (selonX) Plaque(new Vector3(milieu, h, ecart), new Vector3(longueur, 0.02f, largeur), matiere);
        else Plaque(new Vector3(ecart, h, milieu), new Vector3(largeur, 0.02f, longueur), matiere);
    }

    /// <summary>Un rectangle à plat, vu du dessus, ajouté à la couche de sa matière.</summary>
    void Plaque(Vector3 centre, Vector3 taille, int matiere)
    {
        float x = taille.x / 2f, z = taille.z / 2f;
        List<Vector3> liste = sommets[matiere];
        liste.Add(centre + new Vector3(-x, 0f, -z));
        liste.Add(centre + new Vector3(-x, 0f, z));
        liste.Add(centre + new Vector3(x, 0f, z));
        liste.Add(centre + new Vector3(x, 0f, -z));
    }

    public int NombresDeSorties()
    {
        top = left = bot = right = false;
        Ville ville = GameManager.VilleActive;
        Amenagement a = lien != null ? lien.Amenagement : null;
        if (ville == null || a == null) return 0;
        var map = ville.Map;
        top = Reseau.EstRoute(map, a.PosX - 1, a.PosY);
        left = Reseau.EstRoute(map, a.PosX, a.PosY - 1);
        bot = Reseau.EstRoute(map, a.PosX + 1, a.PosY);
        right = Reseau.EstRoute(map, a.PosX, a.PosY + 1);
        return (top ? 1 : 0) + (left ? 1 : 0) + (bot ? 1 : 0) + (right ? 1 : 0);
    }
}
