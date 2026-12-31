# Decision log

Add an entry every time the team makes a real choice: a tool, a design, a trade-off.
About 1–2 entries a week. Newest at the top. Write the reasoning yourselves; AI may fix the wording.

## Template
```
## YYYY-MM-DD — [The decision, in a few words]
Options: [A] / [B] / [C]
Chose: [what] — [why]
AI: [what the AI suggested, and what you did with it — or "not used"]
Who: [name(s)]
```

## Example
```
## 2026-11-20 — Save progress locally first
Options: PlayerPrefs / JSON file / Cloud Save
Chose: JSON file now, Cloud Save later
Why: works offline, easy to move later
AI: suggested a SQLite database — rejected, too heavy for one save file
Who: Yuval
```

---
## 2026-11-3 — A choice of game type
```
Options: Any card game / Hord Survival / Balancing act
Chose: Balancing act was chosen — this due to both curiosity to explore physics based movement, and an understanding that physicality in video games is an addictive element, even in mobile games... 
Who: Denis Beigel
```

## 2026-11-19 — Additional service to be added to the game
```
Options: PointTracker / SoundService / SettingService
Chose: SettingService - A simple toggle would be something relatively easy to implement in addition to the connection it already has to the save service which needs to exist for the setting's state to be remembered... 
Who: Denis Beigel
```

## 2026-11-26 — Economy numbers
```
Options: Large values / Small values
Chose: Small - The choice was more in tune with the feel of the game, a simpler experience without numbers reaching astronomical numbers, as you need to physically collect coins in the level... This is just the start tho, the more complete echo sheet will have the speed at which you finish a level accounted for once gameplay is more nailed down (handling, speeds and the like)
Who: Denis Beigel
```

## 2026-11-26 — Framerate
```
Options: 30 / 60
Chose: 60 (with an option to toggle to 30 for older phone, ideally we should do this automatically based on specs from the phone itself) - a puzzle physics game is meant to be pleasing for the eyes, smooth and responsive 30 FPS would clash with that goal. But support for it should not be neglected! In the future we should find a way to know if a phone can support 60 FPS or not, using external tools like a list online or something a kin to a short benchmark that happens without the player's knowledge!
Who: Denis Beigel
```

## 2026-12-10 — Save conflict
```
Options: Cloud takes precedent, Local takes precedent, Most progress.
Chose: Most progress - Regardless of game it's always best to have the conflict resolved by taking the most up to data save the player has. Handy for offline play as that's something we definitely want to support!
The method by which we measure this twofold, skins owned and then the number of coins you have, added together we get the a consistent way to gage the players progress before getting into the levels they have completed and the checkpoints they reached.
Who: Denis Beigel
```

## 2026-12-16 — Override
```
Options: Skin prices / coin_value
Chose: Both aim to test economics but ultimately chose coin_value as it will also help in test the amount of coins you get per collection as I build out more of the game's mechanics.
Who: Denis Beigel
```

## 2026-12-25: Where the rewarded ad sits
```
Options: HomeScreen / ShopScreen
Chosen: The shop is where players will spend most of their coins so if they are short on a few coins they can simply watch an ad to have enough.
Who: Denis Beigel
```

## 2026-12-31: Reminder
```
Options: Remind how many days it's been since last opening the app/ Remind that you have uncollected coins from a level
Chosen: Ultimately the game is about exploration and that is the main incentive for players to come back. The remind repeats each day but can be delayed for 3 days when prompted if the player wants to get reminders or not.
Who: Denis Beigel
```