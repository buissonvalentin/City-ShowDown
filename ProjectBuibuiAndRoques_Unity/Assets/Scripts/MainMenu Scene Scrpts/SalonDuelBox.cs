using UnityEngine;
using UnityEngine.UI;
using ProjectRoquesAndBuiBui;

/// <summary>
/// Le salon du duel, construit par le code : on y crée une partie (un code de salon s'affiche) ou on en rejoint une
/// avec le code d'un ami. L'hôte choisit le mode et donne le départ ; la partie se lance alors chez tous.
/// </summary>
public class SalonDuelBox : MonoBehaviour
{
    const string CleDuNom = "NomDeMaire";

    RectTransform panneau, entree, salon;
    InputField champNom, champCode;
    Text message, titreSalon, listeJoueurs, texteMode;
    Button lancer, changerDeMode;
    GameObject boiteAReafficher;
    ModeDeJeu mode = ModeDeJeu.ContreLaMontre;

    public static SalonDuelBox Ouvrir(Transform canvasMenu, GameObject boitePrecedente)
    {
        SalonDuelBox existante = canvasMenu.GetComponentInChildren<SalonDuelBox>(true);
        if (existante == null)
        {
            GameObject go = new GameObject("BoxSalonDuel", typeof(RectTransform));
            go.transform.SetParent(canvasMenu, false);
            existante = go.AddComponent<SalonDuelBox>();
            existante.Construire();
        }
        existante.boiteAReafficher = boitePrecedente;
        if (boitePrecedente != null) boitePrecedente.SetActive(false);
        existante.message.text = "";
        existante.gameObject.SetActive(true);
        return existante;
    }

    InputField Champ(Transform parent, string nom, string indice, Vector2 position, Vector2 taille, int limite)
    {
        RectTransform cadre = UiRuntime.CreerPanneau(parent, nom, UiRuntime.FondLeger, 10);
        UiRuntime.Placer(cadre, new Vector2(0.5f, 1), new Vector2(0.5f, 1), position, taille);
        Text saisie = UiRuntime.CreerTexte(cadre, "Texte", "", 24, TextAnchor.MiddleCenter, UiRuntime.Clair);
        UiRuntime.Etirer(saisie.rectTransform, 10, 4);
        saisie.supportRichText = false;
        Text fantome = UiRuntime.CreerTexte(cadre, "Indice", indice, 20, TextAnchor.MiddleCenter, new Color(0, 0, 0, 0.35f));
        UiRuntime.Etirer(fantome.rectTransform, 10, 4);
        InputField champ = cadre.gameObject.AddComponent<InputField>();
        champ.textComponent = saisie;
        champ.placeholder = fantome;
        champ.characterLimit = limite;
        return champ;
    }

    void Construire()
    {
        RectTransform racine = GetComponent<RectTransform>();
        UiRuntime.Placer(racine, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(900, 640));
        panneau = UiRuntime.CreerPanneau(racine, "Fond", UiRuntime.FondSombre);
        UiRuntime.Etirer(panneau, 0, 0);
        Text titre = UiRuntime.CreerTexte(panneau, "Titre", "Multijoueur : deux à quatre maires sur la même carte", 30, TextAnchor.MiddleCenter, UiRuntime.Clair);
        UiRuntime.Placer(titre.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(860, 50));
        message = UiRuntime.CreerTexte(panneau, "Message", "", 19, TextAnchor.MiddleCenter, UiRuntime.Rouge);
        UiRuntime.Placer(message.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(840, 52));

        // ----- Avant le salon : créer ou rejoindre -----
        entree = UiRuntime.CreerVide(panneau, "Entree");
        UiRuntime.Etirer(entree, 0, 0);
        Text regles = UiRuntime.CreerTexte(entree, "Regles", "Chacun bâtit sa ville de son côté, sans pause et à la même vitesse. Les villes se disputent trois jalons, les nouveaux habitants de la région et les prix de la bourse des ressources. On ne voit des autres que leurs chiffres.", 19, TextAnchor.UpperCenter, UiRuntime.Gris);
        UiRuntime.Placer(regles.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -72), new Vector2(800, 80));
        Text libelleNom = UiRuntime.CreerTexte(entree, "LibelleNom", "Votre nom de maire", 20, TextAnchor.MiddleRight, UiRuntime.Gris);
        UiRuntime.Placer(libelleNom.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-190, -170), new Vector2(300, 46));
        champNom = Champ(entree, "Nom", "Maire", new Vector2(130, -170), new Vector2(320, 46), 20);
        champNom.text = PlayerPrefs.GetString(CleDuNom, "");

        Button creer = UiRuntime.CreerBouton(entree, "Creer", "", 22, Creer);
        UiRuntime.Placer(creer.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -250), new Vector2(760, 86));
        Text texteCreer = creer.GetComponentInChildren<Text>();
        texteCreer.text = "<b><size=26>Créer un salon</size></b>\nVous hébergez la partie : un code s'affiche, à donner aux autres maires.";
        Text libelleCode = UiRuntime.CreerTexte(entree, "LibelleCode", "Ou rejoindre un salon : code reçu de l'hôte", 20, TextAnchor.MiddleCenter, UiRuntime.Gris);
        UiRuntime.Placer(libelleCode.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -362), new Vector2(760, 36));
        champCode = Champ(entree, "Code", "ABCDE-FGHJK", new Vector2(-130, -404), new Vector2(360, 52), 40);
        Infobulle.Ajouter(champCode, "<b>Code de salon</b>\nDix lettres et chiffres donnés par l'hôte : c'est son adresse sur le réseau, en plus court. Une adresse écrite en clair marche aussi (192.168.1.20, ou 127.0.0.1 pour une seconde fenêtre du jeu sur cette machine).");
        Button rejoindre = UiRuntime.CreerBouton(entree, "Rejoindre", "Rejoindre", 22, Rejoindre);
        UiRuntime.Placer(rejoindre.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(200, -404), new Vector2(260, 52));
        Button retour = UiRuntime.CreerBouton(entree, "Retour", "Retour", 22, Fermer);
        UiRuntime.Placer(retour.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(220, 44));

        // ----- Dans le salon -----
        salon = UiRuntime.CreerVide(panneau, "Salon");
        UiRuntime.Etirer(salon, 0, 0);
        titreSalon = UiRuntime.CreerTexte(salon, "Code", "", 22, TextAnchor.UpperCenter, UiRuntime.Clair);
        UiRuntime.Placer(titreSalon.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -72), new Vector2(820, 110));
        listeJoueurs = UiRuntime.CreerTexte(salon, "Joueurs", "", 24, TextAnchor.UpperLeft, UiRuntime.Clair);
        UiRuntime.Placer(listeJoueurs.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -196), new Vector2(560, 170));
        texteMode = UiRuntime.CreerTexte(salon, "Mode", "", 20, TextAnchor.MiddleCenter, UiRuntime.Gris);
        UiRuntime.Placer(texteMode.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-140, -384), new Vector2(520, 46));
        changerDeMode = UiRuntime.CreerBouton(salon, "ChangerDeMode", "Changer la durée", 20, () =>
        {
            SessionDuel s = PartieDuel.Session;
            if (s == null) return;
            s.ChoisirLeMode(s.Mode == ModeDeJeu.ContreLaMontre ? ModeDeJeu.Marathon : s.Mode == ModeDeJeu.Marathon ? ModeDeJeu.Sprint : ModeDeJeu.ContreLaMontre);
        }, UiRuntime.FondSurvol);
        UiRuntime.Placer(changerDeMode.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(270, -384), new Vector2(240, 46));
        lancer = UiRuntime.CreerBouton(salon, "Lancer", "Lancer la partie", 24, () =>
        {
            if (PartieDuel.Session != null) PartieDuel.Session.Lancer();
        });
        UiRuntime.Placer(lancer.GetComponent<RectTransform>(), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -452), new Vector2(420, 60));
        Button quitter = UiRuntime.CreerBouton(salon, "Quitter", "Quitter le salon", 22, () =>
        {
            PartieDuel.Quitter();
            message.text = "";
        });
        UiRuntime.Placer(quitter.GetComponent<RectTransform>(), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 16), new Vector2(260, 44));
        salon.gameObject.SetActive(false);
    }

    string Nom()
    {
        string nom = Trame.Proteger(champNom.text);
        if (nom.Length == 0) nom = "Maire";
        PlayerPrefs.SetString(CleDuNom, nom);
        return nom;
    }

    void Creer()
    {
        string erreur = PartieDuel.Heberger(Nom(), mode);
        message.text = erreur ?? "";
    }

    void Rejoindre()
    {
        if (champCode.text.Trim().Length == 0) { message.text = "Saisissez le code que l'hôte vous a donné."; return; }
        string erreur = PartieDuel.Rejoindre(champCode.text, Nom());
        message.text = erreur ?? "";
    }

    void Fermer()
    {
        PartieDuel.Quitter();
        gameObject.SetActive(false);
        if (boiteAReafficher != null) boiteAReafficher.SetActive(true);
    }

    void Update()
    {
        SessionDuel s = PartieDuel.Session;
        if (s != null && PartieDuel.Lancee)
        {
            // Le départ est donné : la partie est lancée, le salon s'efface.
            gameObject.SetActive(false);
            return;
        }
        if (s != null && s.Phase == PhaseDeDuel.Rompue)
        {
            message.text = s.Motif ?? "La liaison avec le salon est rompue.";
            PartieDuel.Quitter();
            s = null;
        }
        bool dansLeSalon = s != null;
        if (entree.gameObject.activeSelf == dansLeSalon) entree.gameObject.SetActive(!dansLeSalon);
        if (salon.gameObject.activeSelf != dansLeSalon) salon.gameObject.SetActive(dansLeSalon);
        if (Input.GetKeyDown(KeyCode.Escape) && !dansLeSalon) Fermer();
        if (!dansLeSalon) return;

        string bleu = UiRuntime.Hex(UiRuntime.Bleu);
        if (s.EstHote)
            titreSalon.text = "Code du salon :  <size=36><b><color=" + bleu + ">" + PartieDuel.Code + "</color></b></size>\n"
                + "<size=17>À donner aux autres maires, sur le même réseau que vous (ou par internet si votre box redirige le port " + TransportTcp.PortParDefaut
                + "). Pour une seconde fenêtre du jeu sur cette machine : 127.0.0.1</size>";
        else
            titreSalon.text = s.MonNumero < 0 ? "Connexion au salon…" : "Vous êtes dans le salon. L'hôte donnera le départ.";
        System.Text.StringBuilder sb = new System.Text.StringBuilder();
        foreach (JoueurDeDuel j in s.Joueurs)
            sb.Append(sb.Length > 0 ? "\n" : "").Append(j.Numero == 0 ? "★  " : "•  ").Append(j.Nom).Append(j.Numero == s.MonNumero ? "  (vous)" : "").Append(j.Numero == 0 ? "  — hôte" : "");
        for (int vide = s.Joueurs.Count; vide < Equilibrage.JoueursMaxEnDuel; vide++) sb.Append("\n<color=#00000055>•  place libre</color>");
        listeJoueurs.text = sb.ToString();
        ConfigPartie config = ConfigPartie.Pour(s.Mode);
        texteMode.text = "Durée : <b>" + (config.DureeSecondes >= 3600 ? "1 heure" : (config.DureeSecondes / 60) + " minutes") + "</b>  ·  " + config.Nom;
        changerDeMode.gameObject.SetActive(s.EstHote);
        lancer.gameObject.SetActive(s.EstHote);
        lancer.interactable = s.Joueurs.Count >= 2;
        if (s.EstHote && s.Joueurs.Count < 2 && message.text.Length == 0) message.text = "";
    }
}
