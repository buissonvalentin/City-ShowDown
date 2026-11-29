using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ressources dont l'interface et la circulation ont besoin : police, icônes, photos des bâtiments,
/// modèles de voitures. La liste est remplie par l'outil « City ShowDown > Préparer la scène de jeu »
/// (voir OutilsProjet) : rien n'est à glisser à la main dans l'inspecteur.
/// </summary>
public class BanqueInterface : MonoBehaviour
{
    [Serializable]
    public class Icone
    {
        public string nom;
        public Sprite sprite;
    }

    [Serializable]
    public class Batiment
    {
        public GameObject prefab;
        public Sprite photo;
    }

    public Font police;
    public List<Icone> icones = new List<Icone>();
    public List<Batiment> batiments = new List<Batiment>();
    public List<GameObject> voitures = new List<GameObject>();
    /// <summary>Modèles d'arbres plantés sur les cases de forêt.</summary>
    public List<GameObject> arbres = new List<GameObject>();

    static BanqueInterface instance;

    public static BanqueInterface Instance
    {
        get
        {
            if (instance == null) instance = FindObjectOfType<BanqueInterface>(true);
            return instance;
        }
    }

    Dictionary<string, Sprite> index;

    /// <summary>Icône par son nom, ou null si elle n'existe pas (l'interface affiche alors le texte seul).</summary>
    public Sprite Trouver(string nom)
    {
        if (index == null)
        {
            index = new Dictionary<string, Sprite>();
            foreach (Icone i in icones)
                if (i != null && i.sprite != null) index[i.nom] = i.sprite;
        }
        Sprite s;
        return index.TryGetValue(nom, out s) ? s : null;
    }

    public static Sprite Sprite(string nom)
    {
        BanqueInterface b = Instance;
        return b != null ? b.Trouver(nom) : null;
    }
}
