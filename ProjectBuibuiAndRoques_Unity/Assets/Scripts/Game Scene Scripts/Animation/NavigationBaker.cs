using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Recalcule le maillage de navigation des voitures quand la ville change.
/// Le calcul est coûteux : on ne le refait que si un aménagement a été posé ou détruit,
/// et au plus une fois par demi-seconde (il était auparavant refait à chaque image).
/// </summary>
public class NavigationBaker : MonoBehaviour {

    const float IntervalleMinimal = 0.5f;

    public NavMeshSurface surface;

    GameManager gameManager;
    int dernierNombre = -1;
    float prochainCalcul;

    void Update () {
        if (gameManager == null) gameManager = FindObjectOfType<GameManager>();
        if (gameManager == null || gameManager.ville == null) return;

        int nombre = gameManager.ville.Amenagements.Count;
        if (nombre == dernierNombre || Time.unscaledTime < prochainCalcul) return;

        dernierNombre = nombre;
        prochainCalcul = Time.unscaledTime + IntervalleMinimal;
        UpdateNavMesh();
    }

    public void UpdateNavMesh()
    {
        if (surface != null) surface.BuildNavMesh();
    }
}
