// ============================================================================
// Auteur      : Can KESKIN
// Projet      : TP3 - Carte & Calendrier de Noël Auto & Sport Auto (.NET MAUI)
// Fichier     : MainPage.xaml.cs
// Description : Logique principale du calendrier de l'Avent :
//               1. Lecture du fichier calendrier.txt (prénom + 24 faits auto)
//               2. Utilisation stricte de la date réelle du système (DateTime.Today)
//               3. Verrouillage des jours suivants jusqu'à leur date réelle
//               4. Musique de fond + bruitage par case + clic interactif sur l'image
//               5. Effets de bokeh colorés et pluie de BMW (Série 3, Série 1, M4)
// ============================================================================

using System.Globalization;
using AdventCalendar_Can_KESKIN.Models;
using AdventCalendar_Can_KESKIN.Services;
using Microsoft.Maui.Controls.Shapes;

namespace AdventCalendar_Can_KESKIN;

/// <summary>
/// Page principale affichant la carte du jour, la grille des 24 cases et les animations de fond.
/// </summary>
public partial class MainPage : ContentPage
{
    // Prénom lu sur la 1re ligne du fichier calendrier.txt
    private string _prenom = "Can";

    // Liste contenant les 24 faits automobiles chargés depuis calendrier.txt
    private readonly List<Message> _messages = new List<Message>();

    // Service qui gère la musique de fond et les bruitages
    private readonly AudioService _audio = new AudioService();

    // Date et bruitage de la carte actuellement affichée
    private DateTime _dateAffichee = DateTime.Today;
    private string _sonActuel = "son_moteur.wav";

    // Timers pour le compte à rebours (1 seconde) et les animations d'arrière-plan (40 ms)
    private IDispatcherTimer? _timerCompteARebours;
    private IDispatcherTimer? _timerAnimationsFond;

    // Liste des 24 boutons de la grille
    private readonly List<Button> _boutonsJours = new List<Button>();

    // Générateur aléatoire pour les positions et vitesses du bokeh et des voitures
    private readonly Random _random = new Random();

    // --- Données simples pour animer les cercles de bokeh ---
    private readonly List<Ellipse> _cerclesBokeh = new List<Ellipse>();
    private readonly List<double> _bokehX = new List<double>();
    private readonly List<double> _bokehY = new List<double>();
    private readonly List<double> _bokehVitesseY = new List<double>();
    private readonly List<double> _bokehPhase = new List<double>();

    // --- Données simples pour animer les BMW qui tombent du ciel ---
    private readonly List<Image> _voituresFond = new List<Image>();
    private readonly List<double> _voitureX = new List<double>();
    private readonly List<double> _voitureY = new List<double>();
    private readonly List<double> _voitureVitesse = new List<double>();
    private readonly List<double> _voitureLargeur = new List<double>();
    private bool _pluieActive = true;
    private double _tempsAnimation = 0;

    /// <summary>
    /// Constructeur de la page principale.
    /// </summary>
    public MainPage()
    {
        InitializeComponent();

        // Construction des 24 cases, du bokeh et des voitures qui tombent
        CreerGrilleCalendrier();
        CreerEffetsBokeh();
        CreerPluieVoitures();

        // Lancement des timers (compte à rebours + animations d'arrière-plan)
        DemarrerTimerCompteARebours();
        DemarrerTimerAnimationsFond();

        // Chargement des données et démarrage de la musique
        _ = InitialiserCalendrierAsync();
    }

    /// <summary>
    /// Charge le fichier calendrier.txt, lance la musique de fond et affiche la carte du jour.
    /// </summary>
    private async Task InitialiserCalendrierAsync()
    {
        await ChargerCalendrierAsync();
        await _audio.DemarrerMusiqueFondAsync();
        AfficherCarte(DateTime.Today, jouerSon: true);
    }

    /// <summary>
    /// Lit Resources/Raw/calendrier.txt (prénom sur la 1re ligne + 24 lignes jour;image;son;texte).
    /// </summary>
    private async Task ChargerCalendrierAsync()
    {
        try
        {
            using Stream flux = await FileSystem.OpenAppPackageFileAsync("calendrier.txt");
            using StreamReader lecteur = new StreamReader(flux);

            string contenu = await lecteur.ReadToEndAsync();
            string[] lignes = contenu.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);

            if (lignes.Length > 0)
            {
                _prenom = lignes[0].Trim();
            }

            _messages.Clear();

            for (int i = 1; i < lignes.Length; i++)
            {
                string[] morceaux = lignes[i].Split(';');

                if (morceaux.Length >= 4 && int.TryParse(morceaux[0].Trim(), out int jour))
                {
                    string nomImage = morceaux[1].Trim();
                    string nomSon = morceaux[2].Trim();
                    string texte = morceaux[3].Trim();

                    _messages.Add(new Message(jour, nomImage, nomSon, texte));
                }
            }
        }
        catch (Exception ex)
        {
            LblMessage.Text = "Impossible de lire le fichier calendrier.txt : " + ex.Message;
        }
    }

    /// <summary>
    /// Crée 14 cercles de bokeh lumineux et colorés dans le calque d'arrière-plan.
    /// </summary>
    private void CreerEffetsBokeh()
    {
        string[] couleursBokeh =
        {
            "#FACC15", // Doré
            "#38BDF8", // Bleu clair BMW
            "#FB7185", // Rose / Rouge Noël
            "#34D399", // Vert émeraude
            "#C084FC", // Violet lumineux
            "#FFFFFF"  // Blanc neige
        };

        for (int i = 0; i < 14; i++)
        {
            double taille = _random.Next(65, 165);
            double x = _random.Next(0, 1200);
            double y = _random.Next(0, 900);

            Ellipse cercle = new Ellipse
            {
                WidthRequest = taille,
                HeightRequest = taille,
                Fill = new SolidColorBrush(Color.FromArgb(couleursBokeh[i % couleursBokeh.Length])),
                Opacity = 0.18
            };

            AbsoluteLayout.SetLayoutBounds(cercle, new Rect(x, y, taille, taille));
            CalqueBokeh.Children.Add(cercle);

            _cerclesBokeh.Add(cercle);
            _bokehX.Add(x);
            _bokehY.Add(y);
            _bokehVitesseY.Add(0.25 + _random.NextDouble() * 0.45);
            _bokehPhase.Add(_random.NextDouble() * Math.PI * 2);
        }
    }

    /// <summary>
    /// Crée les voitures (BMW Série 3, Série 1, M4...) qui tombent doucement du ciel en arrière-plan.
    /// </summary>
    private void CreerPluieVoitures()
    {
        string[] modelesVoitures =
        {
            "bmw_serie3.png",
            "bmw_serie1.png",
            "bmw_m4.png",
            "bmw_serie3.png",
            "bmw_serie1.png",
            "f1.png",
            "rallye.png"
        };

        for (int i = 0; i < 10; i++)
        {
            double largeur = _random.Next(68, 105);
            double hauteur = largeur * 0.58;
            double x = _random.Next(20, 1200);
            double y = _random.Next(-600, 700);

            Image voiture = new Image
            {
                Source = modelesVoitures[i % modelesVoitures.Length],
                Aspect = Aspect.AspectFit,
                Opacity = 0.48,
                Rotation = _random.Next(-14, 15)
            };

            AbsoluteLayout.SetLayoutBounds(voiture, new Rect(x, y, largeur, hauteur));
            CalqueVoitures.Children.Add(voiture);

            _voituresFond.Add(voiture);
            _voitureX.Add(x);
            _voitureY.Add(y);
            _voitureVitesse.Add(1.4 + _random.NextDouble() * 1.8);
            _voitureLargeur.Add(largeur);
        }
    }

    /// <summary>
    /// Démarre le timer d'animation (toutes les 40 ms) pour déplacer les voitures et faire briller le bokeh.
    /// </summary>
    private void DemarrerTimerAnimationsFond()
    {
        _timerAnimationsFond = Dispatcher.CreateTimer();
        _timerAnimationsFond.Interval = TimeSpan.FromMilliseconds(40);
        _timerAnimationsFond.Tick += (sender, e) => AnimerArrierePlan();
        _timerAnimationsFond.Start();
    }

    /// <summary>
    /// Met à jour à chaque image la position des BMW qui tombent et la lueur des cercles de bokeh.
    /// </summary>
    private void AnimerArrierePlan()
    {
        double largeurEcran = Width > 0 ? Width : 1100;
        double hauteurEcran = Height > 0 ? Height : 850;
        _tempsAnimation += 0.05;

        // 1. Animation douce des cercles de bokeh
        for (int i = 0; i < _cerclesBokeh.Count; i++)
        {
            _bokehY[i] -= _bokehVitesseY[i];
            if (_bokehY[i] < -170)
            {
                _bokehY[i] = hauteurEcran + 40;
                _bokehX[i] = _random.Next(0, (int)Math.Max(300, largeurEcran));
            }

            Ellipse cercle = _cerclesBokeh[i];
            cercle.Opacity = 0.12 + 0.14 * (0.5 + 0.5 * Math.Sin(_tempsAnimation + _bokehPhase[i]));
            AbsoluteLayout.SetLayoutBounds(cercle, new Rect(_bokehX[i], _bokehY[i], cercle.WidthRequest, cercle.HeightRequest));
        }

        // 2. Animation des BMW qui tombent du ciel
        if (!_pluieActive)
        {
            return;
        }

        for (int i = 0; i < _voituresFond.Count; i++)
        {
            _voitureY[i] += _voitureVitesse[i];

            // Léger balancement horizontal pendant la descente
            double decalageX = Math.Sin(_tempsAnimation + i) * 0.5;
            _voitureX[i] += decalageX;

            if (_voitureY[i] > hauteurEcran + 80)
            {
                _voitureY[i] = -90;
                _voitureX[i] = _random.Next(10, (int)Math.Max(300, largeurEcran - 90));
                _voituresFond[i].Rotation = _random.Next(-14, 15);
            }

            double w = _voitureLargeur[i];
            double h = w * 0.58;
            AbsoluteLayout.SetLayoutBounds(_voituresFond[i], new Rect(_voitureX[i], _voitureY[i], w, h));
        }
    }

    /// <summary>
    /// Crée dynamiquement les 24 cases (1 à 24) dans GrilleJours (6 colonnes x 4 lignes).
    /// </summary>
    private void CreerGrilleCalendrier()
    {
        GrilleJours.Children.Clear();
        _boutonsJours.Clear();

        for (int jour = 1; jour <= 24; jour++)
        {
            int ligne = (jour - 1) / 6;
            int colonne = (jour - 1) % 6;

            Button boutonJour = new Button
            {
                Text = jour.ToString(),
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 12,
                HeightRequest = 48,
                Padding = new Thickness(4),
                CommandParameter = jour
            };

            boutonJour.Clicked += OnCaseJourClicked;

            GrilleJours.Add(boutonJour, colonne, ligne);
            _boutonsJours.Add(boutonJour);
        }
    }

    /// <summary>
    /// Démarre un timer qui actualise le compte à rebours chaque seconde.
    /// </summary>
    private void DemarrerTimerCompteARebours()
    {
        _timerCompteARebours = Dispatcher.CreateTimer();
        _timerCompteARebours.Interval = TimeSpan.FromSeconds(1);
        _timerCompteARebours.Tick += (sender, e) => MettreAJourCompteARebours();
        _timerCompteARebours.Start();
    }

    /// <summary>
    /// Retourne le dernier jour accessible selon la date réelle du système.
    /// </summary>
    private int ObtenirJourMaxDebloque()
    {
        DateTime aujourdHui = DateTime.Today;

        if (aujourdHui.Month < 12)
        {
            return 0;
        }

        if (aujourdHui.Day >= 24)
        {
            return 24;
        }

        return aujourdHui.Day;
    }

    /// <summary>
    /// Clic sur une case de la grille : les jours futurs restent strictement inaccessibles.
    /// </summary>
    private void OnCaseJourClicked(object? sender, EventArgs e)
    {
        if (sender is Button bouton && bouton.CommandParameter is int jourClique)
        {
            if (jourClique > ObtenirJourMaxDebloque())
            {
                _ = _audio.JouerBruitageAsync("son_verrouille.wav");
                return;
            }

            DateTime dateCase = new DateTime(DateTime.Today.Year, 12, jourClique);
            AfficherCarte(dateCase, jouerSon: true);
        }
    }

    /// <summary>
    /// Interaction directe quand on clique/touche l'illustration de la carte :
    /// fait rebondir l'image et rejoue le bruitage du jour.
    /// </summary>
    private async void OnImageCarteTapped(object? sender, TappedEventArgs e)
    {
        _ = _audio.JouerBruitageAsync(_sonActuel);

        await CadreImage.ScaleToAsync(1.08, 110, Easing.CubicOut);
        await CadreImage.ScaleToAsync(1.0, 150, Easing.BounceOut);
    }

    /// <summary>
    /// Active ou coupe la pluie de voitures BMW en arrière-plan.
    /// </summary>
    private void OnPluieClicked(object? sender, EventArgs e)
    {
        _pluieActive = !_pluieActive;
        CalqueVoitures.IsVisible = _pluieActive;
        BtnPluie.Text = _pluieActive ? "🚗 BMW : ON" : "🚗 BMW : OFF";
        BtnPluie.BackgroundColor = Color.FromArgb(_pluieActive ? "#0066B1" : "#3D0B10");
    }

    /// <summary>
    /// Active ou coupe la musique de fond et les bruitages.
    /// </summary>
    private void OnSonClicked(object? sender, EventArgs e)
    {
        bool actif = _audio.BasculerSon();
        BtnSon.Text = actif ? "🔊 Son : ON" : "🔇 Son : OFF";
        BtnSon.BackgroundColor = Color.FromArgb(actif ? "#10B981" : "#3D0B10");
        BtnSon.TextColor = Color.FromArgb(actif ? "#06281E" : "#FFFDF7");
    }

    /// <summary>
    /// Met à jour l'affichage de la carte de Noël pour la date donnée.
    /// </summary>
    private void AfficherCarte(DateTime date, bool jouerSon)
    {
        _dateAffichee = date.Date;
        string sonAJouer = "";

        LblPrenom.Text = $"Bonjour {_prenom} !";

        CultureInfo cultureFr = new CultureInfo("fr-FR");
        string dateFormatee = _dateAffichee.ToString("dddd d MMMM yyyy", cultureFr);
        LblDate.Text = char.ToUpper(dateFormatee[0]) + dateFormatee.Substring(1);

        if (_dateAffichee.Month < 12)
        {
            LblBadgeJour.Text = "Patience...";
            ImgJour.Source = "flocon.png";
            LblMessage.Text = "« Patience... La ligne de départ du calendrier s'ouvre le 1er décembre ! »";
            sonAJouer = "son_verrouille.wav";
        }
        else if (_dateAffichee.Month == 12 && _dateAffichee.Day == 25)
        {
            LblBadgeJour.Text = "🎄 25 Décembre 🏁";
            ImgJour.Source = "pere_noel.png";
            LblMessage.Text = $"« Joyeux Noël {_prenom} ! Le drapeau à damier est abaissé, profite bien des fêtes ! »";
            sonAJouer = "son_victoire.wav";
        }
        else if (_dateAffichee.Month == 12 && _dateAffichee.Day > 25)
        {
            LblBadgeJour.Text = "Fin de saison";
            ImgJour.Source = "drapeau.png";
            LblMessage.Text = "« La saison de Noël est terminée ! Rendez-vous au prochain départ en décembre. »";
            sonAJouer = "son_klaxon.wav";
        }
        else
        {
            if (_dateAffichee.Day > ObtenirJourMaxDebloque())
            {
                return;
            }

            LblBadgeJour.Text = $"🏁 Case n°{_dateAffichee.Day} / 24";

            Message? faitDuJour = null;
            foreach (Message msg in _messages)
            {
                if (msg.Jour == _dateAffichee.Day)
                {
                    faitDuJour = msg;
                    break;
                }
            }

            if (faitDuJour != null)
            {
                ImgJour.Source = faitDuJour.Image;
                LblMessage.Text = $"« {faitDuJour.Texte} »";
                sonAJouer = faitDuJour.Son;
            }
            else
            {
                ImgJour.Source = "f1.png";
                LblMessage.Text = "« Aucun fait trouvé pour ce jour dans calendrier.txt. »";
            }
        }

        if (!string.IsNullOrEmpty(sonAJouer))
        {
            _sonActuel = sonAJouer;
        }

        MettreAJourCompteARebours();
        MettreAJourGrille();

        if (jouerSon && !string.IsNullOrEmpty(sonAJouer))
        {
            _ = _audio.JouerBruitageAsync(sonAJouer);
        }

        _ = AnimerCarteAsync();
    }

    /// <summary>
    /// Met à jour le compte à rebours jusqu'au 25 décembre (jours, heures, minutes, secondes).
    /// </summary>
    private void MettreAJourCompteARebours()
    {
        DateTime aujourdHui = DateTime.Today;
        DateTime noel = new DateTime(aujourdHui.Year, 12, 25);

        if (aujourdHui.Month == 12 && aujourdHui.Day == 25)
        {
            LblCompteARebours.Text = "🎅 Joyeux Noël ! C'est le jour J ! 🏁";
            LblTimerSecondes.Text = "Profite bien des fêtes !";
            return;
        }

        if (aujourdHui > noel)
        {
            DateTime prochainNoel = new DateTime(aujourdHui.Year + 1, 12, 25);
            TimeSpan resteProchain = prochainNoel - aujourdHui;
            LblCompteARebours.Text = $"⏳ Plus que {resteProchain.Days} jours avant le prochain Noël !";
            LblTimerSecondes.Text = "Rendez-vous en décembre prochain";
            return;
        }

        TimeSpan resteExact = noel - DateTime.Now;
        int jours = Math.Max(0, resteExact.Days);
        string motJour = jours <= 1 ? "jour" : "jours";

        LblCompteARebours.Text = $"⏳ Plus que {jours} {motJour} avant Noël !";
        LblTimerSecondes.Text = $"Chrono en direct : {jours}j {resteExact.Hours:D2}h {resteExact.Minutes:D2}m {resteExact.Seconds:D2}s";
    }

    /// <summary>
    /// Met à jour les couleurs et l'état (débloqué / verrouillé) des 24 cases.
    /// </summary>
    private void MettreAJourGrille()
    {
        int maxJourDebloque = ObtenirJourMaxDebloque();
        int jourActif = (_dateAffichee.Month == 12 && _dateAffichee.Day <= 24) ? _dateAffichee.Day : 0;

        // Couleurs festives / Motorsport pour les cases déjà ouvertes
        string[] couleursOuvertes = { "#10B981", "#0284C7", "#E11D48" };

        for (int i = 0; i < _boutonsJours.Count; i++)
        {
            int jour = i + 1;
            Button bouton = _boutonsJours[i];

            if (jour <= maxJourDebloque)
            {
                bouton.IsEnabled = true;
                bouton.Text = jour.ToString();

                if (jour == jourActif)
                {
                    bouton.BackgroundColor = Color.FromArgb("#FACC15");
                    bouton.TextColor = Color.FromArgb("#1F2937");
                }
                else
                {
                    bouton.BackgroundColor = Color.FromArgb(couleursOuvertes[i % couleursOuvertes.Length]);
                    bouton.TextColor = Color.FromArgb("#FFFDF7");
                }
            }
            else
            {
                bouton.IsEnabled = false;
                bouton.Text = $"🔒 {jour}";
                bouton.BackgroundColor = Color.FromArgb("#3D0B10");
                bouton.TextColor = Color.FromArgb("#A9898D");
            }
        }
    }

    /// <summary>
    /// Petite animation d'échelle lors du changement de carte.
    /// </summary>
    private async Task AnimerCarteAsync()
    {
        CarteNoel.Scale = 0.97;
        await CarteNoel.ScaleToAsync(1.0, 180, Easing.CubicOut);
    }
}
