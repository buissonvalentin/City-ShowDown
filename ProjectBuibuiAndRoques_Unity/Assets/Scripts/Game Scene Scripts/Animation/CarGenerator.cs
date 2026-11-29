using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ancien générateur de voitures. Il ne fait plus rien : la circulation est assurée par <see cref="Circulation"/>.
/// Le composant reste dans la scène car il porte la liste des modèles de voitures,
/// recopiée dans la <see cref="BanqueInterface"/> par l'outil de préparation de la scène.
/// </summary>
public class CarGenerator : MonoBehaviour {

    public bool canGenerate;
    public List<GameObject> cars;
}
