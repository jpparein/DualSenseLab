# DualSenseLab

**[🇬🇧 English](README.md) · [🇫🇷 Français](README.fr.md)**

![Unity](https://img.shields.io/badge/Unity-000000?logo=unity&logoColor=white)
![C%23](https://img.shields.io/badge/C%23-512BD4?logo=csharp&logoColor=white)
![Windows](https://img.shields.io/badge/Windows-0078D4?logo=windows&logoColor=white)
![DualSense](https://img.shields.io/badge/Manette-PS5%20DualSense-003791?logo=playstation&logoColor=white)
![Licence MIT](https://img.shields.io/badge/Licence-MIT-green)

**DualSenseLab** est un outil développé avec Unity permettant de tester, diagnostiquer et calibrer une manette PlayStation 5 DualSense depuis un PC Windows.

Il affiche en temps réel les entrées de la manette et propose également une scène 3D pour vérifier son comportement dans des conditions proches d’un jeu.

## Centre de test

![Centre de test DualSense](Screenshots/DualsenseTester.png)

Le centre de test permet de contrôler :

- les boutons, la croix directionnelle et le pavé tactile ;
- les deux joysticks avec leurs coordonnées précises ;
- les gâchettes analogiques L2 et R2 ;
- les boutons L3 et R3 ;
- le gyroscope et l’accéléromètre ;
- le niveau de batterie et le mode de connexion ;
- les moteurs de vibration grave et aigu ;
- le haut-parleur et le microphone de la DualSense.

La manette peut être utilisée en **USB** ou en **Bluetooth** pour les tests compatibles.

## Calibration des joysticks

![Calibration des joysticks](Screenshots/Calibration.png)

Le module de calibration affiche séparément les deux joysticks avec :

- leur position X/Y en temps réel ;
- leur centrage au repos ;
- la régularité de leur course ;
- la couverture complète pendant une rotation ;
- une procédure guidée de calibration matérielle.

> La calibration matérielle nécessite une DualSense standard connectée en USB.

## Test en situation de jeu

![Scène de test 3D](Screenshots/Scene-de-jeu.png)

Une scène 3D permet de vérifier directement les déplacements et la précision des joysticks dans un environnement proche d’un véritable jeu.

Elle aide notamment à repérer :

- un drift ;
- une zone morte ;
- un mauvais retour au centre ;
- un mouvement irrégulier ;
- une perte momentanée de signal.

## Prérequis

- Windows 10 ou Windows 11 ;
- une manette PlayStation 5 DualSense ;
- un câble USB-C pour la calibration matérielle ;
- Unity pour ouvrir et modifier le projet source.

## Installation

Clone le dépôt :

```bash
git clone https://github.com/jpparein/DualSenseLab.git
```

Puis :

1. ouvre le projet depuis Unity Hub ;
2. branche la DualSense en USB ou connecte-la en Bluetooth ;
3. lance le projet ;
4. sélectionne le test souhaité.

## Technologies utilisées

- Unity
- C#
- Unity Input System
- Gestion des fonctionnalités HID de la DualSense

## Licence

Ce projet est distribué sous licence [MIT](LICENSE).

DualSense et PlayStation sont des marques de Sony Interactive Entertainment.

Ce projet indépendant n’est ni affilié à Sony, ni approuvé par Sony.
