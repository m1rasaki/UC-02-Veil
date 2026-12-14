# VX-9 Veil 1.2.0

Veil is a remote interceptor for Nuclear Option. This release targets Windows x64, game 0.34.6, BepInEx 5.4.23.4 and Blueprinter 2.1.2.

The VX-9 is an uncrewed interceptor with a forward sensor camera, repulsor lift, an automatic pulse defense and a 35-section damage model. The 1.2.0 DLL and Blueprinter bundle ship together.

## Installation

1. Close the game. Move any previous Veil DLL and .nobp bundle outside BepInEx/plugins. Check subfolders for duplicates, including folders created by a mod manager. Keep the 1.1.0 ZIP for rollback.
2. Extract the install ZIP into the folder containing NuclearOption.exe. The game files should now be BepInEx/plugins/Veil/Veil.dll and BepInEx/plugins/Veil/Veil_1.2.0.nobp. The Veil-Docs folder is optional.

## Flying

Flight assist requests up to 25 g in pitch. Airspeed, air density, sustained energy loss and damage affect the result. Use your normal gear control for ground repulsion and the game's custom axis 1 for repulsor input. Use native targeting, weapon selection and fire. VX-D is the sole armed loadout.

The defensive field activates automatically for an approaching hostile missile targeting this Veil within 330 game metres. The response lasts 1.35 seconds. During the 3.5-second recharge, the existing CAPACITOR bar shows pulse readiness as a percentage. When ready, the display returns to the regular kJ reading. The pulse does not consume repulsor power. Each affected projectile is prevented from selecting this Veil again for four seconds. It can reacquire afterward. Friendly, unassigned and self-owned rounds are excluded. The host runs the gameplay logic.

Eject ends the remote connection. An airborne vehicle is disabled. A landed host-controlled vehicle uses the native inventory return path. The release is intended primarily for offline play. See Test-report.md for coverage and limits.

The systems DLL sets both the aircraft rating and the fly-by-wire pitch target at load time. It removes the extra pitch ramp that delayed stick input in 1.1.0. The native plane pilot controls AI spawns. On final approach over an assigned friendly land runway, AI Veils brake into a hover and return to inventory once the game considers them landed. Player controls are unaffected.
