using UnityEngine;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Ancien point d'entrée de l'interface de jeu, posé sur le canvas de la scène. L'interface est désormais
/// construite par <see cref="InterfaceJeu"/> ; cette classe ne fait plus que lui transmettre les demandes
/// des scripts qui la connaissent encore.
/// </summary>
public class Menu : MonoBehaviour {

    public Transform news;

    public void AfficheInfoAmenagement(Transform t)
    {
        AmenagementPrefab lien = t != null ? t.GetComponent<AmenagementPrefab>() : null;
        if (lien != null && InterfaceJeu.Instance != null) InterfaceJeu.Instance.MontrerFiche(lien.Amenagement);
    }

    public void CacherInfoAmenagement()
    {
        if (InterfaceJeu.Instance != null) InterfaceJeu.Instance.CacherFiche();
    }

    public void AjouterNews(string texte)
    {
        if (InterfaceJeu.Instance != null) InterfaceJeu.Instance.Annoncer(texte);
    }
}
