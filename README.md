# Defend of Home

A local 2-player 3D shooter with a fixed side-on camera, so it plays like a 2D game. Each player defends a home on their side of the arena. The first player to destroy the enemy's home wins. Matches, scores and player accounts are stored in an offline SQLite database, and the game includes an in-game leaderboard, match history and admin panel.

Built with **Unity 2020 LTS** and **C#** as a first Unity project. Runs on **Windows (64-bit)** and works fully offline, so it can be distributed on a CD/DVD.


## Features

**Gameplay**
- Local 2-player on one keyboard, with separate keys for each player
- Static camera on the Z-axis (3D world, 2D feel)
- Walk, jump and double jump across platforms at different heights
- Auto-aim with a hotkey to switch between the **enemy player** and the **enemy home**
- Two bullet types:
  - **Normal bullet**: unlimited, disappears on impact
  - **Bouncy bullet**: bounces off floors and walls, limited ammo with a reload lock
- Players respawn a few seconds after dying, with a death animation
- Healing platforms restore health every second while standing on them
- Out-of-bounds arena that kills players who fall off the map and removes stray bullets
- Bullets self-destruct after a set lifetime

**Scoring and UI**
- Health bars for both players and both homes
- Live score and K/D (kills/deaths) for each player
- Match timer
- "How to Play" guide shown at the start of every match (reopen with `H`)
- Pause menu (`ESC`) with Resume and Main Menu
- Game over screen showing the winner, time and final scores
- Background music (looping) and gun shot sounds
- Letterboxed camera so the framing looks the same on every screen shape

**Accounts and records**
- Log in, sign up or play as guest, for both players
- Passwords stored as salted PBKDF2 hashes, never as plain text
- Leaderboard (total score of registered players)
- Match history for the logged-in player
- Every finished match saved to SQLite
- Admin panel: view users, matches and the admin log, change roles, reset passwords, delete users or matches, and export matches to CSV for Excel

## Controls

The keys are set in the Inspector on each player, so they can be changed.

| Action | Player 1 | Player 2 |
|---|---|---|
| Move left / right | `A` / `D` | `Keypad4` / `Keypad6` |
| Jump (press twice for double jump) | `W` | `Keypad8` |
| Switch aim (enemy / home) | `E` | `Keypad9` |
| Shoot | `F` | `Keypad2` |
| Switch bullet type | `Q` | `Keypad7` |

| Global key | Action |
|---|---|
| `ESC` | Pause menu |
| `H` | Show the How to Play guide |
| `Enter` | Close the guide |

## Scoring

| Event | Points |
|---|---|
| Bullet hits enemy player | +10 |
| Kill enemy player | +100 |
| Die (killed or fall off the map) | -100 |
| Bullet hits enemy home | +5 |
| Destroy enemy home | +500 |

All values can be changed on the `GameManager` object in the Inspector.

## Tech stack

| Part | Technology |
|---|---|
| Engine | Unity 2020 LTS |
| Language | C# (.NET 4.x) |
| UI | Unity UI (in-game HUD) and TextMeshPro (menus) |
| Database | SQLite via `Mono.Data.Sqlite` and `sqlite3.dll` (Windows x64) |
| DB tooling | DB Browser for SQLite |

## Getting started

### Requirements
- Unity (installed through Unity Hub)
- Windows 10/11, 64-bit

### Open the project
1. Clone the repository:
   ```bash
   git clone https://github.com/<your-username>/<your-repo>.git
   ```
2. Open Unity Hub, click **Add**, and select the cloned folder.
3. Open it with Unity. The first import may take a few minutes.
4. Open the `MainMenu` scene and press **Play**.

> Always start from the **MainMenu** scene. If you press Play directly in the game scene, both players become guests.

### SQLite setup
These files must be present in the project:

| File | Location |
|---|---|
| `Mono.Data.Sqlite.dll` | `Assets/Plugins/` (copied from `Unity/Editor/Data/MonoBleedingEdge/lib/mono/4.5/`) |
| `sqlite3.dll` (64-bit) | `Assets/Plugins/x86_64/` (Windows, x86_64 only) |
| `game.db` (empty template) | `Assets/StreamingAssets/` |

Set **Edit > Project Settings > Player > Api Compatibility Level** to **.NET 4.x**.

## Database

### How it works
A DVD is read-only, so the game cannot write to the disc. `Assets/StreamingAssets/game.db` is an empty **template**. On first launch the game copies it to the player's PC and uses that copy as the live database:

```
C:\Users\<user>\AppData\LocalLow\<CompanyName>\<ProductName>\game.db
```

If the live file is missing or its structure doesn't match, the game replaces it with the template. Each PC keeps its own records.

Do not change the **Company Name** or **Product Name** in Project Settings after release, because the database path depends on them.

### Schema

```
Roles ──< Users ──< MatchPlayers >── Matches
            │
            └──< AdminLog
```

| Table | Purpose |
|---|---|
| `Roles` | `Admin`, `User`, `Guest` |
| `Users` | Login info: username, password hash and salt, role, active flag, last login |
| `Matches` | One row per match: start/end time, duration, winner, end reason, game version |
| `MatchPlayers` | One row per player per match: score, hits, kills, deaths, home hits, winner flag |
| `AdminLog` | Admin logins, failed logins and admin actions, with timestamp and machine name |

Views `v_Leaderboard` and `v_MatchHistory` are created automatically by the game.

### Editing the template
1. Open `Assets/StreamingAssets/game.db` in DB Browser for SQLite.
2. Make changes, then press **Write Changes (Ctrl+S)**.
3. Keep the template **clean**: tables and the 3 `Roles` rows only, with no test users or matches.
4. To inspect real saved data, open the **live** file (the path is printed in the Unity Console as `Using database: ...`).

## Admin account

A first admin is created automatically on a new database:

| Username | Password |
|---|---|
| `admin` | `admin123` |

**Change this password** after the first launch: log in as admin, open **Admin**, type `admin` in the target box, enter a new password, and click **Reset Password**.

Admin rules built into the database layer:
- You cannot demote or delete your own account.
- Guest accounts cannot be edited or deleted.
- A user with saved matches cannot be deleted (delete their matches first).
- Every admin action is written to `AdminLog`.

CSV exports are saved to the game's `persistentDataPath` and the full path is shown in the panel.

## Building the game

1. **File > Build Settings**: make sure both scenes are listed, with `MainMenu` at index 0.
2. Platform: **PC, Mac & Linux Standalone**, Target: **Windows**, Architecture: **x86_64**.
3. Click **Build** and choose an empty folder.
4. Distribute the **entire output folder**, not just the `.exe`.

To put it on a DVD, burn the whole folder as a data disc. For best loading speed, players should copy the folder to their hard drive and run the `.exe` from there. The other PC does not need Unity installed.

> WebGL is **not supported**: it cannot use `sqlite3.dll` or write the database file.

## Project structure

```
Assets/
├── Audio/              Music and gun sound
├── Animations/         Soldier animations and Animator controller
├── Plugins/            Mono.Data.Sqlite.dll, x86_64/sqlite3.dll
├── Prefabs/            Bullets, players, floors
├── Scenes/             MainMenu, GameScene
├── Scripts/
│   ├── MainMenu/       MenuManager, PlayerSession, SaveSystem, AdminPanel
│   ├── Database.cs     SQLite access: auth, matches, reports, admin
│   ├── GameManager.cs  Timer, scoring, win/lose, saving matches
│   ├── Player1.cs      Movement, jumping, aiming (used for both players)
│   ├── WeaponSystem.cs Shooting, bullet types, bouncy ammo, shot sound
│   ├── PlayerHealth.cs Health, death animation, respawn, healing
│   ├── HomeHealth.cs   Destructible home
│   ├── Bullet.cs / ReturnBullet.cs
│   ├── HealZone.cs     Healing platforms
│   ├── Arena.cs        Out-of-bounds handling
│   ├── PauseMenu.cs / HowToPlay.cs
│   ├── MusicPlayer.cs / LetterboxCamera.cs
│   └── PlayerStats.cs
└── StreamingAssets/    game.db (empty template)
```

## Setting up a player in the Inspector

Both players use the same scripts with different Inspector values:

- **Player1** component: movement keys, aim switch key, enemy target, enemy home target, gun transform
- **WeaponSystem**: shoot key, bullet switch key, bullet prefabs, fire point, shot sound
- **PlayerHealth**: health bar image, spawn point, respawn time
- **Tags and layers**: players tagged `Player`, bullets tagged `Bullet`, normal floors on the layer used by the players' Ground Mask
- Rigidbody constraints: freeze rotation X/Y/Z and position Z

Healing platforms use two colliders: a solid one to stand on, and a child trigger with the `HealZone` script.

## Known limitations

- Local multiplayer only (same computer, one keyboard)
- Windows only
- Each PC has its own database, so records are not shared between machines
- The settings screen is a placeholder
- Matches that are abandoned through the pause menu are not saved

## ScreenShots

![GamePlay](Defend-of-Home/screenshots/Gameplay.png)
![GamePlay](Defend-of-Home/screenshots/Gameplay1.png)
![Auth](Defend-of-Home/screenshots/Auth.png)
![Login](Defend-of-Home/screenshots/Login.png)
![MainMenu](Defend-of-Home/screenshots/MainMenu.png)


## Roadmap ideas

- Volume settings
- Gamepad support
- Saving abandoned matches (`end_reason = 'Quit'` is already supported by the schema)
- Online play

## Credits

- Built with [Unity](https://unity.com/) and [SQLite](https://www.sqlite.org/)
