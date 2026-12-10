# ZENN

**Creator:** Denis Beigel
**Course:** Mobile Game Development, Shenkar

## The game in one sentence
A game about balancing a sphere, reaching new checkpoints, solving puzzles and learning.

## How to open and build
1. Open the project in Unity 6.3 LTS (the exact version is on Moodle).
2. File → Build Profiles → Android → Switch Platform.
3. Build and run on an Android phone.

## Repo map
| File | What it is |
| --- | --- |
| `pitch.md` | One-page pitch of the game |
| `DECISIONS.md` | Every real decision the team made, and why |
| `AGENTS.md` | Context for AI coding tools: architecture, rules, conventions |

## [Sign-in video](https://drive.google.com/file/d/1utM6AoXiDXCoMzAFK74b__POFrJfMU1X/view?usp=sharing)

## [Economy Sheet] (https://drive.google.com/file/d/1IIO-b_gUCidCg61tzxuKZQK8HiZDWh1O/view?usp=drive_link)(https://docs.google.com/spreadsheets/d/1DFOGEY0ifWaOOnA-MT4yX1wulgpNuaUa9n-Al56pKuM/edit?usp=sharing)
For context, the upgrades are incremental handeling, friction and responsivness of the sphere, that why they are relativly cheap.
This Economy sheet is the first draft for it, expected to change...

## Data flow v2
### 1. Saving: from a player action to the cloud

```mermaid
flowchart TD
    subgraph PHONE["PHONE: always works, online or not"]
        A["1. Player action<br/>buys a skin, picks up a coin"]
        B["2. WalletService / SkinService<br/>keys: wallet_coins, skin_service_state_v1"]
        C["3. Services.Save.SetString()<br/>CloudSaveService"]
        D[("4. Local save<br/>PlayerPrefsSaveService<br/>instant")]
        E["5. Pending flag set<br/>cloudsync.pending"]
        A --> B --> C
        C --> D
        C --> E
    end

    E --> F["6. Checkpoint reached<br/>purchase, app paused or quit,<br/>scene unload, startup"]
    F --> G["7. CloudSyncTrigger.RequestPush()<br/>CloudSaveService.PushAsync()"]
    G --> H{"8. Signed in?<br/>UgsAccountService"}
    H -->|"no, offline"| X1["Skipped: stays pending,<br/>retried at the next checkpoint"]
    H -->|yes| I{"9. Local data owned by<br/>this PlayerId?"}
    I -->|no| X2["Blocked until the next startup pull"]
    I -->|yes| J["10. Read the cloud copy<br/>CloudSaveClient.FetchAsync()"]
    J -->|"network error"| X3["Push failed: stays pending"]
    J --> K{"11. Cloud ProgressScore higher?<br/>skins first, then coins"}
    K -->|yes| X4["Held back: the cloud save<br/>wins at the next startup"]
    K -->|no| L["12. Write the whole save<br/>CloudSaveClient.SaveAsync()"]
    L -->|"network error"| X3
    L --> M[("Unity Cloud Save<br/>environment: development<br/>player: PlayerId<br/>key: progress")]
    M --> N["13. Pending flag cleared"]

    classDef fail fill:#fde8e6,stroke:#d9534f,color:#7a1f1a
    classDef store fill:#e3f2fd,stroke:#1e88e5
    class X1,X2,X3,X4 fail
    class D,M store
```

### 2. Startup: sign-in, pull, and which save wins

```mermaid
flowchart TD
    S1["Bootstrap (first scene)"] --> S2["UgsAccountService.StartAsync()<br/>InitializeAsync, environment: development"]
    S2 --> S3{"Network?"}
    S3 -->|"no, or 10 s timeout"| O1["Offline: no sign-in<br/>Player ID shows not signed in<br/>asset config values are used"]
    S3 -->|yes| S4["SignInAnonymouslyAsync()<br/>session token kept in PlayerPrefs<br/>same PlayerId on every launch"]
    S4 --> S5["Started together:<br/>CloudSaveService.PullAsync()<br/>UgsRemoteConfigService.FetchAsync()"]
    S5 --> S6{"Which save wins?"}
    S6 -->|"player has no cloud save yet"| W1["Local save stays,<br/>the next push creates the cloud save"]
    S6 -->|"first sync for this player<br/>fresh install or account switch"| W2["Cloud save replaces the local save"]
    S6 -->|"same player<br/>compare ProgressScore"| W3["More skins wins, then more coins.<br/>The whole save wins. Tie: local stays"]
    W1 --> S7
    W2 --> S7
    W3 --> S7
    O1 --> S7
    S7["Services Load():<br/>WalletService, SkinService, SettingsService<br/>Remote Config values: starting_coins, coin_value, skin_prices"] --> S8["Home screen"]

    classDef fail fill:#fde8e6,stroke:#d9534f,color:#7a1f1a
    class O1 fail
```

### 3. Accounts: getting the same player back on a new phone

```mermaid
flowchart LR
    G1["Guest player<br/>PlayerId X"] -->|"Save my progress<br/>AddUsernamePasswordAsync"| G2["Same PlayerId X<br/>now with username and password"]
    G2 --> G3["Reinstall, new phone or wipe<br/>the session token is gone"]
    G3 --> G4["New guest player<br/>PlayerId Y, empty save"]
    G4 -->|"I have an account<br/>SignOut, then<br/>SignInWithUsernamePasswordAsync"| G5["PlayerId X again"]
    G4 -->|"wrong password or no network"| G6["Message shown,<br/>still guest Y"]
    G5 --> G7["PullAsync: first sync for this player,<br/>the cloud save wins"]
    G7 --> G8["Services.ReloadSavedData()<br/>coins and skins are back"]

    classDef fail fill:#fde8e6,stroke:#d9534f,color:#7a1f1a
    class G6 fail
```