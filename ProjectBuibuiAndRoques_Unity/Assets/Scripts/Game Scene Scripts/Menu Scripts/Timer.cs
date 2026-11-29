using UnityEngine;
using UnityEngine.UI;
using ProjectRoquesAndBuiBui;

/// <summary>Affiche le chrono de la partie. Le décompte lui-même est tenu par le GameManager.</summary>
public class Timer : MonoBehaviour {

    GameManager gameManager;
    Text libelle;

    void Start () {
        gameManager = FindObjectOfType<GameManager>();
        libelle = transform.Find("Text").GetComponent<Text>();
    }

    void Update () {
        if (gameManager == null)
        {
            gameManager = FindObjectOfType<GameManager>();
            return;
        }
        libelle.text = Texte.Duree(gameManager.SecondesAffichees);
    }
}
