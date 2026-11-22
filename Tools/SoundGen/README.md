# SoundGen

Synthesises every sound effect in the game. No dependencies beyond Python 3.

```
python -I synth.py              # all sounds -> Assets/Resources/Sfx/*.wav
python -I synth.py pick build   # just those
```

Unity reimports the files when the Editor regains focus. To audition one without
playing a game, select it in the Project window and press play in the Inspector.

## Where each sound plays

| file | when | triggered from |
|---|---|---|
| `click` | any UI button | `Sfx` (pointer on a Button, except hand cards) |
| `hover` | a hand card under the pointer | `Card.OnPointerEnter` |
| `pick` / `unpick` | a card picked / released | `Card.OnCardClicked` |
| `deny` | a pick refused (quota full) | `Card.OnCardClicked` |
| `imp_land` | an imp lands after its drop | `ImpSpawner` drop-in |
| `build` | any building placed (any player) | `CityPlacedEvent` |
| `timer_tick` / `timer_last` | last 5 seconds of a timer, if you still have to act | `ModernDraftHUD` |
| `focus` / `unfocus` | the board dims for a selection / comes back | `BoardFocus` |
| `domain` | each domain lit in the scoring reveal | `ScoringReveal` |
| `score_tick` | each number while a total counts up (pitch rises) | `ScoringReveal` |
| `total` | a player's round total | `ScoringReveal` |
| `phase` | a new phase starts | `GamePhaseChangedEvent` |

## Versions

- **v1** (current): pitched oscillators with noise transients.
- **v2** (2026-11-21, commit 7279e79): textures only - grains, struck resonators
  and filter sweeps; card hover as parchment over sand. Tried after "too
  synth-like" feedback, then rolled back: Aleksa preferred v1. Still in git
  history if any single sound from it is wanted back.

## Tuning

- **Loudness per sound** and how much its pitch wanders: `Levels` in
  `Assets/_Project/Scripts/Audio/Sfx.cs`. Change those first; no regeneration needed.
- **The sound itself:** its recipe in `synth.py`. Each recipe is a few layers
  (a click or noise burst for the attack, a pitched body, sometimes a ring) with
  a comment saying what it is for.
- Every file is normalised to the same peak; the game sets the real loudness.
- Every file is padded with silence to at least 0.2 s (`MIN_SECONDS`). Web builds
  re-encode clips to AAC, and a clip shorter than the encoder's ~48 ms priming
  delay cannot be decoded by iOS Safari: "EncodingError: Decoding failed", which
  stops the whole game. The 30 ms hover did exactly that on the first card tap
  (2026-11-22). Never remove the padding to make a sound "shorter" - shorten the
  sound inside the file instead.
