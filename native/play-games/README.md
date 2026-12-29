# Optional Android Play Games integration

This is the Android bridge used by the Godot 4.7.2 client. The public Unity R8 game remains independently playable and does not load this plugin. No online server, private game data or account credentials are included.

In a fresh Godot Android Gradle export, call the plugin only when Engine.has_singleton("MarsPlayPlugin") is true. Call report(total_hunts) after a completed hunt. Pass a validated, versioned JSON snapshot to menu(json), or an empty string when no local progress exists. Connect restore_save before opening the menu. Parse the returned snapshot, validate its schema and owner in the game, then create a local backup before replacing progress. Reject a restore if a new game has started in the meantime.

1. Set up your own Android app, signing certificate and Play Games configuration. Enable Saved Games, one leaderboard and three standard achievements. This module uses play-services-games-v2 22.1.0, Google Maven and a minimum API level of 24.
2. Copy config.example.json outside this checkout. Fill in the application ID, numeric Play Games project number (as a string), leaderboard ID and three achievement IDs in order of increasing score. The thresholds are 1, 10, 30. Never place keys or account tokens in this file.
3. From this directory, run `python install.py <Android-application-module> <config.json>`. The module directory must contain build.gradle and src/main/AndroidManifest.xml. Use the android/build directory of the Godot export.
4. Build and sign with your own identity. Test sign-in, cancellation, offline play, account changes and restore on a second device. Player progress stays local until the player confirms a cloud backup.

The source is covered by the repository license. Google SDK binaries and developer credentials are not distributed here.
