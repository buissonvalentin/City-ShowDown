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
        int voisinage = (top ? 1 : 0) | (left ? 2 : 0) | (bot ? 4 : 0) | (right ? 8 : 0);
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
