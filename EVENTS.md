# Analytics Events

| Event | When it's sent | Parameters (type) | Question it answers |
|---|---|---|---|
| `game_started` | Startup finishes, before the first scene opens | none | How opened the game in the first place? |
| `level_started` | A level starts | `level_id` (String) | Which levels have players reached? |
| `coin_collected` | Once per level visit, with the total coins earned | `level_id` (String), `amount` (Integer) | What is the earning rate for certain levels?  |
| `level_ended` | The player leaves a level (not necessarily a win) | `level_id` (String), `time_sec` (Integer) | How long do players stay in each level? |
| `skin_bought` | A skin purchase succeeds | `skin_id` (String), `price` (Integer) | What skins are being bought?  |
| `config_assigned` | After a successful Remote Config fetch | `assignment_id` (String), `coin_value` (Integer) | Which coin value did the player get? |

## Funnel

`game_started` → `level_started` → `coin_collected` → `level_ended` → `skin_bought`

![Screenshot](./Capture/EventCapture.png)