# Cartouchier - Vichy Radio

Cartouchier (« cart wall ») pour la webradio associative : 4 pages de 16 grosses cartouches (jingles, annonces,
virgules, effets), lecture simultanée de plusieurs sons, conçu pour un usage en direct (marché de Noël, etc.).

- Windows 10 / 11 x64, PC portable, souris + clavier. **Aucune installation**, 100 % hors ligne (aucun appel réseau).
- .NET 10, WinForms, NAudio 3 (sortie WASAPI partagée).

## Installation

1. Copier **`Cartouchier.exe`** dans un dossier (disque du PC ou clé USB). C'est le seul fichier nécessaire.
2. Double-cliquer dessus. Au premier lancement, Windows décompresse quelques bibliothèques natives dans
   `%TEMP%\.net` : le tout premier démarrage peut prendre quelques secondes de plus, les suivants sont rapides.

Le programme est **portable** : tout est rangé à côté de l'exe.

```
Cartouchier.exe
config.json          configuration (créée automatiquement, enregistrée à chaque modification)
config.json.bak      copie de la version précédente de la configuration
Sons/                fichiers audio copiés par le cartouchier
logo.png             logo de l'association (facultatif)
cartouchier.log      journal des erreurs (utile en cas de problème)
```

> Pour un démarrage le plus rapide et une lecture sans coupure, préférez lancer l'exe et garder `Sons/` sur le
> **disque du PC** plutôt que sur une clé USB lente. La clé reste idéale pour transporter/sauvegarder le dossier.

## Utilisation

### Jouer
- **Clic** sur une cartouche : lecture depuis le début. **Re-clic** sur une cartouche en lecture : arrête
  **cette cartouche uniquement** ; les autres continuent.
- Plusieurs cartouches peuvent jouer en même temps (ex. un jingle par-dessus un lit musical).
- Une cartouche en lecture affiche le **temps restant** en grand et une **barre de progression** ;
  elle **clignote en rouge** pendant les 5 dernières secondes.
- Une cartouche peut continuer à jouer quand on change de page.
- **STOP TOUT** (bouton rouge en haut à droite, ou touche **Échap**) coupe toutes les cartouches.
- **Volume général** : curseur en haut (toujours visible). Le volume de chaque cartouche se règle par clic droit.

### Assigner un son
- **Glisser-déposer** un fichier audio sur une cartouche, ou **clic droit > Choisir un fichier...**
- Formats : MP3, WAV, FLAC, M4A/AAC, AIFF.
- Le titre de la cartouche est le nom du fichier ; **clic droit > Renommer...** pour le changer.
- Par défaut, le fichier est **copié dans `Sons/`** (option « Copier les fichiers dans Sons », cochée par défaut,
  dans le clic droit et dans Options). Le chemin est alors stocké en relatif : le dossier entier est déplaçable.
  Sans copie, le chemin d'origine (absolu) est conservé.
- Clic droit > **Couleur** (8 couleurs), **Volume...** (0 à 100 %, réglable en écoutant), **Vider**.

### Pages
- Clic sur un onglet, ou **F1 à F8**, ou **Ctrl+Tab / Ctrl+Maj+Tab**.
- **+** : ajouter une page. **Clic droit sur un onglet** : renommer / supprimer (avec confirmation ; les fichiers
  audio ne sont jamais supprimés).

### Sortie audio
- Menu **Sortie audio** : liste des périphériques de lecture actifs (noms complets). Le choix est mémorisé ; si le
  périphérique est absent au démarrage, la sortie par défaut de Windows est utilisée.
- Changer de sortie arrête les cartouches en cours.
- Si la carte son disparaît (USB débranchée) : bandeau **rouge** en haut, l'application ne plante pas. Rebranchez
  la carte puis **cliquez sur le bandeau** (ou menu Sortie audio) pour re-sélectionner une sortie.

### Pré-écoute (PFL)
- Menu **Sortie pré-écoute** : choisir le périphérique d'écoute (casque, 2e carte son). **Aucune** = pré-écoute
  désactivée. Il n'y a volontairement **pas de repli sur la sortie par défaut** : une écoute ne doit jamais partir à
  l'antenne par erreur. Le menu **Sortie On Air** règle la sortie d'antenne.
- Chaque cartouche remplie a une case **PFL** (en haut à droite). Cochée (cyan) : le clic / la touche joue la
  cartouche **uniquement sur la pré-écoute** (bordure cyan en lecture). Décochée : lecture On Air.
- La case est utilisable aussi en mode Live. Elle n'est **pas mémorisée** : au redémarrage, tout est décoché.
- Le volume de la cartouche s'applique aux deux sorties ; le volume général ne concerne que l'On Air.
  STOP TOUT / Échap coupent aussi la pré-écoute.

### Raccourcis clavier

Les raccourcis fonctionnent quel que soit l'élément sélectionné à l'écran.

| Touche | Action |
|---|---|
| `1` à `9`, `0`, puis `A` à `F` | Cartouches 1 à 16 de la page active (lignes de 4, de gauche à droite) |
| `Échap` | STOP TOUT |
| `F1` à `F8` | Aller à la page 1 à 8 |
| `Ctrl+Tab` / `Ctrl+Maj+Tab` | Page suivante / précédente |
| `F11` | Plein écran (hors mode Live) |
| `Ctrl+L` | Entrer / quitter le mode Live (la sortie demande confirmation) |

Sur un clavier AZERTY, pas besoin d'appuyer sur Maj pour les chiffres (le pavé numérique fonctionne aussi). Une touche
maintenue enfoncée n'est prise en compte qu'une seule fois.

### Mode Live (`Ctrl+L`)
Plein écran, badge **LIVE** rouge, et **édition verrouillée** : plus de glisser-déposer, plus de menu clic droit,
plus de menu principal, plus de gestion des pages. Restent : lecture, STOP TOUT, volume général, changement de page,
raccourcis, et le bandeau rouge pour re-sélectionner la sortie audio. Fermer l'application en mode Live demande
une confirmation.

### Logo
Placer un `logo.png` à côté de l'exe, ou menu **Options > Logo...** (l'image est enregistrée en `logo.png`).
Sans logo, le nom « Vichy Radio » s'affiche.

## En cas de problème

- **« Fichier introuvable »** sur une cartouche (grisée) : le fichier a été déplacé/supprimé ou la clé n'est pas
  branchée. Remettez le fichier ; un clic sur la cartouche re-vérifie. Sinon : clic droit > Choisir un fichier...
- **Message orange en haut** : fichier illisible ou lecture interrompue. La cartouche concernée s'arrête, les autres
  continuent. Le détail est dans `cartouchier.log`.
- **Plantage / erreur inattendue** : l'application continue et note l'erreur dans `cartouchier.log`.
- **Configuration corrompue** : au démarrage, `config.json.bak` est utilisé automatiquement (le fichier abîmé est
  conservé sous `config.json.corrupt`). Pour tout réinitialiser, fermer l'appli et supprimer `config.json` **et** `config.json.bak` (sinon la sauvegarde est restaurée).
- **Sauvegarde de la configuration** : copier simplement `config.json` et le dossier `Sons/`.

## Compilation et publication

Prérequis : SDK .NET 10. La solution se compile aussi sous Linux (`EnableWindowsTargeting`), mais l'exécution est
réservée à Windows.

```bash
dotnet build -c Release
```

Publication de l'exe autonome :

```bash
dotnet publish Cartouchier/Cartouchier.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

L'exe produit est : `Cartouchier/bin/Release/net10.0-windows/win-x64/publish/Cartouchier.exe` (~105 Mo, runtime .NET inclus).

## Structure du code

```
Cartouchier/
  Models/    Cart, Page, AppConfig                (données, sérialisées en config.json)
  Services/  AudioEngine, CartPlayback            (mixeur NAudio, sortie WASAPI, lecture)
             ConfigStore, AppPaths, Logger        (persistance portable, chemins, journal)
  UI/        MainForm (+ fichiers partiels)       (fenêtre, menus, raccourcis, mode Live)
             CartButton, CartGrid, PageTabs, VolumeSlider, Dialogs, Theme
```

Choix techniques : `WasapiOut` partagé alimenté par un `MixingSampleProvider` 44,1 kHz stéréo float (`ReadFully`),
une chaîne `AudioFileReader` -> stéréo -> rééchantillonnage -> volume cartouche par cartouche, volume général en
sortie du mixeur ; l'interface interroge le moteur par un timer de 50 ms. `WasapiOut` est marqué obsolète dans
NAudio 3 (au profit de `WasapiPlayer`) mais reste pleinement fonctionnel ; l'avertissement est neutralisé localement.

## Checklist de test avant l'émission

1. **Lecture simultanée** : assigner un lit musical et un jingle ; lancer le lit, puis le jingle par-dessus ; les
   deux s'entendent. Re-cliquer le jingle : seul le jingle s'arrête.
2. **Fin de fichier** : laisser un jingle court finir ; le bouton revient au repos. Vérifier la barre, le temps
   restant et le clignotement rouge sur les 5 dernières secondes.
3. **STOP TOUT** : lancer 3 cartouches, cliquer STOP TOUT, puis refaire avec `Échap`.
4. **Raccourcis** : `1`, `0`, `A`, `F`, F1-F8, Ctrl+Tab ; maintenir une touche enfoncée (ne doit pas faire
   démarrer/arrêter en boucle) ; cliquer d'abord sur le curseur de volume puis utiliser une touche.
5. **Fichier manquant** : renommer un fichier de `Sons/`, relancer ; la cartouche est grisée « Fichier introuvable »,
   aucun plantage, les autres jouent. Remettre le fichier puis cliquer : elle joue.
6. **Carte son USB** : jouer un son, débrancher la carte : bandeau rouge, pas de plantage. Rebrancher, cliquer le
   bandeau, choisir la sortie : le son repart.
7. **Redémarrage** : fermer (confirmation si une cartouche joue), relancer ; pages, titres, couleurs, volumes, sortie
   audio et volume général sont conservés.
8. **Fichier illisible** : assigner un faux `.mp3` (fichier texte renommé) : message dans le bandeau, la cartouche ne
   part pas.
9. **Mode Live** : `Ctrl+L` ; vérifier plein écran, plus de clic droit ni de glisser-déposer ni de menu ; les
   cartouches, STOP TOUT, volume et pages fonctionnent. `Ctrl+L` demande confirmation avant de quitter.
10. **Clé USB** : copier le dossier sur une clé, la lancer sur un autre PC ; chemins relatifs corrects, démarrage
    en moins de 2 secondes avec les 64 cartouches renseignées.
