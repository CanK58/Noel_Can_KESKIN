// ============================================================================
// Auteur      : Can KESKIN
// Projet      : TP3 - Carte & Calendrier de Noël Auto & Sport Auto (.NET MAUI)
// Fichier     : MainPage.xaml.cs
// Description : Logique principale du calendrier en pile de cartes 3D :
//               1. Lecture de calendrier.txt (prénom + 24 faits auto)
//               2. Verrouillage strict des jours suivants selon DateTime.Today
//               3. Effet 3D de pile de cartes (swipe gauche/droite, boutons ◀ / ▶)
//               4. Musique de fond, bruitages par case, mode Turbo et clic photo
//               5. Bokeh néon, scanner laser, télémétrie et pluie de vraies BMW
// ============================================================================

using System.Globalization;
using AdventCalendar_Can_KESKIN.Models;
using AdventCalendar_Can_KESKIN.Services;
using Microsoft.Maui.Controls.Shapes;

namespace AdventCalendar_Can_KESKIN;

/// <summary>
/// Page principale affichant le paquet de cartes 3D empilées et le HUD futuriste.
/// </summary>
public partial class MainPage : ContentPage
{
    // Prénom lu sur la 1re ligne du fichier calendrier.txt
    private string _prenom = "Can";

    // Liste contenant les 24 faits automobiles chargés depuis calendrier.txt
    private readonly List<Message> _messages = new List<Message>();

    // Service audio (musique de fond en boucle + bruitages)
    private readonly AudioService _audio = new AudioService();

    // Date et bruitage de la carte actuellement affichée
    private DateTime _dateAffichee = DateTime.Today;
    private string _sonActuel = "son_moteur.wav";

    // Timers pour le compte à rebours (1 s) et les animations HUD (40 ms)
    private IDispatcherTimer? _timerCompteARebours;
    private IDispatcherTimer? _timerAnimationsFond;

    // Boutons des 24 cartes et ampoules de la guirlande
    private readonly List<Button> _boutonsJours = new List<Button>();
    private readonly List<Ellipse> _ampoulesGuirlande = new List<Ellipse>();

    // Générateur aléatoire pour les animations
    private readonly Random _random = new Random();

    // --- Données simples pour animer les cercles de bokeh néon ---
    private readonly List<Ellipse> _cerclesBokeh = new List<Ellipse>();
    private readonly List<double> _bokehX = new List<double>();
    private readonly List<double> _bokehY = new List<double>();
    private readonly List<double> _bokehVitesseY = new List<double>();
    private readonly List<double> _bokehPhase = new List<double>();

    // --- Données simples pour animer les vignettes de vraies BMW qui tombent ---
    private readonly List<Border> _voituresFond = new List<Border>();
    private readonly List<double> _voitureX = new List<double>();
    private readonly List<double> _voitureY = new List<double>();
    private readonly List<double> _voitureVitesse = new List<double>();
    private readonly List<double> _voitureLargeur = new List<double>();

    // États des animations et thèmes
    private bool _pluieActive = true;
    private bool _animationCarteEnCours = false;
    private double _multiplicateurVitesse = 1.0;
    private double _tempsAnimation = 0;
    private int _indexTheme = 0;

    // Thèmes HUD disponibles : (Nom, Couleur principale)
    private readonly (string Nom, string Couleur)[] _themesHud =
    {
        ("CYAN", "#00F0FF"),
        ("RACING", "#FF2A5F"),
        ("ÉMERAUDE", "#00FF9D"),
        ("OR", "#FFD166")
    };

    /// <summary>
    /// Constructeur de la page principale.
    /// </summary>
    public MainPage()
    {
        InitializeComponent();

        CreerGuirlandeNoel();
        CreerGrilleCalendrier();
        CreerEffetsBokeh();
        CreerPluieVoitures();

        DemarrerTimerCompteARebours();
        DemarrerTimerAnimationsFond();

        _ = InitialiserCalendrierAsync();
    }

    /// <summary>
    /// Charge calendrier.txt, démarre la musique de fond et affiche la carte du jour.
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
    /// Crée 10 ampoules néon clignotantes en haut de la carte active.
    /// </summary>
    private void CreerGuirlandeNoel()
    {
        string[] couleurs = { "#00F0FF", "#FF2A5F", "#FFD166", "#00FF9D", "#A855F7" };

        GuirlandeNoel.Children.Clear();
        _ampoulesGuirlande.Clear();

        for (int i = 0; i < 10; i++)
        {
            Ellipse ampoule = new Ellipse
            {
                WidthRequest = 9,
                HeightRequest = 9,
                Fill = new SolidColorBrush(Color.FromArgb(couleurs[i % couleurs.Length])),
                Opacity = 0.9
            };

            GuirlandeNoel.Children.Add(ampoule);
            _ampoulesGuirlande.Add(ampoule);
        }
    }

    /// <summary>
    /// Crée 16 cercles de bokeh néon translucides en arrière-plan.
    /// </summary>
    private void CreerEffetsBokeh()
    {
        string[] couleursBokeh =
        {
            "#00F0FF",
            "#FF2A5F",
            "#FFD166",
            "#00FF9D",
            "#A855F7",
            "#FFFFFF"
        };

        for (int i = 0; i < 16; i++)
        {
            double taille = _random.Next(55, 175);
            double x = _random.Next(0, 1200);
            double y = _random.Next(0, 900);

            Ellipse cercle = new Ellipse
            {
                WidthRequest = taille,
                HeightRequest = taille,
                Fill = new SolidColorBrush(Color.FromArgb(couleursBokeh[i % couleursBokeh.Length])),
                Opacity = 0.16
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
    /// Crée des vignettes de vraies voitures (BMW Série 3, Série 1, M4, F1, Rallye)
    /// qui tombent du ciel en arrière-plan.
    /// </summary>
    private void CreerPluieVoitures()
    {
        string[] photosVoitures =
        {
            "bmw_serie3.png",
            "bmw_serie1.png",
            "bmw_m4.png",
            "f1.png",
            "rallye.png",
            "mans.png"
        };

        for (int i = 0; i < 10; i++)
        {
            double largeur = _random.Next(76, 112);
            double hauteur = largeur * 0.65;
            double x = _random.Next(20, 1200);
            double y = _random.Next(-600, 700);

            Border vignette = new Border
            {
                Stroke = new SolidColorBrush(Color.FromArgb(i % 2 == 0 ? "#00F0FF" : "#FF2A5F")),
                StrokeThickness = 1.5,
                StrokeShape = new RoundRectangle { CornerRadius = 10 },
                Padding = 0,
                Opacity = 0.42,
                Rotation = _random.Next(-14, 15),
                Content = new Image
                {
                    Source = photosVoitures[i % photosVoitures.Length],
                    Aspect = Aspect.AspectFill
                }
            };

            AbsoluteLayout.SetLayoutBounds(vignette, new Rect(x, y, largeur, hauteur));
            CalqueVoitures.Children.Add(vignette);

            _voituresFond.Add(vignette);
            _voitureX.Add(x);
            _voitureY.Add(y);
            _voitureVitesse.Add(1.5 + _random.NextDouble() * 1.8);
            _voitureLargeur.Add(largeur);
        }
    }

    /// <summary>
    /// Démarre le timer principal d'animation (toutes les 40 ms).
    /// </summary>
    private void DemarrerTimerAnimationsFond()
    {
        _timerAnimationsFond = Dispatcher.CreateTimer();
        _timerAnimationsFond.Interval = TimeSpan.FromMilliseconds(40);
        _timerAnimationsFond.Tick += (sender, e) => AnimerArrierePlan();
        _timerAnimationsFond.Start();
    }

    /// <summary>
    /// Met à jour les animations : guirlande, bokeh, scanner laser, télémétrie et pluie de BMW.
    /// </summary>
    private void AnimerArrierePlan()
    {
        double largeurEcran = Width > 0 ? Width : 1100;
        double hauteurEcran = Height > 0 ? Height : 850;
        _tempsAnimation += 0.05;

        // 1. Clignotement de la guirlande néon
        for (int i = 0; i < _ampoulesGuirlande.Count; i++)
        {
            double onde = Math.Sin(_tempsAnimation * 2.6 + i * 0.9);
            _ampoulesGuirlande[i].Opacity = onde > 0 ? 1.0 : 0.25;
        }

        // 2. Balayage du scanner laser sur la photo (de 0 à 180 px)
        double positionScanner = (0.5 + 0.5 * Math.Sin(_tempsAnimation * 1.4)) * 180;
        LigneScanner.TranslationY = positionScanner;

        // 3. Télémétrie dynamique
        int baseRpm = _multiplicateurVitesse > 1.5 ? 14200 : 8100;
        int rpm = baseRpm + (int)(Math.Sin(_tempsAnimation * 3.0) * 320);
        int vitesse = (_multiplicateurVitesse > 1.5 ? 342 : 268) + (int)(Math.Cos(_tempsAnimation * 2.0) * 8);
        int tempPneus = 96 + (int)(Math.Sin(_tempsAnimation * 0.7) * 3);

        LblTelemetryRpm.Text = $"{rpm:N0} RPM";
        LblTelemetryVitesse.Text = $"{vitesse} KM/H";
        LblTelemetryPneus.Text = $"{tempPneus} °C";

        // 4. Flottement des cercles de bokeh
        for (int i = 0; i < _cerclesBokeh.Count; i++)
        {
            _bokehY[i] -= _bokehVitesseY[i];
            if (_bokehY[i] < -180)
            {
                _bokehY[i] = hauteurEcran + 40;
                _bokehX[i] = _random.Next(0, (int)Math.Max(300, largeurEcran));
            }

            Ellipse cercle = _cerclesBokeh[i];
            cercle.Opacity = 0.10 + 0.16 * (0.5 + 0.5 * Math.Sin(_tempsAnimation + _bokehPhase[i]));
            AbsoluteLayout.SetLayoutBounds(cercle, new Rect(_bokehX[i], _bokehY[i], cercle.WidthRequest, cercle.HeightRequest));
        }

        // 5. Descente des vraies photos de BMW et voitures de course
        if (!_pluieActive)
        {
            return;
        }

        for (int i = 0; i < _voituresFond.Count; i++)
        {
            _voitureY[i] += _voitureVitesse[i] * _multiplicateurVitesse;
            _voitureX[i] += Math.Sin(_tempsAnimation + i) * 0.5;

            if (_voitureY[i] > hauteurEcran + 80)
            {
                _voitureY[i] = -90;
                _voitureX[i] = _random.Next(10, (int)Math.Max(300, largeurEcran - 100));
                _voituresFond[i].Rotation = _random.Next(-14, 15);
            }

            double w = _voitureLargeur[i];
            double h = w * 0.65;
            AbsoluteLayout.SetLayoutBounds(_voituresFond[i], new Rect(_voitureX[i], _voitureY[i], w, h));
        }
    }

    /// <summary>
    /// Crée le sélecteur compact des 24 cartes en bas (8 colonnes x 3 lignes).
    /// </summary>
    private void CreerGrilleCalendrier()
    {
        GrilleJours.Children.Clear();
        _boutonsJours.Clear();

        for (int jour = 1; jour <= 24; jour++)
        {
            int ligne = (jour - 1) / 8;
            int colonne = (jour - 1) % 8;

            Button boutonJour = new Button
            {
                Text = jour.ToString(),
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                CornerRadius = 10,
                HeightRequest = 38,
                Padding = new Thickness(2),
                CommandParameter = jour
            };

            boutonJour.Clicked += OnCaseJourClicked;

            GrilleJours.Add(boutonJour, colonne, ligne);
            _boutonsJours.Add(boutonJour);
        }
    }

    /// <summary>
    /// Démarre le timer du compte à rebours (1 seconde).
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
            return 0;

        if (aujourdHui.Day >= 24)
            return 24;

        return aujourdHui.Day;
    }

    /// <summary>
    /// Anime la pile de cartes en 3D lors du passage à une autre carte :
    /// la carte du dessus glisse et pivote hors de la pile pendant que la carte suivante avance.
    /// </summary>
    /// <param name="nouvelleDate">La date de la nouvelle carte à afficher.</param>
    /// <param name="direction">+1 pour avancer (vers la gauche), -1 pour reculer (vers la droite).</param>
    private async Task ChangerCarteAvecEffet3DAsync(DateTime nouvelleDate, int direction)
    {
        if (_animationCarteEnCours)
        {
            return;
        }

        _animationCarteEnCours = true;

        // 1. La carte du premier plan s'envole sur le côté avec rotation 3D
        //    pendant que CarteFond1 avance pour prendre sa place
        await Task.WhenAll(
            CartePrincipale.TranslateToAsync(direction * -220, -14, 150, Easing.CubicIn),
            CartePrincipale.RotateToAsync(direction * -10, 150, Easing.CubicIn),
            CartePrincipale.FadeToAsync(0.1, 150),
            CarteFond1.ScaleToAsync(1.0, 150, Easing.CubicOut),
            CarteFond1.TranslateToAsync(0, 0, 150, Easing.CubicOut),
            CarteFond1.RotateToAsync(0, 150, Easing.CubicOut)
        );

        // 2. Mise à jour du contenu avec la nouvelle carte
        AfficherCarte(nouvelleDate, jouerSon: true);

        // 3. On replace instantanément la pile d'arrière-plan puis on fait apparaître la carte active
        CarteFond1.Scale = 0.96;
        CarteFond1.TranslationX = 12;
        CarteFond1.TranslationY = 8;
        CarteFond1.Rotation = 2;

        CartePrincipale.TranslationX = direction * 60;
        CartePrincipale.TranslationY = 0;
        CartePrincipale.Rotation = direction * 3;
        CartePrincipale.Scale = 0.95;
        CartePrincipale.Opacity = 0.4;

        await Task.WhenAll(
            CartePrincipale.TranslateToAsync(0, 0, 180, Easing.CubicOut),
            CartePrincipale.RotateToAsync(0, 180, Easing.CubicOut),
            CartePrincipale.ScaleToAsync(1.0, 180, Easing.CubicOut),
            CartePrincipale.FadeToAsync(1.0, 180)
        );

        _animationCarteEnCours = false;
    }

    /// <summary>
    /// Petite secousse 3D quand l'utilisateur essaie d'accéder à une carte future verrouillée.
    /// </summary>
    private async Task SecouerCarteVerrouilleeAsync(int jourCible)
    {
        _ = _audio.JouerBruitageAsync("son_verrouille.wav");
        LblInfoGrille.Text = $"🔒 Carte {jourCible} verrouillée jusqu'au {jourCible} décembre";

        await CartePrincipale.RotateToAsync(-2.5, 50);
        await CartePrincipale.RotateToAsync(2.5, 50);
        await CartePrincipale.RotateToAsync(0, 50);
    }

    /// <summary>
    /// Geste Swipe vers la gauche sur la carte : passe à la carte suivante si débloquée.
    /// </summary>
    private async void OnCarteSwipedLeft(object? sender, SwipedEventArgs e)
    {
        int maxDebloque = ObtenirJourMaxDebloque();
        if (_dateAffichee.Month == 12 && _dateAffichee.Day < maxDebloque)
        {
            await ChangerCarteAvecEffet3DAsync(new DateTime(DateTime.Today.Year, 12, _dateAffichee.Day + 1), direction: 1);
        }
        else if (_dateAffichee.Month == 12 && _dateAffichee.Day < 24)
        {
            await SecouerCarteVerrouilleeAsync(_dateAffichee.Day + 1);
        }
    }

    /// <summary>
    /// Geste Swipe vers la droite sur la carte : revient à la carte précédente.
    /// </summary>
    private async void OnCarteSwipedRight(object? sender, SwipedEventArgs e)
    {
        if (_dateAffichee.Month == 12 && _dateAffichee.Day > 1)
        {
            int jourPrecedent = Math.Min(_dateAffichee.Day - 1, ObtenirJourMaxDebloque());
            if (jourPrecedent >= 1)
            {
                await ChangerCarteAvecEffet3DAsync(new DateTime(DateTime.Today.Year, 12, jourPrecedent), direction: -1);
            }
        }
    }

    /// <summary>
    /// Clic sur une case du sélecteur en bas : bascule vers cette carte avec l'effet 3D.
    /// </summary>
    private async void OnCaseJourClicked(object? sender, EventArgs e)
    {
        if (sender is Button bouton && bouton.CommandParameter is int jourClique)
        {
            if (jourClique > ObtenirJourMaxDebloque())
            {
                _ = _audio.JouerBruitageAsync("son_verrouille.wav");
                LblInfoGrille.Text = $"🔒 Patience ! La carte {jourClique} s'ouvrira le {jourClique} décembre";

                await bouton.TranslateToAsync(-5, 0, 45);
                await bouton.TranslateToAsync(5, 0, 45);
                await bouton.TranslateToAsync(0, 0, 45);
                return;
            }

            LblInfoGrille.Text = "Jours suivants verrouillés 🔒";
            int direction = jourClique >= _dateAffichee.Day ? 1 : -1;
            await ChangerCarteAvecEffet3DAsync(new DateTime(DateTime.Today.Year, 12, jourClique), direction);
        }
    }

    /// <summary>
    /// Bouton ◀ : affiche la carte débloquée précédente avec effet 3D.
    /// </summary>
    private async void OnJourPrecedentClicked(object? sender, EventArgs e)
    {
        if (_dateAffichee.Month == 12 && _dateAffichee.Day > 1)
        {
            int jourPrecedent = Math.Min(_dateAffichee.Day - 1, ObtenirJourMaxDebloque());
            if (jourPrecedent >= 1)
            {
                await ChangerCarteAvecEffet3DAsync(new DateTime(DateTime.Today.Year, 12, jourPrecedent), direction: -1);
            }
        }
    }

    /// <summary>
    /// Bouton ▶ : affiche la carte débloquée suivante avec effet 3D.
    /// </summary>
    private async void OnJourSuivantClicked(object? sender, EventArgs e)
    {
        int maxDebloque = ObtenirJourMaxDebloque();
        if (_dateAffichee.Month == 12 && _dateAffichee.Day < maxDebloque)
        {
            await ChangerCarteAvecEffet3DAsync(new DateTime(DateTime.Today.Year, 12, _dateAffichee.Day + 1), direction: 1);
        }
    }

    /// <summary>
    /// Change le thème néon de toute la pile de cartes et du HUD.
    /// </summary>
    private void OnThemeClicked(object? sender, EventArgs e)
    {
        _indexTheme = (_indexTheme + 1) % _themesHud.Length;
        (string nom, string hex) = _themesHud[_indexTheme];
        Color couleur = Color.FromArgb(hex);
        SolidColorBrush brosse = new SolidColorBrush(couleur);

        BtnTheme.Text = $"🎨 HUD : {nom}";
        BtnTheme.TextColor = couleur;
        BtnTheme.BorderColor = couleur;

        BarreEntete.Stroke = brosse;
        CartePrincipale.Stroke = brosse;
        CarteFond1.Stroke = brosse;
        CarteFond2.Stroke = brosse;
        CarteFond3.Stroke = brosse;
        CadreImage.Stroke = brosse;
        BadgeJourBorder.Stroke = brosse;
        CarteGrille.Stroke = brosse;

        LblFond1.TextColor = couleur;
        LblBadgeJour.TextColor = couleur;
        LblProgression.TextColor = couleur;
        BarreProgression.ProgressColor = couleur;
        LigneScanner.Color = couleur;
        BtnPrecedent.TextColor = couleur;
        BtnSuivant.TextColor = couleur;
    }

    /// <summary>
    /// Bouton ⚡ TURBO : accélère les BMW et monte le régime moteur pendant 2,5 secondes.
    /// </summary>
    private async void OnTurboClicked(object? sender, EventArgs e)
    {
        if (!_pluieActive)
        {
            _pluieActive = true;
            CalqueVoitures.IsVisible = true;
            BtnPluie.Text = "🚗 BMW : ON";
            BtnPluie.BackgroundColor = Color.FromArgb("#0066B1");
        }

        _ = _audio.JouerBruitageAsync("son_turbo.wav");
        _multiplicateurVitesse = 4.5;
        BtnTurbo.Text = "🔥 BOOST !";
        BtnTurbo.BackgroundColor = Color.FromArgb("#EF4444");
        BtnTurbo.TextColor = Color.FromArgb("#FFFFFF");
        LblCamHud.Text = "● TURBO BOOST";
        LblCamHud.TextColor = Color.FromArgb("#FF2A5F");

        await Task.Delay(2500);

        _multiplicateurVitesse = 1.0;
        BtnTurbo.Text = "⚡ TURBO";
        BtnTurbo.BackgroundColor = Color.FromArgb("#F59E0B");
        BtnTurbo.TextColor = Color.FromArgb("#111827");
        LblCamHud.Text = "● LIVE CAM";
        LblCamHud.TextColor = Color.FromArgb("#00FF9D");
    }

    /// <summary>
    /// Clic sur la photo de la carte : anime le cadre et rejoue le bruitage du jour.
    /// </summary>
    private async void OnImageCarteTapped(object? sender, TappedEventArgs e)
    {
        _ = _audio.JouerBruitageAsync(_sonActuel);

        await CadreImage.ScaleToAsync(1.05, 100, Easing.CubicOut);
        await CadreImage.ScaleToAsync(1.0, 150, Easing.BounceOut);
    }

    /// <summary>
    /// Active ou coupe la pluie de vraies voitures en arrière-plan.
    /// </summary>
    private void OnPluieClicked(object? sender, EventArgs e)
    {
        _pluieActive = !_pluieActive;
        CalqueVoitures.IsVisible = _pluieActive;
        BtnPluie.Text = _pluieActive ? "🚗 BMW : ON" : "🚗 BMW : OFF";
        BtnPluie.BackgroundColor = Color.FromArgb(_pluieActive ? "#0066B1" : "#334155");
    }

    /// <summary>
    /// Active ou coupe la musique de fond et les bruitages.
    /// </summary>
    private void OnSonClicked(object? sender, EventArgs e)
    {
        bool actif = _audio.BasculerSon();
        BtnSon.Text = actif ? "🔊 SON : ON" : "🔇 SON : OFF";
        BtnSon.BackgroundColor = Color.FromArgb(actif ? "#059669" : "#334155");
    }

    /// <summary>
    /// Retourne la catégorie associée à l'image pour le badge de la carte.
    /// </summary>
    private string ObtenirCategorie(string nomImage)
    {
        if (nomImage.StartsWith("bmw")) return "BMW M";
        if (nomImage.Contains("f1") || nomImage.Contains("pneu") || nomImage.Contains("casque")) return "FORMULE 1";
        if (nomImage.Contains("rallye")) return "RALLYE WRC";
        if (nomImage.Contains("mans")) return "ENDURANCE";
        return "MÉCANIQUE";
    }

    /// <summary>
    /// Met à jour tout le contenu de la carte active et des cartes empilées derrière elle.
    /// </summary>
    private void AfficherCarte(DateTime date, bool jouerSon)
    {
        _dateAffichee = date.Date;
        string sonAJouer = "";

        LblPrenom.Text = $"PILOTE : {_prenom.ToUpper()}";

        CultureInfo cultureFr = new CultureInfo("fr-FR");
        string dateFormatee = _dateAffichee.ToString("dddd d MMMM yyyy", cultureFr);
        LblDate.Text = char.ToUpper(dateFormatee[0]) + dateFormatee.Substring(1);

        if (_dateAffichee.Month < 12)
        {
            LblBadgeJour.Text = "EN ATTENTE DU DÉPART";
            ImgJour.Source = "flocon.png";
            LblMessage.Text = "« Patience... La grille de départ s'ouvre le 1er décembre ! »";
            sonAJouer = "son_verrouille.wav";
        }
        else if (_dateAffichee.Month == 12 && _dateAffichee.Day == 25)
        {
            LblBadgeJour.Text = "🎄 25 DÉCEMBRE • ARRIVÉE";
            ImgJour.Source = "pere_noel.png";
            LblMessage.Text = $"« Joyeux Noël {_prenom} ! Drapeau à damier abaissé, profite bien des fêtes ! »";
            sonAJouer = "son_victoire.wav";
        }
        else if (_dateAffichee.Month == 12 && _dateAffichee.Day > 25)
        {
            LblBadgeJour.Text = "FIN DE SAISON";
            ImgJour.Source = "drapeau.png";
            LblMessage.Text = "« La saison de Noël est terminée ! Rendez-vous en décembre prochain. »";
            sonAJouer = "son_klaxon.wav";
        }
        else
        {
            if (_dateAffichee.Day > ObtenirJourMaxDebloque())
            {
                return;
            }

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
                string categorie = ObtenirCategorie(faitDuJour.Image);
                LblBadgeJour.Text = $"CARTE {_dateAffichee.Day:D2} / 24 • {categorie}";
                ImgJour.Source = faitDuJour.Image;
                LblMessage.Text = $"« {faitDuJour.Texte} »";
                sonAJouer = faitDuJour.Son;
            }
            else
            {
                LblBadgeJour.Text = $"CARTE {_dateAffichee.Day:D2} / 24";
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
        MettreAJourBoutonsNavigation();
        MettreAJourCartesEmpilees();

        if (jouerSon && !string.IsNullOrEmpty(sonAJouer))
        {
            _ = _audio.JouerBruitageAsync(sonAJouer);
        }
    }

    /// <summary>
    /// Met à jour les labels des 3 cartes empilées derrière la carte active pour l'effet de paquet 3D.
    /// </summary>
    private void MettreAJourCartesEmpilees()
    {
        int jourActuel = (_dateAffichee.Month == 12) ? _dateAffichee.Day : 0;
        int maxDebloque = ObtenirJourMaxDebloque();

        LblFond1.Text = FormaterLabelCarteEmpilee(jourActuel + 1, maxDebloque);
        LblFond2.Text = FormaterLabelCarteEmpilee(jourActuel + 2, maxDebloque);
        LblFond3.Text = FormaterLabelCarteEmpilee(jourActuel + 3, maxDebloque);
    }

    /// <summary>
    /// Formate le texte affiché en bas d'une carte empilée en arrière-plan.
    /// </summary>
    private string FormaterLabelCarteEmpilee(int jour, int maxDebloque)
    {
        if (jour > 24)
        {
            return "🎄 FIN DU PAQUET";
        }

        return jour <= maxDebloque ? $"CARTE {jour:D2} • OUVERTE" : $"🔒 CARTE {jour:D2} • VERROUILLÉE";
    }

    /// <summary>
    /// Met à jour les boutons ◀ / ▶ et la barre de progression.
    /// </summary>
    private void MettreAJourBoutonsNavigation()
    {
        int maxDebloque = ObtenirJourMaxDebloque();
        bool enAvent = _dateAffichee.Month == 12 && _dateAffichee.Day >= 1 && _dateAffichee.Day <= 24;

        BtnPrecedent.IsEnabled = enAvent && _dateAffichee.Day > 1;
        BtnPrecedent.Opacity = BtnPrecedent.IsEnabled ? 1.0 : 0.35;

        BtnSuivant.IsEnabled = enAvent && _dateAffichee.Day < maxDebloque;
        BtnSuivant.Opacity = BtnSuivant.IsEnabled ? 1.0 : 0.35;

        LblProgression.Text = $"🏆 Progression : {maxDebloque} / 24 cartes débloquées";
        BarreProgression.Progress = maxDebloque / 24.0;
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
    /// Met à jour les couleurs et l'état (débloqué / verrouillé) du sélecteur de 24 cartes.
    /// </summary>
    private void MettreAJourGrille()
    {
        int maxJourDebloque = ObtenirJourMaxDebloque();
        int jourActif = (_dateAffichee.Month == 12 && _dateAffichee.Day <= 24) ? _dateAffichee.Day : 0;

        string[] couleursOuvertes = { "#0284C7", "#059669", "#E11D48" };

        for (int i = 0; i < _boutonsJours.Count; i++)
        {
            int jour = i + 1;
            Button bouton = _boutonsJours[i];

            if (jour <= maxJourDebloque)
            {
                bouton.Text = jour.ToString();

                if (jour == jourActif)
                {
                    bouton.BackgroundColor = Color.FromArgb("#FFD166");
                    bouton.TextColor = Color.FromArgb("#0F172A");
                }
                else
                {
                    bouton.BackgroundColor = Color.FromArgb(couleursOuvertes[i % couleursOuvertes.Length]);
                    bouton.TextColor = Color.FromArgb("#FFFFFF");
                }
            }
            else
            {
                bouton.Text = $"🔒 {jour}";
                bouton.BackgroundColor = Color.FromArgb("#111827");
                bouton.TextColor = Color.FromArgb("#64748B");
            }
        }
    }
}
