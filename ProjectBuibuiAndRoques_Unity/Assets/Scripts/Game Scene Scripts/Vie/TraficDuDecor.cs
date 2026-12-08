using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fait rouler les véhicules posés sur les routes du décor, autour de la carte. Dans le décor ils sont figés (et
/// fondus avec lui au rendu, donc impossibles à déplacer) : on masque chacun et on fait rouler un véhicule à sa
/// place, dans son sens, d'un bout à l'autre de sa route, en boucle. Ceux qui sont garés (parkings, cours de
/// ferme, tarmac) ne bougent pas ; celui qui était arrêté en pleine voie sur un bout de route trop court s'efface.
/// </summary>
public class TraficDuDecor : MonoBehaviour
{
    const float Pas = 4f, PorteeMax = 1500f, RouteTropCourte = 90f;

    class Mobile
    {
        public Transform t;
        public Vector3 sens;
        public float vitesse, debut, fin;   // le long de « sens », depuis l'origine
    }

    readonly List<Mobile> mobiles = new List<Mobile>();
    readonly List<Bounds> routes = new List<Bounds>();

    /// <summary>Pour les rapports d'essai : véhicules du décor qui roulent, et véhicules effacés.</summary>
    public int Roulants { get { return mobiles.Count; } }
    public int Effaces { get; private set; }

    static bool EstUneRoute(string nom)
    {
        if (nom.Contains("Parking") || nom.Contains("Sign") || nom.Contains("Props")) return false;
        return nom.Contains("Road 4way") || nom.Contains("Road 2way") || nom.StartsWith("Autoroute") || nom.StartsWith("Route");
    }

    static bool EstUnVehicule(string nom)
    {
        if (nom.Contains("Tractor")) return false;
        return nom.Contains("Vehicle_Land") || nom.StartsWith("car_") || nom.StartsWith("van_mesh") || nom.StartsWith("ute_") || nom.StartsWith("rubbishTruck");
    }

    bool SurLaRoute(Vector3 p)
    {
        foreach (Bounds b in routes)
            if (p.x >= b.min.x && p.x <= b.max.x && p.z >= b.min.z && p.z <= b.max.z) return true;
        return false;
    }

    /// <summary>Jusqu'où la route continue depuis ce point, dans ce sens.</summary>
    float Portee(Vector3 depart, Vector3 sens)
    {
        float d = 0f;
        while (d < PorteeMax && SurLaRoute(depart + sens * (d + Pas))) d += Pas;
        return d;
    }

    void Start()
    {
        Transform decor = transform.parent.Find("Alentour");
        BanqueInterface banque = BanqueInterface.Instance;
        if (decor == null || banque == null || banque.voitures.Count == 0) return;

        foreach (Transform enfant in decor)
        {
            if (!EstUneRoute(enfant.name)) continue;
            bool premier = true;
            Bounds b = new Bounds();
            foreach (Renderer r in enfant.GetComponentsInChildren<Renderer>())
            {
                if (premier) { b = r.bounds; premier = false; } else b.Encapsulate(r.bounds);
            }
            if (premier) continue;
            b.Expand(new Vector3(0.6f, 0f, 0.6f));
            routes.Add(b);
        }

        Transform racine = new GameObject("TraficDuDecor").transform;
        racine.SetParent(transform.parent, false);
        // Les modèles portent un agent de navigation : on les nettoie dans un objet inactif avant de s'en servir.
        Transform reserve = new GameObject("Modeles").transform;
        reserve.SetParent(racine, false);
        reserve.gameObject.SetActive(false);
        List<GameObject> modeles = new List<GameObject>();
        foreach (GameObject prefab in banque.voitures)
        {
            if (prefab == null) continue;
            GameObject copie = Instantiate(prefab, reserve);
            foreach (CarBehaviour c in copie.GetComponentsInChildren<CarBehaviour>(true)) DestroyImmediate(c);
            foreach (UnityEngine.AI.NavMeshAgent a in copie.GetComponentsInChildren<UnityEngine.AI.NavMeshAgent>(true)) DestroyImmediate(a);
            foreach (Collider col in copie.GetComponentsInChildren<Collider>(true)) DestroyImmediate(col);
            modeles.Add(copie);
        }
        if (modeles.Count == 0) return;

        System.Random hasard = new System.Random(3);
        foreach (Transform enfant in decor)
        {
            if (!EstUnVehicule(enfant.name) || !enfant.gameObject.activeSelf) continue;
            Vector3 ici = new Vector3(enfant.position.x, 0f, enfant.position.z);
            if (!SurLaRoute(ici)) continue;   // garé hors de la chaussée : il y reste
            float cap = enfant.eulerAngles.y;
            float droit = Mathf.Round(cap / 90f) * 90f;
            if (Mathf.Abs(Mathf.DeltaAngle(cap, droit)) > 15f) continue;   // en travers : garé en épi, ou en manœuvre
            Vector3 sens = Quaternion.Euler(0f, droit, 0f) * Vector3.forward;
            float devant = Portee(ici, sens), derriere = Portee(ici, -sens);

            foreach (Renderer r in enfant.GetComponentsInChildren<Renderer>()) r.enabled = false;
            if (devant + derriere < RouteTropCourte) { Effaces++; continue; }

            GameObject voiture = Instantiate(modeles[hasard.Next(modeles.Count)], racine);
            voiture.transform.position = new Vector3(ici.x, 0.15f, ici.z);
            voiture.transform.rotation = Quaternion.Euler(0f, droit, 0f);
            foreach (Transform t in voiture.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
            Mobile m = new Mobile();
            m.t = voiture.transform;
            m.sens = sens;
            float abscisse = Vector3.Dot(ici, sens);
            m.debut = abscisse - derriere;
            m.fin = abscisse + devant;
            // Une vitesse par voie : les véhicules d'une même file ne se rattrapent pas.
            float voie = Mathf.Abs(Vector3.Dot(ici, Vector3.Cross(Vector3.up, sens)));
            m.vitesse = (devant + derriere > 700f ? 24f : 12f) + Mathf.Repeat(voie, 9f) * 0.8f;
            mobiles.Add(m);
        }
        Debug.Log("Trafic du décor : " + mobiles.Count + " véhicules roulent sur " + routes.Count + " morceaux de route, " + Effaces + " effacés.");
    }

    void Update()
    {
        long chrono = Mesures.Debut();
        Actualiser();
        Mesures.Fin("trafic du décor", chrono);
    }

    void Actualiser()
    {
        float dt = Time.deltaTime;
        foreach (Mobile m in mobiles)
        {
            Vector3 p = m.t.position + m.sens * (m.vitesse * dt);
            float abscisse = Vector3.Dot(p, m.sens);
            if (abscisse > m.fin) p -= m.sens * (m.fin - m.debut);
            m.t.position = p;
        }
    }
}
