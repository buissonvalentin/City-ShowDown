using UnityEngine;
using ProjectRoquesAndBuiBui;


public enum Type
{
    BatimentAdministartif = 0,
    Bureau = 1,
    Commercant = 2,
    CompagnieEau = 3,
    CompagnieElectricite = 4,
    CompagnieTransport = 5,
    Culture = 6,
    Tourisme = 7,
    Logement = 8,
    Route = 9,
    Usine = 10,
    Primaire = 11
}

/// <summary>
/// Relie un modèle 3D à son aménagement dans la simulation.
/// Les caractéristiques viennent du <see cref="Catalogue"/>, retrouvé par le nom ;
/// les champs ci-dessous ne servent plus que de secours pour un prefab absent du catalogue.
/// </summary>
public class AmenagementPrefab : MonoBehaviour {

    #region Attributs
    public Type type;

    //Amenagement
    public string nom;
    public int prix;
    public int taille;
    public int niveau;

    //Batiment
    public int coutMensuel;

    //Batiment administratif
    public int nombreHabitantNecessaire;

    //Bureau
    public int placesDisponible;
    public int minOccupation;
    public float prixLocation;

    //IEmployable
    public int nbrEmployeMaxAise;
    public int nbrEmployeMaxMoyenne;
    public int nbrEmployeMaxOuvriere;

    //Eau/elec employable
    public int productionMax;

    //culture
    public int niveauCulture;

    // tourisme
    public int impactTourisme;

    //logement
    public int capaciteMax;
    public ClasseSocial classe;
    public float nivBonheur;

    //route
    public bool estSortie;

    #endregion

    Amenagement amenagement;

    void Start () {
        // Passe par la propriété : elle crée l'aménagement au besoin et l'inscrit au registre.
        Amenagement a = Amenagement;
    }

    Amenagement CreationAmenagement()
    {
        if (Catalogue.Contient(nom))
        {
            Amenagement duCatalogue = Catalogue.Creer(nom);
            if (duCatalogue.Taille != taille)
                Debug.LogWarning("Taille différente entre le prefab « " + nom + " » (" + taille + ") et le catalogue (" + duCatalogue.Taille + ")", this);
            return duCatalogue;
        }

        // Secours : prefab inconnu du catalogue, on reprend ses propres champs.
        Amenagement temp = null;

        if(type == Type.BatimentAdministartif)
        {
            temp = new BatimentAdministratif(nombreHabitantNecessaire, coutMensuel, nom, prix, taille, niveau);
        }
        else if(type == Type.Bureau)
        {
            temp = new Bureau(placesDisponible, prixLocation, coutMensuel, nom, prix, taille, niveau);
        }
        else if(type == Type.Commercant)
        {
            temp = new Commercant(nbrEmployeMaxAise, nbrEmployeMaxMoyenne, nbrEmployeMaxOuvriere, coutMensuel, nom, prix, taille, niveau);
        }
        else if(type == Type.CompagnieEau)
        {
            temp = new CompagnieEau(productionMax, nbrEmployeMaxAise, nbrEmployeMaxMoyenne, nbrEmployeMaxOuvriere, coutMensuel, nom, prix, taille, niveau);
        }
        else if(type == Type.CompagnieElectricite)
        {
            temp = new CompagnieElectricite(productionMax, nbrEmployeMaxAise, nbrEmployeMaxMoyenne, nbrEmployeMaxOuvriere, coutMensuel, nom, prix, taille, niveau);
        }
        else if(type == Type.CompagnieTransport)
        {
            temp = new CompagnieTransport(coutMensuel, nom, prix, taille, niveau);
        }
        else if(type == Type.Culture)
        {
            temp = new Culture(niveauCulture, coutMensuel, nom, prix, taille, niveau);
        }
        else if(type == Type.Tourisme)
        {
            temp = new Tourisme(impactTourisme, coutMensuel, nom, prix, taille, niveau);
        }
        else if(type == Type.Logement)
        {
            temp = new Logement(capaciteMax, classe, nivBonheur, coutMensuel, nom, prix, taille, niveau);
        }
        else if(type == Type.Route)
        {
            temp = new Route(nom, prix, taille, estSortie);
        }
        else if(type == Type.Usine)
        {
            temp = new Usine(nbrEmployeMaxAise, nbrEmployeMaxMoyenne, nbrEmployeMaxOuvriere, coutMensuel, nom, prix, taille, niveau);
        }
        else if(type == Type.Primaire)
        {
            // Primaire attend les ouvriers en premier.
            temp = new Primaire(nbrEmployeMaxOuvriere, nbrEmployeMaxMoyenne, nbrEmployeMaxAise, productionMax, coutMensuel, nom, prix, taille, niveau);
        }

        return temp;
    }

    static readonly System.Collections.Generic.Dictionary<Amenagement, AmenagementPrefab> registre = new System.Collections.Generic.Dictionary<Amenagement, AmenagementPrefab>();

    /// <summary>Modèle 3D d'un aménagement de la ville, ou null s'il n'en a pas (la route de sortie d'une partie chargée, par exemple).</summary>
    public static AmenagementPrefab Trouver(Amenagement a)
    {
        AmenagementPrefab p;
        if (a != null && registre.TryGetValue(a, out p) && p != null) return p;
        return null;
    }

    public virtual Amenagement Amenagement
    {
        get
        {
            if(amenagement == null)
            {
                amenagement = CreationAmenagement();
                if (amenagement != null) registre[amenagement] = this;
            }
            return amenagement;
        }
        set
        {
            if (amenagement != null && Trouver(amenagement) == this) registre.Remove(amenagement);
            amenagement = value;
            if (amenagement != null) registre[amenagement] = this;
        }
    }

    void OnDestroy()
    {
        if (amenagement != null && Trouver(amenagement) == this) registre.Remove(amenagement);
    }

}
