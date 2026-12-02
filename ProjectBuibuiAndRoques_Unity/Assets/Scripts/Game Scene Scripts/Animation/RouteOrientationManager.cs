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

    /// <summary>Demi-largeur de la chaussée d'une avenue : il reste 0,8 de trottoir de chaque côté de la case.</summary>
    public const float DemiChausseeAvenue = 4.2f;

    static Material bitume, peinture, peintureAxe;

    /// <summary>
    /// Une avenue occupe la même case qu'une route : ses quatre voies sont prises sur les trottoirs. On pose donc,
    /// par-dessus la dalle de la route, une chaussée plus large et son marquage (axe plein, deux files par sens).
    /// </summary>
    void TracerLesVoies(bool avenue)
    {
        if (voies != null) Destroy(voies.gameObject);
        voies = null;
        if (!avenue) return;
        if (bitume == null)
        {
            bitume = Silhouette.Materiau(new Color(0.27f, 0.27f, 0.31f));
            peinture = Silhouette.Materiau(new Color(0.93f, 0.92f, 0.88f));
            peintureAxe = Silhouette.Materiau(new Color(0.93f, 0.80f, 0.36f));
        }
        Renderer dalle = GetComponent<Renderer>();
        float h = (dalle != null ? dalle.bounds.max.y : transform.position.y) + 0.012f;
        voies = new GameObject("Voies").transform;
        voies.SetParent(transform, false);
        voies.position = new Vector3(transform.position.x, 0f, transform.position.z);
        voies.rotation = Quaternion.identity;
        voies.localScale = new Vector3(1f / transform.lossyScale.x, 1f / transform.lossyScale.y, 1f / transform.lossyScale.z);

        // Dans le repère du monde : « top » vers les x décroissants, « bot » vers les x croissants,
        // « left » vers les z décroissants, « right » vers les z croissants.
        float w = DemiChausseeAvenue, demi = 5f;
        bool aucune = !top && !bot && !left && !right;
        Plaque(new Vector3(0, h, 0), new Vector3(2 * w, 0.02f, 2 * w), bitume);
        if (top || aucune) Plaque(new Vector3(-(demi + w) / 2f, h, 0), new Vector3(demi - w, 0.02f, 2 * w), bitume);
        if (bot || aucune) Plaque(new Vector3((demi + w) / 2f, h, 0), new Vector3(demi - w, 0.02f, 2 * w), bitume);
        if (left) Plaque(new Vector3(0, h, -(demi + w) / 2f), new Vector3(2 * w, 0.02f, demi - w), bitume);
        if (right) Plaque(new Vector3(0, h, (demi + w) / 2f), new Vector3(2 * w, 0.02f, demi - w), bitume);

        // Le marquage ne se trace que sur les tronçons droits (et les impasses) : un carrefour reste nu.
        bool selonX = (top || bot || aucune) && !left && !right;
        bool selonZ = (left || right) && !top && !bot;
        if (!selonX && !selonZ) return;
        float hp = h + 0.014f;
        Ligne(selonX, 0f, -demi, demi, 0.2f, hp, peintureAxe);
        for (int cote = -1; cote <= 1; cote += 2)
            for (int i = 0; i < 3; i++)
            {
                float centre = -demi + demi / 3f + i * 2f * demi / 3f;
                Ligne(selonX, cote * w / 2f, centre - 0.85f, centre + 0.85f, 0.14f, hp, peinture);
            }
    }

    void Ligne(bool selonX, float ecart, float de, float a, float largeur, float h, Material matiere)
    {
        float milieu = (de + a) / 2f, longueur = a - de;
        if (selonX) Plaque(new Vector3(milieu, h, ecart), new Vector3(longueur, 0.02f, largeur), matiere);
        else Plaque(new Vector3(ecart, h, milieu), new Vector3(largeur, 0.02f, longueur), matiere);
    }

    void Plaque(Vector3 centre, Vector3 taille, Material matiere)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Plaque";
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(voies, false);
        go.transform.localPosition = centre;
        go.transform.localScale = taille;
        MeshRenderer rendu = go.GetComponent<MeshRenderer>();
        rendu.sharedMaterial = matiere;
        rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
