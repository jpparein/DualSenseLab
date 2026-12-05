# DualSenseLab — PS5 DualSense controller tester for Windows

**[🇬🇧 English](README.md) · [🇫🇷 Français](README.fr.md)**

![Unity](https://img.shields.io/badge/Unity-000000?logo=unity&logoColor=white)
![C%23](https://img.shields.io/badge/C%23-512BD4?logo=csharp&logoColor=white)
![Windows](https://img.shields.io/badge/Windows-0078D4?logo=windows&logoColor=white)
![DualSense](https://img.shields.io/badge/Controller-PS5%20DualSense-003791?logo=playstation&logoColor=white)
![MIT license](https://img.shields.io/badge/License-MIT-green)

**DualSenseLab** is a Unity application for testing, diagnosing and calibrating a PlayStation 5 DualSense controller on a Windows PC. It shows controller inputs in real time and includes a 3D scene so you can check how the controller behaves in a game-like environment.

**[Download the Windows build](Compilation/DualSenseLab.zip)** · [Open the Unity project](#run-from-source)

## Controller tester

![DualSenseLab controller tester on Windows](Screenshots/DualsenseTester.png)

The test center lets you check:

- Buttons, D-pad and touchpad
- Both analog sticks and their exact coordinates
- L2 and R2 analog triggers
- L3 and R3 stick clicks
- Gyroscope and accelerometer
- Battery level and connection type
- Low- and high-frequency rumble motors
- DualSense speaker and microphone

Connect the controller via **USB** or **Bluetooth** for supported tests.

## Analog stick calibration

![DualSense analog stick calibration screen](Screenshots/Calibration.png)

The calibration module displays each stick separately, with:

- Live X/Y position
- Center position at rest
- Smoothness across its range of motion
- Full range coverage during a circular sweep
- Guided hardware calibration

> Hardware calibration requires a standard DualSense connected via USB.

## In-game controller test

![3D gameplay scene for testing DualSense movement and stick precision](Screenshots/Scene-de-jeu.png)

The 3D scene lets you check movement and stick precision in a game-like environment. It helps you spot stick drift, dead zones, poor return to center, uneven movement and momentary signal loss.

## Requirements

- Windows 10 or Windows 11
- PlayStation 5 DualSense controller
- USB-C cable for hardware calibration
- Unity Editor to open or modify the source project

## Run the Windows build

Download [DualSenseLab.zip](Compilation/DualSenseLab.zip), extract the archive and run `DualSenseLab.exe`. Connect the controller and select a test.

## Run from source

Clone the repository:

```bash
git clone https://github.com/jpparein/DualSenseLab.git
```

1. Open the project in Unity Hub. The repository uses Unity Editor `6000.3.16f1`.
2. Connect the DualSense via USB or Bluetooth.
3. Enter Play mode.
4. Select a test.

## Built with

- Unity
- C#
- Unity Input System
- HID access for DualSense controller features

## License

This project is distributed under the [MIT license](LICENSE).

DualSense and PlayStation are trademarks of Sony Interactive Entertainment. This independent project has no affiliation with or endorsement from Sony.
