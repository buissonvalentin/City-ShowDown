using System.Collections.Generic;
using System.Threading;
using NUnit.Framework;
using ProjectRoquesAndBuiBui;

namespace CityShowdown.Tests
{
    /// <summary>Mode Duel : arbitre régional, effets sur la ville, session et transports.</summary>
    public class DuelTests
    {
        static ResumeMensuel Ville(int joueur, int score = 0, float attrait = 50f)
        {
            return new ResumeMensuel { Joueur = joueur, Nom = "M" + joueur, Tour = 1, Score = score, Attrait = attrait, PopulationOuvriere = 100, Bonheur = 60f };
        }

        [Test]
        public void LaBourseVendLeSurplusAuPrixFortQuandLaDemandeDepasseLOffre()
        {
            Region region = new Region(1, 120);
            ResumeMensuel vendeur = Ville(0), acheteur = Ville(1);
            vendeur.Solde[0] = 100f;
            acheteur.Solde[0] = -400f;
            VerdictRegional v = region.Juger(1, new List<ResumeMensuel> { vendeur, acheteur });
            Assert.AreEqual(Equilibrage.PrixEau * Equilibrage.TensionMaxDeLaBourse, v.Prix[0], 0.001f, "quatre fois plus de demande que d'offre : prix plafond");
            Assert.AreEqual(100f, v.PartDe(0).Vendu[0], 0.01f);
            Assert.AreEqual(100f, v.PartDe(1).Achete[0], 0.01f, "on ne peut acheter que ce qui est offert");
            Assert.AreEqual(100f * (v.Prix[0] - Equilibrage.ExportEau), v.PartDe(0).Argent, 0.01f);
            Assert.AreEqual(-100f * v.Prix[0], v.PartDe(1).Argent, 0.01f);
        }

        [Test]
        public void SansDemandeLaBourseNeChangeRien()
        {
            Region region = new Region(1, 120);
            ResumeMensuel a = Ville(0), b = Ville(1);
            a.Solde[2] = 50f; b.Solde[2] = 10f;
            VerdictRegional v = region.Juger(1, new List<ResumeMensuel> { a, b });
            Assert.AreEqual(Equilibrage.ExportNourriture, v.Prix[2], 0.001f);
            Assert.AreEqual(0f, v.PartDe(0).Argent);
            Assert.AreEqual(0f, v.PartDe(0).Vendu[2]);
        }

        [Test]
        public void UneVilleQuiRefuseDImporterNAchetePas()
        {
            Region region = new Region(1, 120);
            ResumeMensuel a = Ville(0), b = Ville(1);
            a.Solde[1] = 500f; b.Solde[1] = -200f; b.Importe = false;
            VerdictRegional v = region.Juger(1, new List<ResumeMensuel> { a, b });
            Assert.AreEqual(0f, v.PartDe(1).Achete[1]);
            Assert.AreEqual(0f, v.PartDe(1).Argent);
        }

        [Test]
        public void LaVilleLaPlusAttirantePrendUnePlusGrandePart()
        {
            Region region = new Region(1, 120);
            VerdictRegional v = region.Juger(1, new List<ResumeMensuel> { Ville(0, 0, 80f), Ville(1, 0, 40f) });
            Assert.Greater(v.PartDe(0).Migration, 1f);
            Assert.Less(v.PartDe(1).Migration, 1f);
            Assert.That(v.PartDe(0).Migration, Is.InRange(Equilibrage.MigrationMin, Equilibrage.MigrationMax));
            VerdictRegional seul = new Region(1, 120).Juger(1, new List<ResumeMensuel> { Ville(0, 0, 80f) });
            Assert.AreEqual(1f, seul.PartDe(0).Migration, "seul dans la région, pas de corde à tirer");
        }

        [Test]
        public void UnJalonRevientAuPremierEtResteVerrouille()
        {
            Region region = new Region(3, 120);
            Assert.AreEqual(3, region.Jalons.Count);
            Assert.AreEqual(TypeJalon.Population, region.Jalons[0].Type);
            ResumeMensuel a = Ville(0, 500), b = Ville(1, 900);
            b.Jalons = 1 << (int)TypeJalon.Population;
            VerdictRegional v = region.Juger(4, new List<ResumeMensuel> { a, b });
            Assert.AreEqual(1, v.Jalons[0].Detenteur);
            Assert.AreEqual(4, v.Jalons[0].Tour);
            a.Jalons = 1 << (int)TypeJalon.Population;
            a.Score = 5000;
            v = region.Juger(5, new List<ResumeMensuel> { a, b });
            Assert.AreEqual(1, v.Jalons[0].Detenteur, "le tampon est verrouillé");
        }

        [Test]
        public void LeMemeMoisLeMeilleurScoreLEmporte()
        {
            Region region = new Region(3, 120);
            ResumeMensuel a = Ville(0, 500), b = Ville(1, 900);
            a.Jalons = b.Jalons = 1 << (int)TypeJalon.Population;
            Assert.AreEqual(1, region.Juger(2, new List<ResumeMensuel> { a, b }).Jalons[0].Detenteur);
        }

        [Test]
        public void LeVerdictSurvitAuVoyage()
        {
            Region region = new Region(3, 120);
            ResumeMensuel a = Ville(0, 500, 70f), b = Ville(1, 900, 30f);
            a.Nom = "Élodie;/#|"; a.Solde[0] = 120.5f; b.Solde[0] = -60f; b.Jalons = 1; b.Tampon = 1; b.Termine = true;
            VerdictRegional v = region.Juger(7, new List<ResumeMensuel> { a, b });
            VerdictRegional lu = VerdictRegional.Lire(v.Ecrire());
            Assert.IsNotNull(lu);
            Assert.AreEqual(7, lu.Tour);
            Assert.AreEqual(v.Prix[0], lu.Prix[0], 0.01f);
            Assert.AreEqual(2, lu.Parts.Count);
            Assert.AreEqual(v.PartDe(0).Argent, lu.PartDe(0).Argent, 0.01f);
            Assert.AreEqual(v.PartDe(0).Migration, lu.PartDe(0).Migration, 0.01f);
            Assert.AreEqual(3, lu.Jalons.Count);
            Assert.AreEqual(v.Jalons[0].Detenteur, lu.Jalons[0].Detenteur);
            Assert.AreEqual(2, lu.Villes.Count);
            Assert.AreEqual("Élodie", lu.Villes[0].Nom, "les séparateurs sont retirés des noms");
            Assert.AreEqual(120.5f, lu.Villes[0].Solde[0], 0.01f);
            Assert.IsTrue(lu.Villes[1].Termine);
            Assert.AreEqual(1, lu.Villes[1].Tampon);
            Assert.IsNull(VerdictRegional.Lire("n'importe quoi"));
            Assert.IsNull(ResumeMensuel.Lire("1;2;3"));
        }

        [Test]
        public void LaVilleEncaisseLaBourseEtLesJalons()
        {
            Ville sans = Outils.PetiteVille(), avec = Outils.PetiteVille();
            Outils.Tours(sans, 12); Outils.Tours(avec, 12);
            avec.EntrerEnDuel(1);
            Assert.IsTrue(avec.EnDuel);
            VerdictRegional v = new VerdictRegional { Tour = 12 };
            PartRegionale part = new PartRegionale { Joueur = 1, Argent = 40000f, Migration = 1.4f };
            v.Parts.Add(part);
            v.Jalons.Add(new Jalon { Type = TypeJalon.Gare, Detenteur = 1, NomDuDetenteur = "moi" });
            v.Jalons.Add(new Jalon { Type = TypeJalon.Hopital, Detenteur = 0, NomDuDetenteur = "l'autre" });
            int avant = Score.Calculer(avec).Total;
            avec.RecevoirLeVerdict(v);
            Assert.AreEqual(1, avec.JalonsRemportes);
            Assert.AreEqual((int)Equilibrage.PointsParJalon, Score.Calculer(avec).PointsJalons);
            Assert.AreEqual(avant + (int)Equilibrage.PointsParJalon, Score.Calculer(avec).Total);
            sans.Tour(); avec.Tour();
            Assert.AreEqual(sans.Revenu + 40000f, avec.Revenu, 1f, "la recette de la bourse entre dans le revenu du mois");
            Assert.AreEqual(1.4f, avec.PartMigratoire, 0.001f);
            float revenu = avec.Revenu;
            sans.Tour(); avec.Tour();
            Assert.AreEqual(1f, avec.PartMigratoire, "un verdict ne sert qu'un mois");
            Assert.AreEqual(sans.Revenu, avec.Revenu, 1f);
        }

        [Test]
        public void LImportationCouvreLaPenurie()
        {
            Ville sans = Outils.PetiteVille(), avec = Outils.PetiteVille();
            foreach (Ville v in new[] { sans, avec })
            {
                Outils.Tours(v, 12);
                foreach (Amenagement a in v.Amenagements)
                    if (a is CompagnieEau) (a as CompagnieEau).EauProduite = 0;
            }
            avec.EntrerEnDuel(0);
            sans.Tour();
            float besoin = sans.EauConsomme;
            Assert.Greater(besoin, 0f);
            VerdictRegional verdict = new VerdictRegional();
            PartRegionale part = new PartRegionale { Joueur = 0 };
            part.Achete[0] = besoin * 2f;
            verdict.Parts.Add(part);
            avec.RecevoirLeVerdict(verdict);
            avec.Tour();
            Assert.Greater(avec.Bonheur, sans.Bonheur, "l'eau importée évite la pénurie");
            Assert.AreEqual(besoin * 2f, avec.Importation(RessourceRegionale.Eau), 0.01f);
        }

        [Test]
        public void LeResumeDitLEssentielDeLaVille()
        {
            Ville v = Outils.PetiteVille();
            Outils.Tours(v, 12);
            ResumeMensuel r = v.Resumer(2, "Camille");
            Assert.AreEqual(v.Population, r.Population);
            Assert.AreEqual(v.NumeroTour, r.Tour);
            Assert.AreEqual(v.EauProduite - v.EauConsomme, r.Solde[0], 0.01f);
            Assert.AreEqual(Score.Calculer(v).Total, r.Score);
            Assert.IsFalse(r.Termine);
            float attrait = v.AttraitMigratoire;
            v.CoefImpotOuvriere = 40f; v.CoefImpotMoyenne = 40f; v.CoefImpotAisee = 40f;
            Assert.Less(v.AttraitMigratoire, attrait, "l'impôt pèse sur l'attrait");
            ResumeMensuel lu = ResumeMensuel.Lire(r.Ecrire());
            Assert.AreEqual(r.Population, lu.Population);
            Assert.AreEqual("Camille", lu.Nom);
        }

        [Test]
        public void LeCodeDeSalonRedonneLAdresse()
        {
            string code = CodeDeSalon.Ecrire("192.168.1.20", 47120);
            Assert.AreEqual(11, code.Length);
            string adresse; int port;
            Assert.IsTrue(CodeDeSalon.Lire(code.ToLower(), out adresse, out port));
            Assert.AreEqual("192.168.1.20", adresse);
            Assert.AreEqual(47120, port);
            Assert.IsTrue(CodeDeSalon.Lire("10.0.0.7:5000", out adresse, out port));
            Assert.AreEqual("10.0.0.7", adresse);
            Assert.AreEqual(5000, port);
            Assert.IsTrue(CodeDeSalon.Lire("localhost", out adresse, out port));
            Assert.AreEqual(TransportTcp.PortParDefaut, port);
            Assert.IsFalse(CodeDeSalon.Lire("", out adresse, out port));
        }

        // ----- Session -----

        class Table
        {
            public TransportMemoire Reseau = TransportMemoire.Hote();
            public SessionDuel Hote;
            public List<SessionDuel> Invites = new List<SessionDuel>();

            public Table(int invites, ModeDeJeu mode = ModeDeJeu.Sprint)
            {
                Hote = SessionDuel.Heberger(Reseau, "Hôte", mode, 42);
                for (int i = 0; i < invites; i++) Invites.Add(SessionDuel.Rejoindre(Reseau.Inviter(), "Invité " + (i + 1)));
                Pomper();
            }

            public void Pomper()
            {
                for (int k = 0; k < 4; k++)
                {
                    Hote.Pomper();
                    foreach (SessionDuel s in Invites) s.Pomper();
                }
            }

            public IEnumerable<SessionDuel> Tous()
            {
                yield return Hote;
                foreach (SessionDuel s in Invites) yield return s;
            }
        }

        [Test]
        public void LeSalonRassembleLesMairesEtLanceLaMemePartie()
        {
            Table t = new Table(2);
            Assert.AreEqual(3, t.Hote.Joueurs.Count);
            Assert.AreEqual(1, t.Invites[0].MonNumero);
            Assert.AreEqual(2, t.Invites[1].MonNumero);
            Assert.AreEqual(3, t.Invites[1].Joueurs.Count);
            Assert.AreEqual("Hôte", t.Invites[0].Joueur(0).Nom);
            int departs = 0;
            foreach (SessionDuel s in t.Tous()) s.Depart += () => departs++;
            Assert.IsFalse(t.Invites[0].Lancer(), "seul l'hôte lance");
            Assert.IsTrue(t.Hote.Lancer());
            t.Pomper();
            Assert.AreEqual(3, departs);
            foreach (SessionDuel s in t.Tous())
            {
                Assert.AreEqual(PhaseDeDuel.EnJeu, s.Phase);
                Assert.AreEqual(42, s.Graine);
                Assert.AreEqual(ModeDeJeu.Sprint, s.Mode);
            }
        }

        [Test]
        public void LeSalonRefuseLeCinquiemeEtLesRetardataires()
        {
            Table t = new Table(3);
            SessionDuel cinquieme = SessionDuel.Rejoindre(t.Reseau.Inviter(), "Trop tard");
            t.Pomper(); cinquieme.Pomper();
            Assert.AreEqual(4, t.Hote.Joueurs.Count);
            Assert.AreEqual(PhaseDeDuel.Rompue, cinquieme.Phase);
            StringAssert.Contains("complet", cinquieme.Motif);

            Table u = new Table(1);
            u.Hote.Lancer();
            SessionDuel retard = SessionDuel.Rejoindre(u.Reseau.Inviter(), "Retard");
            u.Pomper(); retard.Pomper();
            Assert.AreEqual(PhaseDeDuel.Rompue, retard.Phase);
            StringAssert.Contains("déjà lancée", retard.Motif);
        }

        [Test]
        public void LaRegionJugeQuandTousOntResumeLeMois()
        {
            Table t = new Table(1);
            t.Hote.Lancer();
            t.Pomper();
            List<VerdictRegional> recus = new List<VerdictRegional>();
            t.Invites[0].Verdict += recus.Add;
            ResumeMensuel a = Ville(0, 100, 80f), b = Ville(1, 200, 40f);
            a.Solde[0] = 50f; b.Solde[0] = -50f;
            t.Hote.EnvoyerLeResume(a);
            t.Pomper();
            Assert.AreEqual(0, recus.Count, "il manque le résumé de l'invité");
            t.Invites[0].EnvoyerLeResume(b);
            t.Pomper();
            Assert.AreEqual(1, recus.Count);
            Assert.AreEqual(1, recus[0].Tour);
            Assert.AreEqual(50f, recus[0].PartDe(1).Achete[0], 0.01f);
            Assert.IsNotNull(t.Hote.DernierVerdict);
            Assert.AreEqual(200, t.Hote.Joueur(1).Resume.Score, "l'hôte voit le score de l'invité");
            Assert.AreEqual(100, t.Invites[0].Joueur(0).Resume.Score, "l'invité voit le score de l'hôte");
            Assert.AreEqual("Invité 1", t.Hote.Classement()[0].Nom);
        }

        [Test]
        public void UnRetardataireNeBloquePasLaRegion()
        {
            Table t = new Table(1);
            t.Hote.Lancer();
            t.Pomper();
            int verdicts = 0;
            t.Hote.Verdict += v => verdicts++;
            for (int mois = 1; mois <= 3; mois++)
            {
                ResumeMensuel r = Ville(0);
                r.Tour = mois;
                t.Hote.EnvoyerLeResume(r);
                t.Pomper();
            }
            Assert.Greater(verdicts, 0, "au-delà de deux mois d'écart, on juge sans attendre");
        }

        [Test]
        public void LaVitesseNeMonteQueSiTousLeDemandent()
        {
            Table t = new Table(2);
            t.Hote.Lancer();
            t.Pomper();
            t.Hote.Voter(true);
            t.Invites[0].Voter(true);
            t.Pomper();
            foreach (SessionDuel s in t.Tous()) Assert.AreEqual(1, s.Vitesse);
            t.Invites[1].Voter(true);
            t.Pomper();
            foreach (SessionDuel s in t.Tous()) Assert.AreEqual(2, s.Vitesse);
            t.Invites[0].Voter(false);
            t.Pomper();
            foreach (SessionDuel s in t.Tous()) Assert.AreEqual(1, s.Vitesse, "il suffit qu'un maire décoche");
        }

        [Test]
        public void ChacunNAQuUnePauseTactique()
        {
            Table t = new Table(1);
            t.Hote.Lancer();
            t.Pomper();
            List<string> pauses = new List<string>();
            foreach (SessionDuel s in t.Tous()) s.PauseTactique += (qui, secondes) => pauses.Add(qui.Nom + ":" + secondes);
            t.Invites[0].DemanderLaPause();
            t.Pomper();
            Assert.AreEqual(2, pauses.Count, "la pause vaut pour tout le salon");
            Assert.AreEqual("Invité 1:" + Equilibrage.SecondesDePauseTactique, pauses[0]);
            Assert.IsTrue(t.Hote.Joueur(1).JokerUtilise);
            Assert.IsTrue(t.Invites[0].Moi.JokerUtilise);
            t.Invites[0].DemanderLaPause();
            t.Pomper();
            Assert.AreEqual(2, pauses.Count, "le joker ne sert qu'une fois");
            t.Hote.DemanderLaPause();
            t.Pomper();
            Assert.AreEqual(4, pauses.Count, "l'hôte a le sien");
        }

        [Test]
        public void UnDepartNArretePasLesAutres()
        {
            Table t = new Table(2);
            t.Hote.Lancer();
            t.Pomper();
            t.Invites[1].Quitter();
            t.Pomper();
            Assert.IsFalse(t.Hote.Joueur(2).Present);
            Assert.IsFalse(t.Invites[0].Joueur(2).Present);
            Assert.AreEqual(2, t.Hote.NombreDePresents);
            t.Hote.EnvoyerLeResume(Ville(0));
            t.Invites[0].EnvoyerLeResume(Ville(1));
            t.Pomper();
            Assert.IsNotNull(t.Invites[0].DernierVerdict, "la région juge sans l'absent");

            t.Hote.Quitter();
            t.Pomper();
            Assert.AreEqual(PhaseDeDuel.Rompue, t.Invites[0].Phase);
            StringAssert.Contains("continue", t.Invites[0].Motif);
        }

        [Test]
        public void LaPartieSeTermineQuandTousOntRenduLeurScore()
        {
            Table t = new Table(1);
            t.Hote.Lancer();
            t.Pomper();
            ResumeMensuel a = Ville(0, 3000), b = Ville(1, 2500);
            a.Tour = b.Tour = 40; a.Termine = true;
            t.Hote.EnvoyerLeResume(a);
            t.Pomper();
            Assert.IsFalse(t.Hote.TousOntFini);
            b.Termine = true;
            t.Invites[0].EnvoyerLeResume(b);
            t.Pomper();
            foreach (SessionDuel s in t.Tous())
            {
                Assert.IsTrue(s.TousOntFini);
                Assert.AreEqual(PhaseDeDuel.Terminee, s.Phase);
                Assert.AreEqual("Hôte", s.Classement()[0].Nom);
                Assert.AreEqual(2500, s.Classement()[1].Resume.Score);
            }
        }

        [Test]
        public void LaConnexionDirectePorteUneSession()
        {
            TransportTcp hote = TransportTcp.Heberger(0);
            TransportTcp invite = null;
            try
            {
                invite = TransportTcp.Rejoindre("127.0.0.1", hote.Port);
                SessionDuel a = SessionDuel.Heberger(hote, "Hôte", ModeDeJeu.Sprint, 7);
                SessionDuel b = SessionDuel.Rejoindre(invite, "Invité");
                System.Func<System.Func<bool>, bool> attendre = condition =>
                {
                    for (int i = 0; i < 300 && !condition(); i++) { a.Pomper(); b.Pomper(); Thread.Sleep(10); }
                    return condition();
                };
                Assert.IsTrue(attendre(() => b.MonNumero == 1 && b.Joueurs.Count == 2), "l'invité est accueilli");
                a.Lancer();
                Assert.IsTrue(attendre(() => b.Phase == PhaseDeDuel.EnJeu && b.Graine == 7));
                a.EnvoyerLeResume(Ville(0, 10));
                b.EnvoyerLeResume(Ville(1, 20));
                Assert.IsTrue(attendre(() => b.DernierVerdict != null && a.DernierVerdict != null), "le verdict fait l'aller-retour");
                Assert.AreEqual(10, b.Joueur(0).Resume.Score);
                invite.Fermer();
                Assert.IsTrue(attendre(() => !a.Joueur(1).Present), "l'hôte voit le départ");
            }
            finally
            {
                if (invite != null) invite.Fermer();
                hote.Fermer();
            }
        }
    }
}
