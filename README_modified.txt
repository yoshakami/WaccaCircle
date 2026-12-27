=== RÉSUMÉ DES FICHIERS ===

1. WaccaBackground.cs (reçu COMPLET — modifié directement)
   - Reproduction 100 % vectorielle fidèle à ta vidéo (plus besoin de background.mp4) :
     * fond radial nuit + bandes obliques techniques + 12 séparateurs radiaux
     * arche supérieure bleu-cyan (reçoit la bande de mini-vignettes et le switch)
     * rails blancs horizontaux + liserés néon teintés selon la couleur d'accent
     * barre jaune -> spectre néon en bas + bande ticker (marquee) défilante
     * plancher sombre violet + arc rose -> cyan + sunburst 12 branches rotatif + 決定
     * anneau néon arc-en-ciel rotatif (144 segments) mis en cache GPU (BitmapCache)
   - Corrections :
     * halo respirant (_glow) : remplacé Path(EllipseGeometry 0,0) par Ellipse centrée (fini le tremblement en diagonale)
     * SetAccent() : met à jour les GradientStops en place sans Remove/Add (conserve le Z-order)
     * SetArrowsVisible() : les 4 flèches directionnelles sont enfin sur leur propre Canvas (_arrowsHost)
     * Start()/Unloaded : empêche les doubles démarrages et stoppe les animations à la fermeture
     * StartMarquee() : ignore les chaînes vides et recalcule proprement la durée
     * HsvToColor() / Lerp() : gèrent les teintes négatives et clampent les octets [0..255]
     * Performances : Freeze() sur les brushes/geometries statiques + BitmapCache sur fond, arche, plancher, sunburst et anneau

2. WaccaCircle.cs (reçu TRONQUÉ à [StructLayout(LayoutKind.Sequential)] — bugs corrigés)
   - Bugs corrigés :
     * SetupJoystick() : sl0/sl1 lisaient HID_USAGE_RX/RY au lieu de HID_USAGE_SL0/SL1
     * ScrollUpOrDownOnArrowMode() case 2 : underflow de byte volume (0 - 5 sautait à 100 !)
     * ScrollUpOrDownOnArrowMode() case 3 : LAG_DELAY clampé >= 0 (évite le crash Thread.Sleep)
     * ScrollUpOrDownOnArrowMode() case 8 : intervalSet clampé [1..100]
     * ScrollUpOrDownOnArrowMode() : VolSet.ahk était lancé 2 fois (corrigé en else if)
     * IOBoard / vJoy : ioboard est disposé et mis à null si < 10 boutons ; vjoyAcquired vérifié avant RelinquishVJD ; lights != null avant Close()
     * ResetJoystickAndPoll() : protection division par 0 ; catch détache proprement ioboard au lieu du code mort après throw e
     * WaccaCircleSDVX() : if (state == 1 && j < 30) corrigé en else if (sinon state 0 et 2 entraient dans le else)
     * WaccaCircleOsu() : ne relâche plus le mauvais bouton vJoy (i au lieu de i + n - s)
     * WaccaCircleLoveLive() : utilise une variable locale localAxes au lieu d'écraser le champ statique WaccaCircle.axes
     * WaccaCircleKeyboard() : fermeture WinForms via BeginInvoke (évite le crash inter-thread) + CancellationTokenSource
     * WaccaCircleLauncher() : normalisation de l'écart d'angle [-pi..pi] au passage -pi/+pi, CancellationTokenSource (plus de boucle zombie), correction du return wheelAppNumber[current], réduction des Dispatcher.Invoke
     * Gardes if (controller != null) dans tous les modes (évite NullReferenceException quand controller est commenté)
     * Typos et commentaires corrigés ("if the circle is touched", "panel", "mins", doc 0x1b, angle gauche ±pi)
   - IMPORTANT : la fin de ton WaccaCircle.cs (struct INPUT/MOUSEINPUT, WaccaCircleMouse(), TransparentOverlay) n'est pas arrivée dans l'envoi. Recolle la fin de ton original à la place du marqueur en bas de fichier.

3. WaccaCircleLauncher_NouveauVecteur.cs (implémentation neuve prête à l'emploi)
   - Ton WaccaCircleLauncher.cs original (ainsi que 6 autres fichiers : probablement WaccaTable.cs, WaccaMenuData.cs, WaccaSpeedWheel.cs, WaccaWedgeMenu.cs, WaccaWheelMenu.cs, MainWindow.xaml) sont arrivés vides.
   - Ce fichier neuf remplace entièrement le mp4 et overlay.png par WaccaBackground.cs + une roue de vignettes carrées 100 % vectorielle avec :
     * bande de mini-vignettes carrées incurvée en haut
     * 7 slots GPU (TranslateTransform/ScaleTransform/Opacity, vignettes pré-décodées et gelées)
     * chevrons < / > cliquables, cartouches titre/description, zone de clic sur 決定
     * switch en haut à droite "Wacca" <-> "Other Games" (bascule entre les dossiers Wacca et Games, JSON séparé rétrocompatible, message propre si dossier vide, raccourci clavier Tab)
   - Les 4 stubs WheelIsOpen/WheelStep/WheelConfirm/OpenWheel sont prêts à être rebranchés sur ton WaccaWedgeMenu.cs une fois renvoyé.

=== FICHIERS À RENVOYER POUR UN PATCH 1:1 ===
Pour que je puisse corriger exactement tes autres fichiers sans troncature, renvoie-les en petits lots (2-3 fichiers par message) :
  - fin de WaccaCircle.cs (à partir de [StructLayout(LayoutKind.Sequential)])
  - WaccaCircleLauncher.cs + MainWindow.xaml
  - WaccaTable.cs
  - WaccaWedgeMenu.cs + WaccaSpeedWheel.cs + WaccaWheelMenu.cs + WaccaMenuData.cs
