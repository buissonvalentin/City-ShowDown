using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Ancien recalcul du maillage de navigation, vidé : les voitures suivent désormais la grille des routes
/// (voir <see cref="Circulation"/>) et n'ont plus besoin de maillage. Conservé pour la référence de la scène.
/// </summary>
public class NavigationBaker : MonoBehaviour {

    public NavMeshSurface surface;
}
