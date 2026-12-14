using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests
{
    /// <summary>Hôpital, hôtel, station d'épuration, marché couvert, gare routière, ferme solaire, médiathèque, banque.</summary>
    public class ServicesTests
    {
        static float Facteur(Ville v, string nom)
        {
            foreach (Ville.FacteurBonheur f in v.DetailBonheur())
                if (f.Nom == nom) return f.Points;
            Assert.Fail("facteur de bonheur inconnu : " + nom);
            return 0f;
        }

        static Ville VilleAvec(string nom)
        {
            Ville v = Outils.PetiteVille();
            if (nom != null) Outils.AuDessus(v, nom, 14);
            return v;
        }

        [Test]
        public void LHopitalApporteDeLaSanteEtTientLaCanicule()
        {
            Ville sans = VilleAvec(null), avec = VilleAvec("Hôpital");
            Outils.Tours(sans, 6);
            Outils.Tours(avec, 6);
            Assert.AreEqual(0f, Facteur(sans, "Santé"), 0.001f);
            Assert.AreEqual(Equilibrage.BonheurHopital, Facteur(avec, "Santé"), 0.001f);

            sans.DeclencherEvenement(TypeEvenement.Canicule);
            avec.DeclencherEvenement(TypeEvenement.Canicule);
            Outils.Tours(sans, 1);
            Outils.Tours(avec, 1);
            Assert.AreEqual(-Equilibrage.MoralPerduCanicule, Facteur(sans, "Événements"), 0.001f);
            Assert.AreEqual(0f, Facteur(avec, "Événements"), 0.001f);
        }

        [Test]
        public void UnHopitalSansRouteNeSoignePersonne()
        {
            Ville v = Outils.PetiteVille();
            Assert.IsTrue(v.PlacerUnAmenagement(Catalogue.Creer("Hôpital", 30, Outils.YRue + 10)));
            Outils.Tours(v, 3);
            Assert.IsFalse(v.AUnHopital);
            Assert.AreEqual(0f, Facteur(v, "Santé"), 0.001f);
        }

        [Test]
        public void LHotelFaitProfiterDesEvenements()
        {
            Ville sans = VilleAvec(null), avec = VilleAvec("Palace Hôtel");
            Outils.Tours(sans, 6);
            Outils.Tours(avec, 6);
            Assert.AreEqual(Equilibrage.AttractiviteFestival, sans.AttractiviteDuFestival);
            Assert.AreEqual(Equilibrage.AttractiviteFestivalAvecHotel, avec.AttractiviteDuFestival);

            // Visite officielle réussie : la prime est plus forte avec un hôtel.
            float[] gains = new float[2];
            Ville[] villes = { sans, avec };
            for (int i = 0; i < 2; i++)
            {
                Ville v = villes[i];
                v.DeclencherEvenement(TypeEvenement.VisiteOfficielle);
                Outils.Tours(v, 3);
                v.Bonheur = 95f;
                float avant = v.Argent;
                Outils.Tours(v, 1);
                Assert.IsNull(v.EvenementEnCours);
                gains[i] = v.Argent - avant;
            }
            Assert.Greater(gains[1] - gains[0], Equilibrage.PrimeVisiteFixe * (Equilibrage.PrimeVisiteAvecHotel - 1f) * 0.8f);
        }

        [Test]
        public void LaStationDEpurationAssainitEtRendDeLEau()
        {
            Ville sans = VilleAvec(null), avec = VilleAvec("Station d'épuration");
            Outils.Tours(sans, 8);
            Outils.Tours(avec, 8);
            Assert.AreEqual(sans.Emissions + Catalogue.Creer("Station d'épuration").Pollution, avec.Emissions, 0.01f);
            Assert.AreEqual(0f, sans.EauRecyclee);
            Assert.Greater(avec.EauRecyclee, 0f);
            Assert.LessOrEqual(avec.EauRecyclee, Equilibrage.EauRecycleeMaxParStation);
            Assert.Less(avec.EauConsomme, sans.EauConsomme);
        }

        [Test]
        public void LeMarcheCouvertValoriseLaNourriture()
        {
            Ville sans = VilleAvec(null), avec = VilleAvec("Marché couvert");
            Outils.Tours(sans, 2);
            Outils.Tours(avec, 2);
            Assert.AreEqual(Equilibrage.PrixNourriture, sans.PrixDeLaNourriture);
            Assert.AreEqual(Equilibrage.PrixNourriture * (1f + Equilibrage.PrimeDuMarcheSurLaNourriture), avec.PrixDeLaNourriture, 0.001f);

            Ville loin = Outils.PetiteVille();
            Assert.IsTrue(loin.PlacerUnAmenagement(Catalogue.Creer("Marché couvert", 30, Outils.YRue + 10)));
            Outils.Tours(loin, 2);
            Assert.AreEqual(Equilibrage.PrixNourriture, loin.PrixDeLaNourriture, "un marché sans route ne vend rien");
        }

        [Test]
        public void LaGareRoutiereAllegeLesRoutes()
        {
            Ville sans = VilleAvec(null), avec = VilleAvec("Gare routière");
            Outils.Tours(sans, 10);
            Outils.Tours(avec, 10);
            Assert.AreEqual(1f, sans.PartDuTraficSurLaRoute);
            Assert.AreEqual(1f - Equilibrage.TraficRetireParLaGare, avec.PartDuTraficSurLaRoute, 0.001f);
            float chargeSans = sans.ChargeEn(1, Outils.YRue), chargeAvec = avec.ChargeEn(1, Outils.YRue);
            Assert.Greater(chargeSans, 0f);
            Assert.Less(chargeAvec, chargeSans * 0.85f);
        }

        [Test]
        public void LaFermeSolaireProduitSansVentNiPersonnel()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 10);
            CompagnieElectricite ferme = (CompagnieElectricite)Outils.AuDessus(v, "Ferme solaire", 1);
            ferme.EnergieProduite = ferme.ProductionMax;
            for (int i = 0; i < 5; i++)
            {
                Outils.Tours(v, 1);
                Assert.AreEqual(1f, v.Rendement(ferme));
                Assert.AreEqual(ferme.ProductionMax, v.EnergieProduite, 1f);
            }
            Assert.AreEqual(0, ferme.Pollution);
            Assert.AreEqual(0f, Ville.EauConsommeePar(ferme));
        }

        [Test]
        public void LaMediathequePlaitALaClasseMoyenne()
        {
            Ville sans = VilleAvec(null), avec = VilleAvec("Médiathèque");
            Outils.Tours(sans, 8);
            Outils.Tours(avec, 8);
            Assert.GreaterOrEqual(avec.BesoinsDeClasse(ClasseSocial.moyenne) - sans.BesoinsDeClasse(ClasseSocial.moyenne), Equilibrage.BonheurMediatheque - 0.01f);
            Assert.Greater(avec.Culture, sans.Culture);
        }

        [Test]
        public void LaBanqueVerseUnInteretPlafonne()
        {
            Ville v = VilleAvec("Banque");
            Outils.Tours(v, 1);
            v.Argent = 4000000f;
            Assert.AreEqual(4000000f * Equilibrage.TauxInteretBancaire, v.InteretsBancaires, 1f);
            v.Argent = 90000000f;
            Assert.AreEqual(Equilibrage.InteretsBancairesMax, v.InteretsBancaires);
            v.Argent = -500000f;
            Assert.AreEqual(0f, v.InteretsBancaires);

            // L'intérêt arrive bien dans le revenu du mois.
            // L'intérêt arrive bien dans le revenu du mois : c'est l'essentiel de l'écart avec une ville sans banque.
            Ville sans = VilleAvec(null);
            Outils.Tours(sans, 1);
            sans.Argent = 90000000f;
            v.Argent = 90000000f;
            Outils.Tours(sans, 1);
            Outils.Tours(v, 1);
            float entretien = ((Batiment)Catalogue.Creer("Banque")).CoutMensuel;
            Assert.AreEqual(sans.Revenu + Equilibrage.InteretsBancairesMax - entretien, v.Revenu, 3000f);

            Ville loin = Outils.PetiteVille();
            Assert.IsTrue(loin.PlacerUnAmenagement(Catalogue.Creer("Banque", 30, Outils.YRue + 10)));
            Outils.Tours(loin, 1);
            Assert.AreEqual(0f, loin.InteretsBancaires);
        }

        [Test]
        public void HopitalGareEtBanqueSontUniques()
        {
            foreach (string nom in new[] { "Hôpital", "Gare routière", "Banque" })
            {
                Ville v = VilleAvec(nom);
                Amenagement second = Catalogue.Creer(nom, 20, Outils.YRue - 4);
                Assert.IsTrue(Ville.EstUnique(second), nom);
                Assert.IsTrue(v.DejaPose(second), nom);
                StringAssert.Contains("un seul suffit", v.RaisonDuRefus(second), nom);
            }
            Ville h = VilleAvec("Palace Hôtel");
            Assert.IsNull(h.RaisonDuRefus(Catalogue.Creer("Palace Hôtel", 20, Outils.YRue - 4)), "on peut avoir plusieurs hôtels");
        }
    
        [Test]
        public void SansCamionUnCommerceFinitParSArreterEtUneLivraisonLeRelance()
        {
            Ville v = Outils.VilleVide();
            Outils.Rue(v, 40);
            Outils.AuDessus(v, "Tous Allo", 1);
            Outils.AuDessus(v, "Parc Eolienne", 5);
            Outils.AuDessus(v, "Ferme Bio", 7);
            for (int i = 0; i < 6; i++) Outils.EnDessous(v, "Immeuble d'Ouvriers", 1 + i);
            Amenagement commerce = Outils.AuDessus(v, "Caffe", 12);
            for (int i = 0; i < 20; i++) v.Tour();
            Assert.AreEqual(0, v.BatimentsALArret, "sans affichage, l'approvisionnement est tenu pour acquis");
            float avec = v.Revenu;

            v.LivraisonsParLaRue = true;
            Assert.IsFalse(v.AttendUnCamion(commerce), "un bâtiment neuf a de quoi tenir");
            for (int i = 0; i < (int)Equilibrage.AutonomieALaPose - 1; i++) v.Tour();
            Assert.IsTrue(v.AttendUnCamion(commerce));
            Assert.IsFalse(v.ALArret(commerce));
            v.Tour();
            Assert.IsTrue(v.ALArret(commerce), "plus de stock : le commerce s'arrête");
            Assert.Less(v.Revenu, avec, "à l'arrêt, il ne rapporte plus");

            foreach (Amenagement a in v.Amenagements) if (Ville.TientUnStock(a)) v.Livrer(a);
            v.Tour();
            Assert.IsFalse(v.ALArret(commerce));
            Assert.AreEqual(0, v.BatimentsALArret);
        }
}
}
