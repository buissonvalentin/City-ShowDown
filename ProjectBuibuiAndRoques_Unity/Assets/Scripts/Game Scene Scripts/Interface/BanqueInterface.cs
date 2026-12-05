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
            ChargerLeCarnet(index);
        }
        Sprite s;
        return index.TryGetValue(nom, out s) ? s : null;
    }

    /// <summary>Noms sous lesquels le code demande aussi une icône du carnet (anciens logos, doublons).</summary>
    static readonly string[,] Alias =
    {
        { "Water", "Eau" }, { "Energy", "Energie" }, { "Home", "ResidenceMoyenne" },
    };

    static readonly HashSet<Sprite> enCouleur = new HashSet<Sprite>();

    /// <summary>Vrai pour une icône en couleur du carnet : elle ne doit pas être multipliée par une teinte.</summary>
    public static bool EstEnCouleur(Sprite s)
    {
        return s != null && enCouleur.Contains(s);
    }

    /// <summary>
    /// Les icônes dessinées (Resources/IconesCarnet, une image carrée par nom) remplacent les icônes
    /// vectorielles du même nom : toute l'interface prend le même trait sans changer un seul appel.
    /// </summary>
    static void ChargerLeCarnet(Dictionary<string, Sprite> index)
    {
        foreach (Texture2D t in Resources.LoadAll<Texture2D>("IconesCarnet"))
        {
            Sprite s = UnityEngine.Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f);
            s.name = t.name;
            enCouleur.Add(s);
            index[t.name] = s;
        }
        for (int i = 0; i < Alias.GetLength(0); i++)
        {
            Sprite s;
            if (index.TryGetValue(Alias[i, 0], out s) && enCouleur.Contains(s)) index[Alias[i, 1]] = s;
        }
    }

    public static Sprite Sprite(string nom)
    {
        BanqueInterface b = Instance;
        return b != null ? b.Trouver(nom) : null;
    }
}
