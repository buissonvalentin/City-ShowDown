using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Lots de petites pièces fixes. Les décors de façade, les lanternes d'entrée et le marquage des chaussées sont
/// faits de milliers de petites pièces (une jardinière, un poteau, une bande de peinture) : affichées une par une,
/// elles pesaient à elles seules plus que tous les bâtiments de la ville. Elles sont confiées ici à des lots :
/// un seul maillage par matière et par quartier (un carré de douze cases), refait quand une pièce y entre ou en sort.
/// Une pièce appartient à un propriétaire (une façade, une lanterne, une case de route) qui la retire d'un appel.
/// </summary>
public class Lots : MonoBehaviour
{
    /// <summary>Faux pour comparer la fluidité avec et sans lots (essais lancés avec « -sanslots »).</summary>
    public static bool Actif = true;

    const int CasesParQuartier = 12;

    class Piece
    {
        public object proprietaire;
        public Mesh maillage;
        public Matrix4x4 matrice;
    }

    class Lot
    {
        public readonly List<Piece> pieces = new List<Piece>();
        public Material matiere;
        public bool porteOmbre;
        public bool aRefaire;
        public Mesh maillage;
        public MeshRenderer rendu;
    }

    class ParReference : IEqualityComparer<object>
    {
        bool IEqualityComparer<object>.Equals(object a, object b) { return ReferenceEquals(a, b); }
        int IEqualityComparer<object>.GetHashCode(object o) { return RuntimeHelpers.GetHashCode(o); }
    }

    static Lots moteur;
    static readonly Dictionary<(int, int, Material, bool), Lot> lots = new Dictionary<(int, int, Material, bool), Lot>();
    static readonly Dictionary<object, List<Lot>> parProprietaire = new Dictionary<object, List<Lot>>(new ParReference());
    static readonly List<Lot> aRefaire = new List<Lot>();
    static Mesh cube;

    /// <summary>Nombre de pièces confiées aux lots, et nombre de maillages qui les affichent.</summary>
    public static int Pieces { get { int n = 0; foreach (Lot lot in lots.Values) n += lot.pieces.Count; return n; } }
    public static int Maillages { get { int n = 0; foreach (Lot lot in lots.Values) if (lot.pieces.Count > 0) n++; return n; } }

    /// <summary>Le cube du moteur (un mètre de côté, centré), pour poser des blocs sans créer d'objet.</summary>
    public static Mesh Cube
    {
        get
        {
            if (cube == null)
            {
                GameObject modele = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube = modele.GetComponent<MeshFilter>().sharedMesh;
                Destroy(modele);
            }
            return cube;
        }
    }

    static void Demarrer()
    {
        if (moteur != null) return;
        lots.Clear();
        parProprietaire.Clear();
        aRefaire.Clear();
        moteur = new GameObject("Lots").AddComponent<Lots>();
    }

    static void Marquer(Lot lot)
    {
        if (lot.aRefaire) return;
        lot.aRefaire = true;
        aRefaire.Add(lot);
    }

    /// <summary>Confie une pièce au lot de son quartier. « matrice » la place dans le monde.</summary>
    public static void Poser(object proprietaire, Material matiere, Mesh maillage, Matrix4x4 matrice, bool porteOmbre = false)
    {
        if (proprietaire == null || matiere == null || maillage == null) return;
        Demarrer();
        float cote = Placement.TailleCase * CasesParQuartier;
        var cle = (Mathf.FloorToInt(matrice.m03 / cote), Mathf.FloorToInt(matrice.m23 / cote), matiere, porteOmbre);
        Lot lot;
        if (!lots.TryGetValue(cle, out lot))
        {
            lot = new Lot { matiere = matiere, porteOmbre = porteOmbre };
            lots[cle] = lot;
        }
        lot.pieces.Add(new Piece { proprietaire = proprietaire, maillage = maillage, matrice = matrice });
        Marquer(lot);
        List<Lot> siens;
        if (!parProprietaire.TryGetValue(proprietaire, out siens)) parProprietaire[proprietaire] = siens = new List<Lot>();
        if (!siens.Contains(lot)) siens.Add(lot);
    }

    /// <summary>Retire toutes les pièces de ce propriétaire.</summary>
    public static void Retirer(object proprietaire)
    {
        List<Lot> siens;
        if (proprietaire == null || !parProprietaire.TryGetValue(proprietaire, out siens)) return;
        foreach (Lot lot in siens)
        {
            lot.pieces.RemoveAll(p => ReferenceEquals(p.proprietaire, proprietaire));
            Marquer(lot);
        }
        parProprietaire.Remove(proprietaire);
    }

    /// <summary>
    /// Confie aux lots toutes les pièces posées sous cette racine et les retire de la scène. La racine en reste
    /// propriétaire : la détruire les retire. Sans effet si les lots sont coupés.
    /// </summary>
    public static void Absorber(Transform racine)
    {
        if (!Actif || racine == null) return;
        foreach (MeshFilter f in racine.GetComponentsInChildren<MeshFilter>())
        {
            MeshRenderer r = f.GetComponent<MeshRenderer>();
            if (r == null || r.sharedMaterial == null || f.sharedMesh == null || !f.sharedMesh.isReadable) continue;
            Matrix4x4 matrice = f.transform.localToWorldMatrix;
            if (matrice.determinant <= 0f) continue;
            Poser(racine.gameObject, r.sharedMaterial, f.sharedMesh, matrice, r.shadowCastingMode != ShadowCastingMode.Off);
            Destroy(f.gameObject);
        }
        if (racine.GetComponent<PiecesEnLot>() == null) racine.gameObject.AddComponent<PiecesEnLot>();
    }

    void LateUpdate()
    {
        if (aRefaire.Count == 0) return;
        long chrono = Mesures.Debut();
        foreach (Lot lot in aRefaire) Refaire(lot);
        aRefaire.Clear();
        Mesures.Fin("lots de pièces", chrono);
    }

    readonly List<CombineInstance> aFondre = new List<CombineInstance>();

    void Refaire(Lot lot)
    {
        lot.aRefaire = false;
        aFondre.Clear();
        long sommets = 0;
        foreach (Piece p in lot.pieces)
        {
            if (p.maillage == null) continue;
            aFondre.Add(new CombineInstance { mesh = p.maillage, transform = p.matrice });
            sommets += p.maillage.vertexCount;
        }
        if (aFondre.Count == 0)
        {
            if (lot.rendu != null) lot.rendu.enabled = false;
            return;
        }
        if (lot.rendu == null)
        {
            GameObject go = new GameObject("Lot " + lot.matiere.name);
            go.layer = 2;
            go.transform.SetParent(transform, false);
            lot.maillage = new Mesh();
            lot.maillage.name = "Lot";
            go.AddComponent<MeshFilter>().sharedMesh = lot.maillage;
            lot.rendu = go.AddComponent<MeshRenderer>();
            lot.rendu.sharedMaterial = lot.matiere;
            lot.rendu.shadowCastingMode = lot.porteOmbre ? ShadowCastingMode.On : ShadowCastingMode.Off;
        }
        lot.maillage.Clear();
        lot.maillage.indexFormat = sommets > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        lot.maillage.CombineMeshes(aFondre.ToArray(), true, true);
        lot.rendu.enabled = true;
    }

    void OnDestroy()
    {
        foreach (Lot lot in lots.Values) if (lot.maillage != null) Destroy(lot.maillage);
        lots.Clear();
        parProprietaire.Clear();
        aRefaire.Clear();
        if (moteur == this) moteur = null;
    }
}

/// <summary>Posé sur la racine dont les pièces ont été confiées aux lots : sa destruction les retire.</summary>
public class PiecesEnLot : MonoBehaviour
{
    void OnDestroy()
    {
        Lots.Retirer(gameObject);
    }
}
