using System.Runtime.CompilerServices;

// La simulation est un assemblage à part pour pouvoir être testée sans lancer le jeu.
// Les scripts Unity et les tests gardent accès aux types internes.
[assembly: InternalsVisibleTo("Assembly-CSharp")]
[assembly: InternalsVisibleTo("Assembly-CSharp-Editor")]
[assembly: InternalsVisibleTo("CityShowdown.Tests")]
