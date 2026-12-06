using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests
{
    /// <summary>Phase 3, second volet : trimestres tamponnés, décrets d'urgence, cartes de l'UE, promesses.</summary>
    public class TrimestresTests
    {
        static Ville VilleATrimestres()
        {
            Ville v = Outils.PetiteVille();
            v.AppliquerOptions(new OptionsPartie { Trimestres = true, NombreDeTours = 120, Graine = 4 });
            Outils.Tours(v, 12);
            Assert.Greater(v.Population, 0);
            return v;
        }

        [Test]
        public void SansLOptionPasDeTrimestres()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 40);
            Assert.AreEqual(0, v.DureeDuTrimestre);
            Assert.AreEqual(0, v.Bilans.Count);
            Assert.IsNull(v.ProposerUnePromesse(TypeEvenement.Incendie));
        }

        [Test]
        public void LeBilanTombeToutesLesTrenteMois()
        {
            Ville v = VilleATrimestres();
            Assert.AreEqual(30, v.DureeDuTrimestre);
            Assert.AreEqual(1, v.Trimestre);
            int reste = 30 - v.NumeroTour;
            Assert.AreEqual(reste, v.MoisAvantLeBilan);
            Outils.Tours(v, reste);
            Assert.AreEqual(1, v.Bilans.Count, "au mois 30");
            Assert.AreEqual(3, v.CartesProposees.Count, "trois cartes de l'UE avec le bilan");
            Outils.Tours(v, 1);
            Assert.AreEqual(2, v.Trimestre);
            Outils.Tours(v, 70);
            Assert.AreEqual(3, v.Bilans.Count, "plus de bilan au quatrième trimestre : c'est la fin du mandat qui juge");
            Assert.AreEqual(0, v.MoisAvantLeBilan);
        }

        [Test]
        public void UnMandatFlorissantAttireDavantage()
        {
            Ville v = VilleATrimestres();
            v.Bonheur = 80f; v.Argent = 5000000f; v.Revenu = 1000f;
            BilanDeTrimestre b = v.RendreLeBilan();
            Assert.AreEqual(TamponDeTrimestre.Florissant, b.Tampon, string.Join(" ; ", b.Reproches.ToArray()));
            Assert.AreEqual(30, v.MoisFlorissants);
            Assert.IsFalse(v.DecretDisponible, "pas de décret quand tout va bien");
            Assert.IsFalse(v.Decreter(TypeDecret.EmpruntDUrgence));
        }

        [Test]
        public void UnMandatSousTensionOuvreUnSeulDecret()
        {
            Ville v = VilleATrimestres();
            v.Bonheur = 40f;
            BilanDeTrimestre b = v.RendreLeBilan();
            Assert.AreEqual(TamponDeTrimestre.SousTension, b.Tampon);
            Assert.That(b.Reproches, Has.Count.GreaterThan(0));
            Assert.AreEqual(0, v.MoisFlorissants);
            Assert.IsTrue(v.DecretDisponible);
            float avant = v.Argent;
            Assert.IsTrue(v.Decreter(TypeDecret.EmpruntDUrgence));
            Assert.AreEqual(avant + Equilibrage.MontantDeLEmprunt, v.Argent, 1f);
            Assert.AreEqual(Equilibrage.MontantDeLEmprunt * Equilibrage.CoutDeLEmprunt, v.DetteDUrgence, 1f);
            Assert.IsFalse(v.Decreter(TypeDecret.TreveSociale), "un seul décret par trimestre");
            Assert.AreEqual(3, Ville.Decrets.Length);
        }

        [Test]
        public void LEmpruntSeRembourseEtSeSoldeALaCloture()
        {
            Ville v = VilleATrimestres();
            v.Bonheur = 40f;
            v.RendreLeBilan();
            v.Decreter(TypeDecret.EmpruntDUrgence);
            float dette = v.DetteDUrgence;
            v.Tour();
            Assert.AreEqual(dette - Equilibrage.RemboursementMensuel, v.DetteDUrgence, 1f);
            float caisse = v.Argent, reste = v.DetteDUrgence;
            v.CloreLeMandat();
            Assert.AreEqual(caisse - reste, v.Argent, 1f);
            Assert.AreEqual(0f, v.DetteDUrgence);
        }

        [Test]
        public void LaTreveSocialeRendDuBonheur()
        {
            Ville sans = VilleATrimestres(), avec = VilleATrimestres();
            foreach (Ville v in new[] { sans, avec }) { v.Bonheur = 40f; v.RendreLeBilan(); }
            Assert.IsTrue(avec.Decreter(TypeDecret.TreveSociale));
            sans.Tour(); avec.Tour();
            Assert.Greater(avec.Bonheur, sans.Bonheur);
            Assert.Less(avec.Revenu, sans.Revenu, "l'impôt sur le revenu rapporte moins pendant la trêve");
        }

        [Test]
        public void LesCartesRepondentALaVille()
        {
            Ville v = VilleATrimestres();
            v.Revenu = -200000f;
            v.RendreLeBilan();
            Assert.AreEqual(3, v.CartesProposees.Count);
            Assert.AreEqual(TypeCarte.FiletBudgetaire, v.CartesProposees[0].Type, "le déficit passe devant");
            StringAssert.Contains("déficit", v.CartesProposees[0].Pourquoi);
        }

        [Test]
        public void UneSeuleCarteEstRetenueEtNeRevientPas()
        {
            Ville v = VilleATrimestres();
            v.Revenu = -200000f;
            v.RendreLeBilan();
            Assert.IsTrue(v.RetenirLaCarte(TypeCarte.FiletBudgetaire));
            Assert.AreEqual(0, v.CartesProposees.Count, "les deux autres sont perdues");
            Assert.AreEqual(TypeCarte.FiletBudgetaire, v.CarteActive.Type);
            Assert.AreEqual(30, v.MoisDeCarteRestants);
            Assert.IsFalse(v.RetenirLaCarte(TypeCarte.FiletBudgetaire));
            v.Revenu = -200000f;
            v.RendreLeBilan();
            foreach (Carte c in v.CartesProposees) Assert.AreNotEqual(TypeCarte.FiletBudgetaire, c.Type);
            Outils.Tours(v, 30);
            Assert.IsNull(v.CarteActive, "une carte dure un trimestre");
        }

        [Test]
        public void LesCartesDeSecoursNeVontPasAUneVilleRiche()
        {
            // Caisse pleine et budget en excédent : ni fonds de cohésion ni filet budgétaire, même pour compléter l'offre.
            Ville v = VilleATrimestres();
            for (int tirage = 0; tirage < 12; tirage++)
            {
                v.Argent = 9000000f;
                v.Revenu = 600000f;
                v.RendreLeBilan();
                Assert.AreEqual(3, v.CartesProposees.Count, "tirage " + tirage);
                foreach (Carte c in v.CartesProposees)
                {
                    Assert.AreNotEqual(TypeCarte.FondsDeCohesion, c.Type, "tirage " + tirage);
                    Assert.AreNotEqual(TypeCarte.FiletBudgetaire, c.Type, "tirage " + tirage);
                }
                v.Tour();
            }
        }

        [Test]
        public void LeFondsDeCohesionVerseChaqueMois()
        {
            Ville sans = VilleATrimestres(), avec = VilleATrimestres();
            avec.ImposerLaCarte(TypeCarte.FondsDeCohesion, 30);
            sans.Tour(); avec.Tour();
            Assert.AreEqual(sans.Revenu + Equilibrage.VersementFondsDeCohesion, avec.Revenu, 1f);
        }

        [Test]
        public void LesAnciensBonusSontFermesDansUnMandatATrimestres()
        {
            Ville v = VilleATrimestres();
            Assert.IsFalse(v.ActiverBonus(Ville.BonusTheShow));
        }

        [Test]
        public void UnePromesseTenueAnnuleLaCrise()
        {
            Ville v = VilleATrimestres();
            Promesse p = v.ProposerUnePromesse(TypeEvenement.Incendie);
            Assert.IsNotNull(p, "pas de caserne : il y a de quoi parier");
            Assert.AreEqual(EtatPromesse.Proposee, p.Etat);
            Assert.IsTrue(v.Promettre());
            Assert.IsFalse(v.Promettre(), "on ne s'engage qu'une fois");
            Outils.AuDessus(v, "Caserne de pompiers", 14);
            Assert.IsTrue(v.JugerLaPromesse(TypeEvenement.Incendie), "la crise est annulée");
            Assert.AreEqual(EtatPromesse.Tenue, p.Etat);
            Assert.AreEqual((int)Equilibrage.PointsParPromesse, Score.Calculer(v).PointsPromesses);
            Assert.IsNull(v.PromesseEnCours);
        }

        [Test]
        public void UnePromesseTrahieCouteDuBonheur()
        {
            Ville sans = VilleATrimestres(), avec = VilleATrimestres();
            Promesse p = avec.ProposerUnePromesse(TypeEvenement.Incendie);
            avec.Promettre();
            Assert.IsFalse(avec.JugerLaPromesse(TypeEvenement.Incendie), "la crise arrive");
            Assert.AreEqual(EtatPromesse.Trahie, p.Etat);
            Assert.AreEqual(0, Score.Calculer(avec).PointsPromesses);
            sans.Tour(); avec.Tour();
            Assert.Less(avec.Bonheur, sans.Bonheur);
        }

        [Test]
        public void UnePromesseSansEngagementTombeSansEffet()
        {
            Ville v = VilleATrimestres();
            Promesse p = v.ProposerUnePromesse(TypeEvenement.Incendie);
            Assert.IsFalse(v.JugerLaPromesse(TypeEvenement.Incendie));
            Assert.AreEqual(EtatPromesse.Declinee, p.Etat);
            Ville prete = VilleATrimestres();
            Outils.AuDessus(prete, "Caserne de pompiers", 14);
            Assert.IsNull(prete.ProposerUnePromesse(TypeEvenement.Incendie), "rien à parier sur un acquis");
            Assert.IsNull(prete.ProposerUnePromesse(TypeEvenement.Festival), "on ne promet que devant une crise");
        }

        [Test]
        public void LesDemandesTombentEntreLesBilans()
        {
            Ville v = Outils.VilleVide();
            v.AppliquerOptions(new OptionsPartie { Societe = true, Trimestres = true, NombreDeTours = 120 });
            Outils.Rue(v, 40);
            Outils.AuDessus(v, "Tous Allo", 1);
            Outils.AuDessus(v, "Parc Eolienne", 5);
            Outils.AuDessus(v, "Ferme Bio", 7);
            for (int i = 0; i < 6; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 1 + i);
            Outils.Tours(v, 19);
            Assert.AreEqual(0, v.Demandes.Count);
            Outils.Tours(v, 1);
            Assert.AreEqual(1, v.Demandes.Count, "au mois 20");
            Outils.Tours(v, 29);
            Assert.AreEqual(1, v.Demandes.Count);
            Outils.Tours(v, 1);
            Assert.AreEqual(2, v.Demandes.Count, "au mois 50");
            Outils.Tours(v, 35);
            Assert.AreEqual(3, v.Demandes.Count, "au mois 85");
        }

        [Test]
        public void LeMandatSurvitALaSauvegarde()
        {
            Ville v = VilleATrimestres();
            v.Bonheur = 40f; v.Revenu = -200000f;
            v.RendreLeBilan();
            v.RetenirLaCarte(TypeCarte.FiletBudgetaire);
            v.Decreter(TypeDecret.EmpruntDUrgence);
            Ville r = EtatPartie.Capturer(v).Restaurer();
            Assert.AreEqual(30, r.DureeDuTrimestre);
            Assert.AreEqual(1, r.Bilans.Count);
            Assert.AreEqual(TamponDeTrimestre.SousTension, r.DernierBilan.Tampon);
            Assert.AreEqual(TypeCarte.FiletBudgetaire, r.CarteActive.Type);
            Assert.AreEqual(v.MoisDeCarteRestants, r.MoisDeCarteRestants);
            Assert.AreEqual(v.DetteDUrgence, r.DetteDUrgence);
            Assert.IsFalse(r.DecretDisponible);
        }
    }
}
