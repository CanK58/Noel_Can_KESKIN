# 🏎️ Calendrier de l'Avent Auto & Sport Auto — TP3 (.NET MAUI)

**Auteur :** Can KESKIN  
**Projet :** TP3 — Carte & Calendrier de Noël sur le thème de l'automobile et du sport automobile (`AdventCalendar_Can_KESKIN`)  
**Technologie :** C# .NET 10 / .NET MAUI (XAML)

---

## 📖 Présentation du projet

Cette application affiche chaque jour, du **1er au 24 décembre**, une carte de Noël personnalisée autour de **24 faits sur l'automobile et le sport automobile** (Formule 1, Rallye WRC, 24 Heures du Mans, records et histoire mécanique) :

- **Prénom personnalisé** lu sur la 1re ligne du fichier `calendrier.txt` ;
- **Date réelle du jour** formatée en français (pas de mode triche : les cases des jours suivants sont **verrouillées (`🔒`)** jusqu'à leur date réelle) ;
- **Illustrations vectorielles auto & sport auto** (`f1.svg`, `rallye.svg`, `mans.svg`, `moteur.svg`, `casque.svg`, `drapeau.svg`, `pneu.svg`) ;
- **Musique de fond de Noël en boucle** dès l'ouverture (avec bouton `🔊 Son : ON / OFF`) ;
- **Bruitages dédiés pour chaque case** (`son_depart.wav`, `son_moteur.wav`, `son_turbo.wav`, `son_pitstop.wav`, `son_klaxon.wav`, `son_victoire.wav`) ;
- **Compte à rebours en direct** jusqu'au 25 décembre (jours, heures, minutes, secondes) ;
- **Grille des 24 cases** : les cases déjà débloquées sont cliquables pour relire leurs anecdotes et réentendre leurs bruitages.

---

## 🗂️ Structure du projet

```text
AdventCalendar_Can_KESKIN/
├── Models/
│   └── Message.cs                  # Classe Message (Jour, Image, Son, Texte)
├── Services/
│   └── AudioService.cs             # Lecture de la musique de fond et des bruitages
├── Resources/
│   ├── Images/                     # Illustrations SVG/PNG auto & sport auto
│   └── Raw/
│       ├── calendrier.txt          # Prénom (ligne 1) + 24 lignes jour;image;son;texte
│       ├── musique_fond.wav        # Musique de Noël en boucle
│       └── son_*.wav               # Bruitages (départ F1, moteur, turbo, pit-stop, klaxon, victoire)
├── MainPage.xaml                   # Interface XAML
├── MainPage.xaml.cs                # Logique C# commentée
├── AppShell.xaml                   # Coquille principale de l'application
├── AdventCalendar_Can_KESKIN.csproj
└── README.md
```

---

## 📄 Format du fichier `calendrier.txt`

Le fichier se trouve dans `Resources/Raw/calendrier.txt` :

```text
Can
1;f1.png;son_depart.wav;Feux éteints ! La Formule 1 moderne peut passer de 0 à 100 km/h...
2;moteur.png;son_moteur.wav;En 1886, Karl Benz dépose le brevet...
...
24;casque.png;son_victoire.wav;Veille de Noël ! Comme en endurance...
```

---

## 🚀 Lancer l'application

### Sur macOS (MacCatalyst)

Depuis le dossier `AdventCalendar_Can_KESKIN` :

```bash
dotnet build -t:Run -f net10.0-maccatalyst
```

Ou depuis **VS Code** via le bouton Run / la tâche `maui: Run MacCatalyst`.

### Sur Windows

```bash
dotnet build -t:Run -f net10.0-windows10.0.19041.0
```

---

## 📸 Capture d'écran

> 💡 *Pensez à ajouter ici une capture d'écran de l'application lancée avant le rendu final sur GitHub.*
