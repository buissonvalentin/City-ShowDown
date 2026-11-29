using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests.Banc
{
    /// <summary>
    /// Garde-fous de l'équilibrage : des parties complètes jouées par des joueurs simulés.
    /// Ces tests ne figent pas des chiffres exacts mais des propriétés que le jeu doit garder
    /// quand on retouche les réglages.
    /// </summary>
    public class EquilibrageTests
    {
        static ResultatPartie Classique(ProfilBot profil)
        {
            return BotJoueur.Jouer(ConfigPartie.Pour(ModeDeJeu.ContreLaMontre), profil);
        }

        [Test]
        public void LaSimulationEstDeterministe()
        {
            ResultatPartie a = Classique(ProfilBot.Bon());
            ResultatPartie b = Classique(ProfilBot.Bon());
            Assert.AreEqual(a.Score.Total, b.Score.Total);
            Assert.AreEqual(a.Ville.Population, b.Ville.Population);
            Assert.AreEqual(a.Ville.Argent, b.Ville.Argent);
        }

        [Test]
        public void NeRienFaireRapportePresqueRien()
        {
            ResultatPartie oisif = Classique(ProfilBot.Inactifs());
            ResultatPartie moyen = Classique(ProfilBot.Moyen());
            Assert.AreEqual(Equilibrage.ArgentDepart, oisif.Ville.Argent, "aucune rente sans ville");
            Assert.Greater(moyen.Score.Total, oisif.Score.Total * 4);
        }

        [Test]
        public void MieuxJouerRapportePlus()
        {
            int debutant = Classique(ProfilBot.Debutant()).Score.Total;
            int moyen = Classique(ProfilBot.Moyen()).Score.Total;
            int bon = Classique(ProfilBot.Bon()).Score.Total;
            int expert = Classique(ProfilBot.Expert()).Score.Total;
            Assert.Less(debutant, moyen);
            Assert.Less(moyen, bon);
            Assert.Less(bon, expert);
        }

        [Test]
        public void UnJoueurMoyenBatitUneVraieVilleSansSeRuiner()
        {
            ResultatPartie r = Classique(ProfilBot.Moyen());
            Assert.Greater(r.Ville.Population, 1500);
            Assert.Greater(r.Ville.Revenu, 0f, "la ville est rentable en fin de partie");
            Assert.Greater(r.ArgentMinimum, 0f, "jamais en faillite");
            Assert.GreaterOrEqual(r.Ville.Bonheur, 50f);
            Assert.GreaterOrEqual(r.Ville.NombreDefisRemportes, 1);
        }

        [Test]
        public void LaMetropoleResteUnExploit()
        {
            ResultatPartie moyen = Classique(ProfilBot.Moyen());
            ResultatPartie expert = Classique(ProfilBot.Expert());
            Assert.Less(moyen.Ville.Population, Defi.PopulationMetropole, "hors de portée d'un joueur moyen");
            Assert.GreaterOrEqual(expert.Ville.Population, Defi.PopulationGrandeVille, "un expert dépasse la grande ville");
        }

        [Test]
        public void AucuneComposanteNeDomineLeScore()
        {
            foreach (ModeDeJeu mode in new[] { ModeDeJeu.ContreLaMontre, ModeDeJeu.Sprint, ModeDeJeu.Austerite })
            foreach (ProfilBot profil in new[] { ProfilBot.Moyen(), ProfilBot.Bon(), ProfilBot.Expert() })
            {
                Score s = BotJoueur.Jouer(ConfigPartie.Pour(mode), profil).Score;
                foreach (int points in new[] { s.PointsPopulation, s.PointsArgent, s.PointsRevenu, s.PointsBonheur, s.PointsDefis })
                    Assert.Less(points, s.Total * 0.6f, mode + " / " + profil.Nom + " : une composante pèse plus de 60 % du score");
            }
        }

        [Test]
        public void MatraquerFiscalementNestPasLaMeilleureStrategie()
        {
            int normal = Classique(ProfilBot.Bon()).Score.Total;
            ResultatPartie fiscaliste = Classique(ProfilBot.Fiscaliste());
            Assert.Less(fiscaliste.Score.Total, normal / 2);
            Assert.Less(fiscaliste.Ville.Bonheur, Equilibrage.BonheurMinPourArriver, "dix points d'impôt de plus : plus personne ne veut venir");

            // Une hausse modérée reste un choix défendable, pas une évidence.
            int modere = Classique(ProfilBot.ImpotsPlus5()).Score.Total;
            Assert.Less(modere, normal * 1.25f);
        }

        [Test]
        public void NegligerCultureEtTourismeCouteDesPoints()
        {
            int complet = Classique(ProfilBot.Bon()).Score.Total;
            int sansServices = Classique(ProfilBot.SansServices()).Score.Total;
            Assert.Less(sansServices, complet);
        }

        [Test]
        public void LesServicesAidentSansDevenirIncontournables()
        {
            // Hôpital, hôtel, gare, banque... : un plus pour qui les construit, pas une recette qui écrase le reste.
            foreach (bool expert in new[] { false, true })
            {
                int sans = Classique(expert ? ProfilBot.Expert() : ProfilBot.Bon()).Score.Total;
                int avec = Classique(expert ? ProfilBot.ExpertServices() : ProfilBot.BonServices()).Score.Total;
                Assert.Greater(avec, sans * 0.97f, "les services ne doivent pas coûter plus qu'ils n'apportent");
                Assert.Less(avec, sans * 1.20f, "les services ne doivent pas valoir plus d'un cinquième du score");
            }
        }

        [Test]
        public void LAusteriteEstPlusDureQueLaPartieClassique()
        {
            ProfilBot profil = ProfilBot.Bon();
            int classique = Classique(profil).Score.Total;
            int austerite = BotJoueur.Jouer(ConfigPartie.Pour(ModeDeJeu.Austerite), ProfilBot.Bon()).Score.Total;
            Assert.Less(austerite, classique);
            Assert.Greater(austerite, 0);
        }

        [Test]
        public void LeSprintDonneDejaUneVille()
        {
            ResultatPartie r = BotJoueur.Jouer(ConfigPartie.Pour(ModeDeJeu.Sprint), ProfilBot.Bon());
            Assert.AreEqual(40, r.Config.NombreDeTours);
            Assert.Greater(r.Ville.Population, 300);
            Assert.Greater(r.Score.Total, Classique(ProfilBot.Inactifs()).Score.Total);
        }

        /// <summary>Écrit le rapport chiffré du banc d'essai dans Logs/equilibrage-rapport.txt.</summary>
        [Test]
        public void LeRapportDuBancEstProduit()
        {
            BancEquilibrage.EcrireRapport();
            FileAssert.Exists(BancEquilibrage.CheminRapport);
        }
    }
}
