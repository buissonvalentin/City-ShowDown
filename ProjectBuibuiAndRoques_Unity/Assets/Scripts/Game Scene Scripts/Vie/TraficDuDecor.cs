using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fait rouler les voitures de l'autoroute qui longe la carte. Dans le décor elles sont figées (et fondues
/// avec lui au rendu, donc impossibles à déplacer) : on masque chacune et on fait rouler une voiture
/// à sa place, dans son sens, d'un bout à l'autre de l'autoroute, en boucle.
/// </summary>
public class TraficDuDecor : MonoBehaviour
{
    // L'autoroute suit l'axe z, à l'ouest de la carte (coordonnées locales du décor « Alentour »).
    const float XLocalMin = -685f, XLocalMax = -640f;
    const float ZMin = -330f, ZMax = 1010f;

    class Mobile
    {
        public Transform t;
        public float vitesse;
        public int sens;
    }

    readonly List<Mobile> mobiles = new List<Mobile>();

    void Start()
    {
        Transform decor = transform.parent.Find("Alentour");
        BanqueInterface banque = BanqueInterface.Instance;
        if (decor == null || banque == null || banque.voitures.Count == 0) return;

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
            if (!enfant.name.Contains("Vehicle_Land")) continue;
            float xLocal = enfant.localPosition.x;
            if (xLocal < XLocalMin || xLocal > XLocalMax) continue;
            float cap = enfant.eulerAngles.y;
            bool versLeNord = Mathf.Abs(Mathf.DeltaAngle(cap, 0f)) < 12f;
            bool versLeSud = Mathf.Abs(Mathf.DeltaAngle(cap, 180f)) < 12f;
            if (!versLeNord && !versLeSud) continue;

            foreach (Renderer r in enfant.GetComponentsInChildren<Renderer>()) r.enabled = false;
            GameObject voiture = Instantiate(modeles[hasard.Next(modeles.Count)], racine);
            voiture.transform.position = new Vector3(enfant.position.x, 0.15f, enfant.position.z);
            voiture.transform.rotation = Quaternion.Euler(0f, versLeNord ? 0f : 180f, 0f);
            foreach (Transform t in voiture.GetComponentsInChildren<Transform>()) t.gameObject.layer = 2;
            Mobile m = new Mobile();
            m.t = voiture.transform;
            m.sens = versLeNord ? 1 : -1;
            // Une vitesse par voie : les voitures d'une même file ne se rattrapent pas.
            m.vitesse = 24f + Mathf.Abs(xLocal - XLocalMin) * 0.22f;
            mobiles.Add(m);
        }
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
            Vector3 p = m.t.position;
            p.z += m.sens * m.vitesse * dt;
            if (p.z > ZMax) p.z = ZMin;
            else if (p.z < ZMin) p.z = ZMax;
            m.t.position = p;
        }
    }
}
