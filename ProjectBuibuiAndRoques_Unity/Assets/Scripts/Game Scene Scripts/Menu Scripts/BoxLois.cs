using ProjectRoquesAndBuiBui;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Remplit la fenêtre des lois : une ligne par loi, avec son prix et ses effets.</summary>
public class BoxLois : MonoBehaviour {

    public Transform loiModel;

	void Start () {
        Ville v = FindObjectOfType<GameManager>().ville;

        foreach(Legislation l in v.LoisExistantes)
        {
            Transform temp = Instantiate(loiModel, transform.Find("Container"));
            temp.Find("Title").GetComponent<Text>().text = l.Nom;
            temp.Find("Description").GetComponent<Text>().text = l.Resume();
            temp.gameObject.SetActive(true);
        }
	}
}
