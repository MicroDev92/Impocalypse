# Impocalypse Roadmap

> **Lost or unfocused? Find the first unchecked box. That's the work.**
> Order inside a milestone is flexible; milestones are roughly sequential.

---

## North Star

**1.0 = a 2–4 player online multiplayer game with the complete ruleset, themed
art, sound, and a stable lobby — released on Steam.**

Explicitly *not* in 1.0: bots/single-player, mobile, extra game modes, ranked
anything. Those live in the Parking Lot until after launch.

---

## ✅ Done (the foundation)

- [x] Complete ruleset: draft, construction, all card types (territories,
      citadels, farms, luxury farms, bazaars, warcamps, hellgates, provisions,
      pacts), fief scoring (Str × Wealth), 4-round game with winner
- [x] Online multiplayer: full state sync, shared map seed, verified 2-player
      playtest (identical boards, identical winner)
- [x] The great renaming: GameLexicon, Souls/Infamy/Styx/Charwood/Bloodroot,
      Citadel/Hellgate/Warcamp/Bazaar, Domains, Pacts
- [x] Art pass — tiles: vibrant cartoon-hell tileset, clustering + companion
      rule terrain generation, coal frame (prefab-ized), highlight overlay
- [x] Art pass — cards: hellish frame, anchored layout, Luckiest Guy font
- [x] Art pass — imps & buildings: markers for every structure, hellgate
      portals on both endpoints, imps step aside for buildings
- [x] Phase timers: draft 45 s/hand (random auto-pick), build 90 s,
      master-authoritative, top-bar countdown
- [x] Art pass — UI theme: 9-sliced panels/buttons, resource + stat icons,
      display font, dark background, larger board

---

## ✅ Milestone A — Art Pass Foundations (complete)

*The board's remaining visual work moved to Milestone D, deliberately — see
there for why.*

- [x] **A1. UI theme slice**
  - Panel / button / icon art, 9-sliced; `UITheme` central lookup with graceful
    fallback; generator commands apply it automatically
  - Display font on headings (≥16px), clean font for dense text
  - Dark background, camera framing widened, board enlarged
  - *Residual (judge during a real multiplayer session, not solo):* sidebar
    width + frame thickness, whether the stone frames earn their space

- [x] **A2. GameScene UX iteration**
  *Layout and clarity, not decoration. Ordered by value-per-effort.*
  - [x] **Hand: fan → flat row.** Evenly spaced, auto-shrinks to fit, bottom
        aligned, strict draw order. Retired the burying/clipping bug class.
  - [x] **Card thumbnails** — territory cards draw their own tile's sprite;
        others use a shared `CardArtSet` (hand + construction buttons).
        Labels are captions only now; rules moved to the inspector.
  - [x] **Pick counter** in the top bar, beside the phase and countdown.
  - [x] **Explicit Confirm Picks** — plus one-click pick/release, dimmed
        unavailable cards, and a shake on refused clicks.
  - [x] **Phase legend** — **CLOSED, not needed.** Playtest 1 was the test this
        was waiting on: nobody was confused about phases. What testers actually
        lost track of was *what they had drafted* — a different problem, now C-e.
  - [x] *Polish tail* — **answered by playtest 1**, and both halves moved to
        Milestone C rather than staying conditional here: construction reusing
        the draft's affordances is C-h, richer inspector is C-e.
  - [x] **Inspector shows cards too** — hovering a card fills the right panel
        with its name, art and full rules. Cards in hand are too small to carry
        an explanation, so this is where "what does a Hellgate do?" is answered;
        it also gives the mostly-empty right sidebar a job during the draft.
  - [x] **Richer tile inspector** — moved to C-e, where the playtest evidence for
        it lives. Not open work here.
  - [x] **Domains list** — live in the left sidebar, showing the real maths
        ("9 tiles · Str 0 × Wealth 3 = 0"), so a domain scoring nothing for
        want of a citadel is obvious while you play.

> **Mockup discipline:** reference mockups are cheap, implementations are not.
> Take the *decisions* (flat row, thumbnails, pick counter, legend); don't
> chase pixel-perfect panel ornamentation.

## ✅ Milestone B — Playtest-Ready Plumbing (complete)

> **DONE 2026-10-20, bar the optional B2.4.** The game is live on an itch.io
> draft page and playable in a browser by anyone with the secret URL. It has a
> lobby, three ways in, it survives a disconnect, and it has been played start
> to finish over a network twice.
>
> Milestone C opened early on purpose, not by drift: playtest 1 surfaced two bugs
> (C-a, C-b) that let a timer take a player's decision away, and shipping a
> friend playtest with those in would have wasted the playtest. Those plus
> C-c/C-d/C-f/C-h are fixed; **C-e and C-g deliberately wait for playtest 2**.
>
> **The open question is no longer technical.** It is whether the loop is fun,
> and only a 3–4 player session answers it — every game so far has been 2-player,
> which is the count where a Bunny-Kingdom-style draft is weakest. That same
> session decides the design debate in Milestone F's notes: whether the game
> needs mechanics (corruption, souls-as-currency) or just presentation (D3/D6).
> Do not build either until it has been played.

> Nothing visual happens until this milestone is done. The board's remaining
> art (Milestone D) is real work with real value — it is deliberately parked,
> not forgotten.

- [x] **B1. Disconnect handling** — `4568eea`, verified both directions with two
      instances. `DisconnectWatcher` ends the game naming who dropped; the
      results panel shows the reason instead of a winner and hides Play Again.
      Found on the way: the bug was worse than a missing message — phase
      timers are master-authoritative, so a **master** dropping mid-phase left
      nobody to end the phase and the game hung permanently. Sends no network
      message by design: Photon tells every remaining client directly, which is
      what makes the master-drop case work at all.
- [x] **B2. Minimal lobby** — done bar the optional B2.4. Replaced the hardcoded
      LocalTestRoom.
      *Biggest remaining engineering.*

  **Shape:** `Launcher` becomes the main menu; **`GameRoom` survives** as the
  waiting room. It already does its job and its join-refresh bug was just fixed
  — the scene split matches the actual states, so don't merge them.

  - [x] **B2.1 Split connect from join** — `523c6e7`. `OnConnectedToMaster` used to
        auto-joins `LocalTestRoom`, which is the whole problem. Connect on
        launch; join only on player action. Adds `CreateRoom` / `JoinRoom` /
        `LeaveRoom` / `SetRoomOpen` to `INetworkService` (+ MockNetworkService).
        Room-code generator with collision retry via `OnCreateRoomFailed`.
        Everyone loads GameRoom on join, not just the master.
  - [x] **B2.2 Main menu UI** — `1c5978a`, layout tuned in `86e1414`/`520fb5f`.
        Verified with all five checks: connect, bad code refused, Quick Play pair,
        Create-then-Join by code, and a started game refusing a late joiner with
        "That game has already started" — which proved the closed-room guard
        properly, since a code gets an explicit refusal where Quick Play could
        only wander off into a new room.
        Built by an editor command like the other UI
        (`Editor/GameSceneUISetup.cs` pattern). Three ways in:
        - **Quick Play** — `JoinRandomRoom`, create one on failure. The best
          playtest tool available: "everyone click Quick Play at 8pm" beats
          coordinating codes. Doubles as the one-click editor path, which
          solo testing needs constantly.
        - **Create Game** — private room, code shown to read out.
        - **Join Game** — code entry.

        **Public vs private is one flag:** Quick Play rooms are
        `IsVisible = true` (findable by matchmaking); code rooms are
        `IsVisible = false`. Every room gets a code either way, so a Quick Play
        host can still invite by code. Composes with B2.3: rooms closed on Start
        are skipped by random matchmaking for free.

        **Name field lives HERE, not in Options.** It persists to the existing
        `nickname` PlayerPrefs key. Buried in a settings screen nobody touches
        it, and a playtest of four `Player_1234`s defeats the point of B2.
  - [x] **B2.3 GameRoom updates** — `512b7e6`, Leave button verified in the scene.
        Show the room code big (the host reads it
        out); Leave button back to the menu; **master sets `IsOpen = false` on
        Start**, which kills the whole class of "late joiner dragged into a game
        in progress with no state".
  - [ ] **B2.4 Fresh seed on Play Again** *(optional — ship without it if
        it fights back)*. A new room gets a new seed for free, since the seed is
        baked at creation. Only replaying inside the same room repeats the map.
        Fix: master sets `mapSeed`, waits for `OnRoomPropertiesUpdate`, THEN
        calls LoadScene. Ordering is guaranteed because PUN implements
        `AutomaticallySyncScene` as a room property too, so clients receive the
        seed before the scene switch.

  > **Options screen: deliberately deferred, reserve the button's slot.**
  > Nothing real goes in it yet — volume has no audio until D6, and
  > resolution/fullscreen are marginal on desktop and ignored on WebGL. It earns
  > its place the moment sound lands. The name field is NOT a reason to build it
  > (see B2.2).
  >
  > **Room codes: 4 characters, alphabet excluding I, O, 0 and 1.** Codes get
  > read aloud over Discord. Normalise input to uppercase — Photon room names
  > are case-sensitive, players won't be.
  >
  > **Don't set room properties after creation and then load a scene.** The seed
  > desync in the first 2-player playtest was exactly this race. Bake at
  > creation, or confirm via callback before loading (B2.4).
- [x] ~~**B3a. Remote smoke test**~~ — build sent to a friend, ran
      out-of-the-box on his machine; 1 full round played over the internet
      with territories, scores and board state in sync on both ends.
      Found + fixed: lobby list didn't refresh for players already waiting.
- [x] **B3b. Full remote regression** — **PASSED, 2026-08-15.** Two complete
      4-round 2-player games over the network (editor + standalone on a second
      machine). Scoring, parchments and winner determination all ran and agreed.
      This was the project's biggest unknown: before it, only round 1 had ever
      run remotely. It is now the best-tested path in the game rather than the
      worst. The seven issues it surfaced are C-a…C-h — all on top of a game
      that plays start to finish.
- [x] **B4.** `ca9b494`. **"Which one am I?" — marked the local player, then deleted
      CurrentTurnPanel.** The local card is suffixed "(you)"; the panel is gone from
      both builders. **One step left in Unity:** the live GameScene still has the
      old panel object, so delete `CurrentTurnPanel` under `LeftSidebar` by hand
      (or re-run the sidebar generator) and stretch `PlayerListContainer` to fill.
      Before B5, not after: four friends with similar names
      need to find themselves on screen, and right now nothing in the player
      list says which card is yours.

      The panel is mislabelled rather than merely redundant. `UpdateCurrentTurn`
      (`PlayerSidebar.cs:215`) calls `GetLocalPlayer()`, so it always shows YOU
      and never points at another player — it cannot, because a simultaneous
      draft has no turns to indicate. Its other content is covered twice over:
      `PickPromptUI` says "Pick 2 cards — Selected 1/2" with the Confirm button
      during Draft, and the phase banner already reads DRAFT PHASE /
      CONSTRUCTION.

      **Order matters: add the marking first, delete second.** `PlayerCardUI` has
      no local-player marking of any kind — the colour bars separate players from
      each other but not you from them. Delete the panel first and there is
      briefly no way to identify yourself at all. A "(you)" suffix or a brighter
      card frame is enough.

      Touches: `PlayerCardUI.cs`, `PlayerSidebar.cs` (the `currentTurnPanel`
      field and `UpdateCurrentTurn`), and `GameSceneUISetup.cs` in **two** places
      — the panel is built at both `:118` and `:385`.

      **Scope guard:** the minimal version only. Restyling the sidebar around the
      ~90px this frees up is Milestone D — that drift is exactly what parking
      visual work was meant to prevent.
- [x] **B5. WebGL build → itch.io** — **DONE 2026-10-20. The game is playable
      in a browser by anyone with the link.** 🎉

  Settings (`9aa53e5`): `FixedRegion: eu` so every build type lands in the same
  region — a release build picks region by ping while a dev build pins to the dev
  region, so without this a release build and the editor could sit in different
  regions and never see each other's rooms, with no error anywhere. Plus
  Decompression Fallback, so the build loads regardless of how itch serves Brotli.

  Build: release, not development (`9076f6d`) — **38.5 MB vs 155.9 MB** for the
  dev build, and no watermark.

  **Custom WebGL template** (`347e7c4`), because neither stock one works in an
  itch embed: Default resizes correctly but ships a fullscreen button that does
  nothing inside an iframe, and Minimal has clean chrome but hardcodes the canvas
  in pixels, so fullscreen left the game at 960x600 surrounded by black.
  `Assets/WebGLTemplates/Impocalypse` is Minimal with a viewport-filling canvas.

  Verified before it was assumed: WebGLSupport installed, all three scenes in
  Build Settings with Launcher first, no threading anywhere in project code, and
  PUN2 forcing `WebSocketSecure` on WebGL at `LoadBalancingClient.cs:839`/`:1236`
  — so the `Protocol: 0` (UDP) setting is overridden at connect time.

  **Packaging gotcha worth keeping:** zip with `tar`, not PowerShell 5.1's
  `Compress-Archive`, which writes Windows backslash separators. itch unzips on
  Linux, so those land as flat files literally named `Build\...`, `index.html`
  finds nothing, and you get a blank page indistinguishable from a broken game.

## Milestone C — Hardening & Balance (playtest-driven)

> **Next action: send the itch link to 3 friends and watch a 4-player game.**
> Everything else here is downstream of what that session shows.

### Found in playtest 1 (2 players, 2 full games, 2026-08-15)

Two complete 4-round games over the network. Scoring, parchments and winner
determination all worked. Everything below is on top of a working game.

**The picks cluster — a player's decision can be taken from them. Fix first.**

- [x] **C-a.** `726fc26`. **Pick timer discarded your selection and picked at random.** Select two
      cards, let the timer run out, and `AutoPickForMissingPlayers`
      (`DraftService.cs:314`) submits two *random* cards instead of the two you
      chose. Not a bug in that method: selection is client-side, so the master
      genuinely does not know what you highlighted — it only knows what was
      submitted. Fix belongs on the client: auto-submit the current selection
      shortly before the master's deadline. Late submissions are already handled
      (`DraftService.cs:678`), so beating the deadline by a second is safe.
- [x] **C-b.** `726fc26`, fixed structurally — needs confirming in playtest 2 that
      it never recurs. **Confirm sometimes unavailable on the standalone build.**
      Intermittent, so it needs a repro before a fix. Two candidates: the button
      is driven by `PickSelectionChangedEvent`, and a `CardsDealtEvent` arriving
      after a selection resets it to non-interactable (`PickPromptUI.Refresh`);
      or `_selection` fails its ServiceLocator lookup. Instrument both before
      changing anything. Compounds C-a: no confirm means the timer robs you.

**Draft feedback**

- [x] **C-c.** `c806f7d`. **Cards stayed interactive after picks were confirmed.** Covers both
      "I can unselect after confirming" and "hovering other cards shrinks them".
      The *model* is already correct — `SubmitPicks` calls `LockSelections` and
      `OnCardUnconfirmed` honours it, which is why the right cards still get
      played. It is the view that ignores `SelectionsLocked`. One root cause,
      both symptoms.
- [x] **C-d.** `c806f7d`. **Board highlight survived the timer.** Hover a territory card, let
      the timer elapse; the board highlight stays lit after random picks land.
      Draft-phase-end needs to clear hover state.
- [ ] **C-e. Drafted cards are invisible until they matter.** A drafted building
      cannot be seen until the Build phase and a pact not until it reaches the
      pacts panel, so players lose track of what they took. Provisions do show in
      the top bar but testers did not notice it — wants a highlight *in addition
      to* the bar. Feature, not a defect.

- [x] **C-h.** `c806f7d`. **Construction phase: no card hover, and a sidebar showing stale
      draft info.** Two causes, and they suggest one rule that also settles C-c
      and C-d.

      *No hover:* `Card.OnPointerEnter` (`Card.cs:232`) is wrapped in
      `if (!_isDisabled)`, so a disabled card publishes no `CardInspectedEvent`,
      gets no scale and lights no tile. This directly contradicts the tooltip on
      the field above it (`Card.cs:34`): "Dimmed but still hoverable - you still
      need to read them to decide whether to swap a pick." The intent was right;
      the code never matched it. Hits the draft too — once your quota is full,
      the remaining cards become unreadable.

      *Stale sidebar:* `TileInfoPanel` subscribes to tile and card events but not
      to `GamePhaseChangedEvent`, so the last `CardInspectedEvent` of the draft
      simply stays on screen through Construction. Actively misinforming rather
      than merely empty.

      **The rule to apply across all of these:** *reading a card is always
      allowed; changing your picks is allowed only before you confirm.* Hover,
      inspector and tile highlight are information and should never be gated on
      pick state — selection and the pick affordance are the only things that
      lock. That resolves C-c (cards must stop being selectable after confirm,
      but stay readable), C-d (hover-derived state needs tearing down at phase
      end) and both halves of C-h without any of them contradicting each other.

- [x] **C-i.** `pending`. **First and last hand cards slid under the sidebars.** Seen in the
      deployed build, 2026-10-20. Caused by the sidebar widening in `df8ca70`:
      `CardFanLayout.maxFanWidth` is **1350**, which fitted the old 280px
      sidebars (clear span 1360) and does not fit the new 380px ones (clear span
      **1160**). Overruns ~95px each side, which is what the screenshot shows.

      One serialised value, not a layout problem: set `maxFanWidth` to ~1120 on
      the CardFanLayout component (1160 minus a little margin). Worth also
      deriving it from the sidebar width rather than hardcoding, so the next
      sidebar change does not silently reintroduce this.

- [x] **C-j.** `pending`. **Main Menu from the results screen left the menu dead.**
      Found 2026-10-24 in the deployed build. `GameOverState.ReturnToMenu` called
      `Disconnect()` rather than `LeaveRoom()`, dropping the Photon connection;
      `NetworkService` is DontDestroyOnLoad, so its `Start()` - the only caller of
      `Connect()` - never ran again, and every menu button is gated on
      `IsConnected`. The only recovery was reloading the page.

      Fixed in two places: returning to the menu now leaves the room instead of the
      server, and the menu reconnects once if it arrives disconnected, so an
      ordinary network blip is survivable rather than terminal.

**Results screen**

- [x] **C-f.** `7e041d3`. **GameOver score panels overlapped.** Both players' entries rendered on top
      of each other (see playtest screenshot: "Andjela" legible through
      "Aleksa"). Suspect `ScoreContainer`'s VerticalLayoutGroup runs with
      `childControlHeight = false` (`GameSceneUISetup.cs:905`) while entries grow
      with their fief detail lines, so tall entries overlap the next.
- [ ] **C-g. Breakdown reads as if scoring is broken — it is not.** The panel
      shows the **final round's** fief breakdown next to a **cumulative** total,
      unlabelled: "Domain 1 = 24, Domain 2 = 1" beside "58 Infamy". Verified
      correct — `ScoringState.CalculateScores` scores the whole board every
      round and `GameManager.AddRoundScores` accumulates, so a round-1 citadel
      does score in all four rounds. Only the labelling misleads.

- [ ] Fix what friends find (this list writes itself)
- [ ] **Camp priority resolution** (lowest number wins simultaneous claims —
      currently first-come at master). **Promoted by Milestone F**: first-come
      at master means the host wins ties, since their claim carries no network
      latency. A wrinkle between friends; a fairness defect in a ranked game.
      Cheaper to fix now than to invalidate results over later.
- [ ] Balance tuning: Cluster Strength, timer durations, terrain quotas
- [ ] 3–4 player games verified
- [ ] Photon capacity check (free tier = 20 CCU; fine through here)

## Milestone C2 — Readability & Feedback (planned 2026-11-14) ← **YOU ARE HERE**

> **Bookmark 2026-12-12 (end of session) - start here next time.**
> **NEXT: Ashlands art with the props painted IN (planned, not started).** Props as
> separate sprites were tried and removed (they read as stickers: heavy ink outline,
> upright side view on top-down ground, no contact with the ground). Plan, in
> Tools/ArtGen/tiles.js (paintAshlands):
> - Top-down only (Ashlands rotates 90 deg and mirrors): bones lying flat, horn lying
>   flat, thorny roots spreading from a crack instead of an upright shrub.
> - Drawn like the existing stones: outline in the crack colour, not INK; colours
>   pulled toward ash (dusty bone, not white).
> - Half buried (an ash lip over part of a bone, ribs rising out of the ground) and
>   tied to the cracks (roots grow out of one, a bone lies on its edge).
> - Low contrast: at 22-61 px the tile must still read as empty Ashlands.
> - 6 variants instead of 4: two bare (today's a and d) + four with one motif each
>   (half-buried ribcage; horn + scattered bones; thorn roots from a crack; a claw
>   print). Motifs off-centre (Altars and buildings cover the middle).
> - No embers: orange glow on Ashlands would read as Cinders.
> Steps: (1) comparison sheet in ArtGen - current vs new at 1024 / 61 / 22 px + mock
> board -> Aleksa picks; (2) export, copy to Assets/Art/Tiles, add the variants to
> GridGenerator.ashlandsVariants (scene), Editor screenshot.
> Deployed 2026-12-12: everything up to the props removal (394a147).
>
> **Bookmark 2026-12-12 (mid-session).**
> Since 2026-12-04, all committed locally and on Vercel (v0.7 · 2026-12-06 14:14):
> the Seven Sins (a2c2366); small things (bcc82a6): invite links (?room=CODE, lobby
> button "COPY LINK"), version + build date bottom-left in the menu (BuildInfoWriter),
> any-Altar "Wealth only" text + "Altar (any): X" on the tile, Options hidden;
> fix 0de9a84: final scoring hung when someone held Covet (GetPlayerIds shared one
> list that Covet refilled mid-iteration; ScoringState now also ends the game if
> scoring throws).
> Playtest 4 (Aleksa + wife): found the Covet hang; her verdict: **"too much like Bunny
> Kingdom"** - see the four directions under step 13. Not chosen yet; ask her WHAT
> reminded her (draft, coordinate grid, Strength x Wealth scoring, or the look).
> Still unverified in a real game: Hoard, Raider, Lust, Covet with 3+ players,
> multiplayer score agreement, invite links on a phone, Provisions over the network.
> **NEXT (decided 2026-12-12):** only work that survives any step-13 direction -
> Milestone D cheap tier (D1 shadows + owner rings, then a Styx animation), then
> rejoin after a dropped connection. Bots wait until step 13 is decided.
> Done 2026-12-12: D1 (owner rings, building shadows); Styx comes alive (StyxCurrent:
> drifting souls + ripples, own System.Random so the shared board seed is untouched).
> Lobby rejoin (2026-12-12, Aleksa: the host leaves the browser to send the link and
> the room dies): PlayerTtl + EmptyRoomTtl 5 min, a drop in the lobby scene auto-runs
> ReconnectAndRejoin (3 tries) and the original host takes master back; explicit
> leaves are LeaveRoom(false); GetPlayerIds skips inactive players. Tested in the
> Editor with a forced disconnect; NOT yet on a real phone. In-game drops still end
> the game (that is the bigger reconnect job, plan A).
>
> **Bookmark 2026-12-04 (end of session).**
> Playtest 3 (Aleksa + 2 friends, full game) said: too many names, nobody knew what went
> where; too many pacts (a friend scored 182 from pacts alone); drafted buildings vanished
> until the build phase. Answered in two packages, all committed locally (not pushed);
> Vercel has everything up to d5a05fb, the build-bar fixes (d9bd26e) are not deployed yet.
> - **Package 1 - names and art:** resources are Cinders (Cinder Mine), Souls (Styx),
>   Heartbeets (Heartbeet Patch); luxuries Hellfire / Ectoplasm / Bloodwine. Internal ids
>   unchanged (Wood/Carrot/Fish/Special_A-C). New ArtGen tiles + icons (resources.js),
>   thicker outline on icons/buildings (thickenOutline). Card resource bands (Cinders
>   #F07A2A, Souls #3FB79F, Heartbeets #A8264A; a luxury takes its terrain's colour).
> - **Altar / Refinery:** Farm and Bazaar merged into the **Altar** (conjures a resource onto
>   barren ground; the any-resource Altar is the old Bazaar). Refinery = luxury farm, own
>   cauldron art (altar.js). Board markers show a resource badge in the tile corner.
>   Decided: the any-Altar counts toward **Wealth only, not pacts** (unlike Bunny Kingdom).
>   TODO: say so in Card Info, plus "Currently: X" when you click the tile.
> - **Word-free cards (CardFormula):** pacts "+2 / [icon]", Altar "+ [resource]",
>   Refinery "+ [luxury]", Treasure "+N" with its item. Same in hand and build bar.
> - **Package 2 - readability:** left sidebar tabs Pacts | Domains | Buildings with counts
>   (players always on top); new Buildings panel; player cards show "+X" this round; right
>   sidebar tabs Card Info | History; pact hover lights the counted tiles; sidebar rows
>   preview on hover, click pins.
> - **Fixes:** menu clicks while Photon is still connecting are queued (was stuck on
>   "Creating game..."); build bar: selecting a building shows Card Info, second click
>   un-selects; Provisions shows the drawing player a centre banner of what they drew
>   (host + remote via NetworkEventCodes.ProvisionsDrawn); banners queue.
>
> **NEXT: pacts become the Seven Sins (decided 2026-12-04).** Cause of the 182: 28 pacts,
> mostly duplicates that stack (+2,+2,+3 Cinders on 15 tiles = 105) with up to x3 per tile.
> Bunny Kingdom's missions are all unique; ours should be too, and themed. Rules:
> every pact unique, no single pact worth much more than ~20, keep 37 parchments (hand
> size is derived from the deck). The sin is carried by its ICON, no extra colours.
> - Greed: +3 per distinct resource across your domains | Hoard: +6 per luxury
> - Gluttony: +1 per tile in your biggest domain | Insatiable: +12 for 25+ tiles
> - Pride: +4 per Strength-3 citadel | Vanity: +12 if your strongest domain has Str 6+
> - Sloth: +1 per own tile with no resource and no building | Idle Hands: +3 per building
>   never built (watch it: rewards not building)
> - Wrath: +3 per opponent tile you blighted | Raider: +4 per Warcamp tile held at the end
> - Envy: +1 per own tile bordering an opponent | Covet: +6 per opponent you out-tile
>   (watch it: 18 in a 4-player game, favours the leader)
> - Lust: +5 per Hellgate built | Temptation: +3 per domain touching the Styx
> - Themed resource pacts: Ash Eater / Soul Collector / Heart Harvester, +1 per tile
> - Devil's bargains: Blood Contract +18, -3 per domain without a citadel; Soul Mortgage
>   +20, -2 per Souls tile; Infernal Lease +15, -1 per tile outside your biggest domain
> - Fill to 37: 9 Treasures + 5 more Treasures + a third pact for 3 of the sins.
> **Status 2026-12-04 (later): steps 1-2 DONE, in the Editor, not yet on Vercel.** Seals in
> Assets/Resources/Pacts (ArtGen sins.js exportPactArt), PactInfo (names/flavour/rules/
> formula), ParchmentEvaluator (all rules, "Right now", hover tiles), BlightBoard tallies
> Wrath, deck = 14 Treasures + 14 sins + 6 resource pacts + 3 bargains = 37. Pact cards
> are tinted reddish with a cream formula strip. Idle Hands was dropped (opponents'
> unbuilt cards are not known on every client) for Lethargy: +3 per one-tile domain.
> Not checked yet: Hoard/Raider/Lust scoring in a real game, multiplayer agreement.
> Steps: (1) comparison sheet of the sin icons + card mock-ups (ArtGen, started
> 2026-12-04, Tools/ArtGen/sins.js) -> Aleksa approves; (2) scoring rules in
> ParchmentEvaluator (Wrath and Idle Hands need tracking during the game), texts, hover
> highlights; (3) Editor test, build, playtest with the friends and screenshot the final
> scores. After that: tile animations (Styx prototype), Any-Altar texts.

> **Bookmark 2026-11-29 (end of session)**
> Done today, all live at https://impocalypse.vercel.app and in Build/Impocalypse-WebBuild.zip
> for itch (HEAD 0e10799, not pushed):
> - Hosting on Vercel (Tools/Deploy: `python -I Tools/Deploy/deploy.py --prod` after a
>   Unity WebGL build). Brotli served natively. Hobby plan = non-commercial only.
> - Lobby: imp portraits, "PLAYERS 2 / 4", empty seats, COPY code, sound button.
> - Event log: Round dividers fixed (they never showed), Blight casts, round scores.
> - "Your Pacts (Game End)" + How to play says pacts score once, at the end.
> - Treasures as six items and the pact info panel (details below). Aleksa checked the
>   live build: "all looks good".
> Not yet confirmed in a real multiplayer game: Leave game, COPY on iPhone/itch, lobby
> portrait order and round-score lines with 2+ players, Blight between players.
> Next candidates: join links (?room=CODE, now possible on Vercel), main menu art +
> Options + version number, Blight per-imp themes/sounds, step 12 rest of pact review,
> step 10 building animations, step 13 diverge (the Steam blocker - see Milestone E).
>
> **Treasures and pacts 2026-11-29:** the six generic Treasures (+2,2,3,3,4,5) became
> six items, one per value, rarer = worth more: Gold Teeth +1 x2, Spare Ribs +2 x2,
> Charon's Coin +3 x2, Sin Tax +4, Bone China +5, Precious Bane +6 (9 cards, 27 pts,
> avg 3.0). Room made by cutting one +1 pact per common resource (15 -> 12), so the deck
> stays 190/191. Hand size now comes from DraftConfiguration (12/12/10), the deck only
> caps it - the 4-player deck was one card below the jump to 12-card hands. Pact info
> panel: title matches the card, rule first, "Right now: ... = +N" line. Own art per
> Treasure (ArtGen icons.js). Spare names kept for later cards: none left.
>
> **UI pass 2026-11-22** (from a walk through every screen): done - final scores screen,
> phase banner (styled, says "Round N of 4"), picked/citadel card colours, in-game menu
> with Leave game (top-bar icon), "Your Domains (6) · 12 Infamy" header, build-phase
> note that unbuilt cards carry over. Done 2026-11-29: lobby (imp portraits, "2 / 4",
> empty seats, COPY code button via Plugins/WebGL/Clipboard.jslib, sound button) and
> event log (working "Round N" dividers, Blight casts, per-round scores after each
> reveal). Still to do: main menu art + the dead Options button + a version number;
> a join link (blocked: itch's iframe hides the page URL, needs research).
>
> **Bookmark 2026-11-22:** step 11 (Blight) is in, first pass: rules, placement with a
> price preview, scoring, reveal step, shared marker. Checked in the Editor against a fake
> second player only - not yet in a WebGL build or a real networked game. Per-imp themes,
> blight sounds and the final-round question are still open (see step 11).
>
> **Bookmark 2026-11-21:** steps 1-7 and 9 done; step 8 (sound) has a first pass waiting
> for Aleksa to listen. 8 and 9 are not in a WebGL build yet.
>
> Earlier: steps 1-6 are done in code. Steps 5-6 (event log,
> scoring reveal) were checked in the Editor only, not in a build or a networked game;
> the skip vote has only been tested with one voter. Next: WebGL build, then step 7.
>
> Earlier: steps 1-4 are done in code. Steps 1-3 (board focus) were
> checked in the Editor only, with sample players - not in a build, not on a phone,
> not by touch. Next: WebGL build, step 0 with the new build, then step 5.
>
> Earlier: step 4 is done; every open question below is decided.
> Next: make a WebGL build (citadel art is not in one yet), run step 0, then
> start step 1.
>
> Agreed in conversation after the 2-player playtest of the redrawn game. Nothing
> here is started. Order matters: step 1 is the foundation for steps 2, 6 and 7.
> Solo mode and bots are deliberately LAST, after multiplayer is finished.

- [ ] **0. Four-player game on the current build** (`5eb5bed`). No code. Confirms the
      pick-timer fix (own selection kept when time runs out) and the scrolling
      lists with real data. Everything since the redraw has been seen with two
      players at most.

- [x] **1. Board focus** — one mechanism: light up a set of tiles, dim the rest.
      Local to each client, nothing is networked.
  - A `BoardFocus` service: `Show(tiles)`, `Clear()`. Dimming is one dark overlay
    per non-focused tile, drawn above imps and buildings so the whole cell recedes.
  - One focus at a time. Choosing another replaces it; choosing the same one
    again, clicking empty board, or a phase change clears it.
  - The active source shows a bright ring, so it is obvious why the board is dim
    and how to undo it.

- [x] **2. Player cards drive the focus** — on EVERY player's card, for every viewer.
  - Portrait + name: that player's whole territory.
  - Four stat chips (tiles, charwood, bloodroot, souls): each chip is icon + number
    on a raised pill and the whole pill is the target. Tiles = whole territory;
    a resource chip = that player's tiles producing it.
  - The stats row never selects the player, so the two targets do not overlap.
  - Phones: the card needs to be taller than 64 for the chips to be comfortable (96 in the mock). Decided 2026-11-14: accept the extra height for now and let playtesters judge.
  - Mock of both sizes and the two active states: `Docs/mock_player_card_chips.png`.

- [x] **3. Lists drive the focus too** — a domain row lights up that domain; a pact
      row lights up what the pact counts (own pacts only, they are secret).

- [x] **4. Citadel art by strength** — three markers (one, two, three towers) drawn
      in ArtGen; `BuildingMarkerSpawner` and the citadel cards pick by strength.
      Decided 2026-11-14: no number on the marker, art only, and watch how players
      react. Known risk: two and three towers are hard to tell apart at phone size.

- [x] **5. Right sidebar idle state** — the info panel stays exactly as it is. Only
      its empty state changes: instead of one hint line it shows a short log of
      public events (tiles claimed, buildings placed, camps evicted). Hovering or
      clicking a tile or card switches to info as today.

- [x] **6. Scoring reveal** — at the end of a round, walk the domains: focus each one
      and show strength x wealth adding to the total. At the end of the game,
      reveal pacts one by one. Presentation only; the scores are already computed.
      Decided 2026-11-14: about 5 seconds per player (20 s with four), skippable
      once every player has agreed to skip. A later settings screen gets an
      "always skip" tick for experienced players.

- [x] **7. Draft score preview** — hovering a territory card shows what it would be
      worth ("+6", "joins two domains") and focuses the affected domain. Territory
      cards first; buildings depend on where they are placed.

- [~] **8. Sound** (first pass 2026-11-21: 15 effects from Tools/SoundGen, volume button;
      waiting for Aleksa to listen and give feedback) — pick, imp landing, build, timer warning, score ticking, plus a
      volume control. Decided 2026-11-14 (supersedes the AI-generator idea): arcade-style
      effects synthesised in-house, the same way the art is drawn. They must be
      crisp and satisfying - sound matters to this game, so expect several rounds of
      tuning by ear with Aleksa, since the synthesis cannot be judged without
      listening. AI-generated sounds stay an option if these fall short.

- [x] **9. How to play** — one screen: domains, strength x wealth, pacts.

- [ ] **Cleanup, alongside any step**
  - ~~Drop the lair~~ — done with step 4.
  - ~~One draft prompt, not two~~ - done: the top bar now only shows cards in hand.
  - ~~Remove old unreferenced art~~ - done for building_markers.png and Imp.png-Imp4.png.
    Still referenced, so kept: ui_icons.png (TopBar.prefab), city_mock.png
    (CityMarker.prefab), Tiles/coord_slab.png (GameScene).

- [ ] **10. Building placement animations** (idea from friends, 2026-11-14). Each
      building arrives with about a second of character, paired with its own sound:
  - Citadel: ground shakes and cracks, the keep pushes up through dust, overshoots,
    settles, one tower wobbles. Sound: rumble, chunky impact, a pebble falling.
  - Bazaar: counter drops, poles pop up, canopy unfurls, the sign swings too hard.
    Sound: wooden clacks, fabric flap, small bell.
  - Farm: a mound bulges, then crops burst out in quick succession. Sound: earthy
    puff, rubbery pops; a bubbling accent for ectoplasm.
  - Warcamp: tent springs open, stakes slam down, flag whips into place. Sound:
    canvas snap, wooden knocks, a comically short horn.
  - Hellgate: frame rises, a glowing slit opens and stretches into the portal,
    sputters, stabilises. Sound: magical intake, rising swirl, an ignition cough.
  - How: movement is procedural, like the imp drop-in. Anything where one PART
    moves (tower, canopy, sign, flag, portal) needs that building exported from
    ArtGen as two to four layers instead of one flat sprite.
  - Must never block play, and the big motions are what survive at phone size
    (a building is about 12 px there); the small touches are for desktop.
  - Sounds for these five come from an AI generator run by Aleksa (prompts were
    given in conversation); Claude imports and wires the files. Do after step 8,
    so the sound plumbing already exists.

- [~] **11. Blight - the "take-that" card** (first pass in code 2026-11-22, see "Built"
      below; rules drafted 2026-11-14; Aleksa chose
      "a brief setback", not a lasting scar). Original idea: lose 10 infamy at game
      end to deny opponents a resource in a 2x2 or 3x3 area. Draft ruleset v1:
  1. Blight is drafted like any other card and kept until played. It may be held
     across rounds; an unplayed Blight is worth nothing.
  2. It is played in the build phase onto any 2x2 block of tiles.
  3. Blighted tiles produce no resource at the NEXT scoring only. Then the blight
     lifts and the tiles are back to normal.
  4. Only resources are affected. Citadel strength, ownership and buildings stay.
  5. It hits every player's tiles in the block, the caster's included.
     (Confirmed 2026-11-14: friendly fire stays. Your own blighted tiles lose their
     resource too; that loss is on top of the price in rule 8, which counts only
     what opponents lose.)
  6. Protection: a tile that holds a citadel, or is orthogonally next to one, cannot
     be blighted. (Counterplay: build citadels where your resources are.)
  7. A tile cannot be blighted twice in the same round.
  8. Price: at that scoring the caster loses HALF the infamy lost by the hardest-hit
     opponent, rounded up, minimum 1 if anyone was hit. (Revised 2026-11-14 from
     "1 per opponent tile", which was too cheap against strong domains. Aleksa
     proposed paying the full amount lost, or the highest amount lost; both make
     the card never worth playing, because the caster then gains on nobody. Half
     keeps the price tied to the damage and still leaves a reason to play it.)
     Agreed by Aleksa 2026-11-14: the card must let you overtake someone.
     The game must show the price while the block is being placed.
  9. Deck: 2 copies with two or three players, 3 with four.
  - Look, per caster (Aleksa, 2026-11-14): each imp has its own blight animation
    and theme. The RULE is identical for all four; only the dressing changes, and
    every version keeps one shared element so a blighted tile is always
    recognisable as blighted. First ideas:
    red troublemaker - scorch: the tiles catch fire and smoulder;
    teal sleepyhead - slumber: a fog rolls in and the tiles doze off;
    yellow maniac - static: lightning crackles and the tiles short out;
    purple royalty - decree: a wax seal stamps the tiles as confiscated.
  - Deck size: adding Blight does NOT require cutting pacts. The deck is 188 and
    hands are derived from it (10 / 12 / 12 cards for 4 / 3 / 2 players), so only
    160 / 144 / 96 cards are dealt in a game; three more cards change no hand
    size. The reverse matters more: the deck must stay at 160 or above, or
    four-player hands drop from 10 to 8. Side effect to accept or fix: a given
    Blight is dealt in about 5 of 6 four-player games and half of two-player ones.
  - Why this shape: one round caps the damage (it cannot multiply across the game),
    the price scales with how hard it hits, and rule 6 gives the victim an answer.
  - Known weak spots to watch in play: bystanders still profit at three or four
    players; a Blight in the final round cannot be recovered from (option: not
    playable, or double price, in the last round); the knobs are the price fraction (half) and the copy count.
  - Needs: board focus (step 1) to show the block while placing, a blight marker,
    one line in the info panel, and score data from four-player games to tune.
    So: after steps 0-9, before solo.
  - Built 2026-11-22 (Scoring/BlightBoard.cs holds the rules):
    - Card: CardType.Blight, serialised "B:#uid"; 2 copies (2-3 players) or 3 (4).
      It goes into the building stock like a citadel, so it carries over to later
      rounds until played.
    - Placing: pick the card, tap a tile. The 2x2 block with that tile at its
      top-left lights up (shifted back onto the board at the edges), the tiles it
      would really hit glow, and the info line says who loses how much and your
      price. Tap inside the block to cast, anywhere else to move it.
    - Shielded tiles inside a block are spared rather than making the block
      illegal; at least one tile must be hittable. (Interpretation of rule 6.)
    - Scoring: blighted tiles add nothing to Wealth (FiefCalculator); the price is
      taken off the round score and shown as its own step in the scoring reveal.
      Pacts count the board as it is, so they ignore blight. Blights lift once
      the round's scoring ends; on the last round they stay on the board.
    - Network: the master's broadcast lists the exact tiles hit, so every client
      ends up with the same blights and the same scores.
    - Look: a dark pall tinted with the caster's colour that slowly breathes, plus
      a wilted-sprout icon in the tile corner (the shared element). The per-imp
      themes above are still to do, and so are blight sounds (placeholder: a low
      "deny" knock).
    - Final round: playable at normal price for now; decide after play data.
    - Not tested yet: a real networked game, and two players blighting
      overlapping blocks in the same build phase (the master's result wins).

- [ ] **12. Pact review** (Aleksa, 2026-11-14) - go over the 37 pacts and decide which
      make sense, which to revise, and whether there are too many. Today: flat
      Treasure, per common resource, three luxury gambles, per domain, largest
      domain, per citadel. Do it with evidence from real games (which pacts scored
      nothing, which decided the winner), not by feel - so after several
      four-player games. If pacts are cut, replace them with other cards or keep
      the deck at 160+ (see the deck note under step 11).

- [ ] **13. Diverge from Bunny Kingdom** (decided 2026-11-21). Required before any paid or
      store release; not needed while it is a free game for friends on itch.
  - Why: everything players see is original (theme, names, art, card text), but the
    game underneath copies Bunny Kingdom's structure one-for-one. Rules and
    mechanics are generally not protected by copyright, but a full structural copy
    is easy to call a clone, and stores tend to act on a publisher's complaint
    before weighing it.
  - Copied one-for-one today: 10x10 board with one territory card per square;
    Strength x Wealth domain scoring; 4 rounds of pick-2-and-pass; 21 citadels
    (12/6/3); 6 camps; 3 sky towers; 3 provisions; 37 secret parchments (the count
    was chosen to match, see DeckBuilder.cs).
  - Already different: 18 farms incl. bazaars (deck 188 vs 182), own pact rules,
    warcamp priority numbers, timers, board focus, scoring reveal, draft preview.
    A generated board whose resource split changes every game (2026-11-22, Aleksa's
    original idea): Styx/Grove/Field share 48 tiles, starting at 16 each with 10
    random single-tile moves, each resource kept within 13-19. Typically about
    14/16/18; the most lopsided possible is 13/16/19. Aim (Aleksa): some territories
    more important, no resource the key. First try was 10-28 with 16 moves - too
    swingy. Knobs on GridGenerator: resourceShuffleMoves, minTilesPerResource,
    maxTilesPerResource. Ashlands 40 and Peaks 12 stay fixed.
    Watch: whether a scarce resource makes its PerResource pacts feel dead.
    Planned and different: Blight (step 11), pact review (step 12).
  - Directions to explore, each one only after it has been playtested:
    - Own card counts and deck mix instead of matching numbers.
    - A pact set designed from play data (step 12), not sized to 37.
    - More take-that and interaction cards in the spirit of Blight.
    - A structural change of our own: board size or shape, round count, or how
      hands are passed.
    - Imp-specific powers (each imp already has its own Blight theme).
  - **Four concrete directions (discussed 2026-12-12, none chosen):**
    1. *Circles of Hell* - 7 circles, one per sin; 4 drawn per game, one per round,
       each bends one rule (Gluttony: bigger hands; Envy: swap a card with a random
       one from a neighbour; Wrath: Blight hits two tiles; Pride: strongest domain
       +8 at round end; Greed: Altars count double; Sloth: fewest buildings gets a
       parchment; Lust: free Provisions, must take both). Cheap; a layer, not a
       new core.
    2. *Secret Sin* - each player secretly gets a sin; its pacts score double. Once
       per game you may accuse someone: right = their double is off, wrong = -5.
       Drafting becomes bluff and deduction; revealed at scoring, winner is "The
       Original Sin", others get a title per sin. Medium cost; best with 3-4.
       Most original of the four (no bluffing in Bunny Kingdom).
    3. *Last Judgement* - every card carries a sin mark; sin is score (most sinful
       wins), but after each round Lucifer audits: whoever leads a sin by 3+ is
       punished (loses a building/Altar, a tile blighted). Changes the scoring
       core. Medium-high cost, delicate balance.
    4. *Spreading Hell* - a Corruption phase each round: Hellgate swallows an
       adjacent tile without a building, the Styx flows one tile and kills
       resources until a building guards them; buildings become defence. Border
       war without an "attack" button; changes "a tile is yours forever".
       High cost (rules, animation, deterministic network sync).
    Note: 1 and 2 sit on top of the copied core (pick-2-pass, coordinate cards,
    Strength x Wealth); 3 and 4 change the core. The wife's answer decides which
    is needed. Aleksa's own starting idea: a war between imp races, each with its
    own abilities, sins in front, winner = "Original Sin".
  - Alternative to diverging: ask IELLO (the publisher) about a licence.
  - Before going commercial either way: an hour with a lawyer who knows game IP in
    the countries it would be sold in.
  - Housekeeping: Assets/Plans/impocalypse-ui-ux-rehaul.md calls the game "based on
    Bunny Kingdom", and code comments and enum names (Carrot, Fief, City, Camp,
    SkyTower, Parchment) still use its terms. Not shipped to players, but tidy
    them before any release.

- [ ] **Last: solo mode, then bots.** Solo is a Slay-the-Spire-style run built on the
      existing cards. Prototype one solo board (draft alone, the board erodes each
      round, hit a score target) before building any run structure around it.

## Milestone D — Board Depth & Life

*Was Milestone A3/A4. Moved here on purpose. Two reasons, and the second is
the better one: art can't fix a desync in round 3, and playtesters will tell
you what the board actually needs. If three people say they couldn't tell
whose imp was whose, owner rings stop being decoration and become a fix —
art aimed at observed confusion beats art aimed at taste.*

*The board reads flatter than the UI around it. The cause is objects floating
on paint, not the tile art — so the fix is depth and layering, never more
texture detail (the board already carries coordinates, terrain, resources,
ownership, highlights and buildings; more detail makes it harder to read).*

**Cheap tier — no tileset changes, little or no new art:**

- [x] **D1. Object shadows + owner rings** (done 2026-12-12: SoftShapes blob + ring in
      code; imps already had shadows; ring in the owner's palette colour fades in on
      landing and shrinks with a tucked imp; buildings and Hellgates get a contact shadow) — a soft ellipse under every imp
      and building marker, plus a player-coloured ring under imps. Biggest
      single gain. Sizes derive from each object's own sprite bounds (same
      art-proofing rule as `TileData.FitToCell`), and both sprites can be
      generated in code, so this can start with no art at all.
- [ ] **D2. Scatter props + board lighting** (2026-12-12: props as separate sprites tried
      and removed - Aleksa: they look stuck on top of the tiles. Next: paint them INTO
      the Ashlands art instead, see the plan in the bookmark) — bones, skulls, rocks, dead
      trees strewn on tiles (seeded, non-interactive, they get shadows too),
      plus a vignette and a single global grade. A large part of why reference
      mockups look "alive" — mockup boards are never bare, and one consistent
      light unifies mismatched elements better than any single sprite.

> **Judge here.** Screenshot the board. Whether the expensive tier is worth
> it should be decided against a real screenshot, not a prediction.

**Expensive tier — real art work, decide with playtest evidence:**

- [ ] **D3. Terrain variants** — 2 variants per terrain on the seeded stream.
      Machinery already exists (Ashlands variant B + seeded rotation/mirroring);
      this extends it and kills visible repetition.
- [ ] **D4. Imps restyled** — current sprites are legacy assets in a different
      art language entirely; the most-repeated object on screen and the worst
      mismatch. Chunky cartoon devils matching the tile register, ¾ view, thick
      outlines, one per player colour.
- [ ] **D5. Buildings restyled** — same silhouettes (they read well at board
      scale, already verified), but brighter and simpler to match the tiles.
      Currently painted like miniatures next to cartoon ground.
- [ ] **D6. Juice** — SFX + music; animations (imp hop-to-corner, marker
      pop-in, card deal, harvest feedback); hellgate adaptive placement
      (centred when alone on a tile).
- [ ] **D7. GameRoom restyled** — the lobby is still the plain panels-and-list it
      started as. It works, and its join-refresh bug is fixed, but it does not
      read as the same product as the menu or the board.

      Deliberately last, and the lowest-value item here: it is the screen players
      look at for twenty seconds while waiting to start. Doing it after D1–D6
      also means it inherits a settled visual language rather than inventing one
      the board work then contradicts.

      The room code and Leave button are **not** part of this — they are B2.3,
      functional and already in place by then. This is the panels, spacing and
      colour around them.

      The main menu got styled on the way in only because it did not exist yet;
      a generator has to place elements somewhere, so it placed them themed.
      That was not a precedent for restyling screens that already work.

> **The ground stays flat, top-down, and full-bleed. Settled — don't reopen.**
>
> Explored and rejected, in order: a lip on every tile (bands the board into a
> staircase); lips only on region edges (still looked wrong); true isometric.
> Terrain must FUSE — the Styx is meant to read as one uniform lake or river,
> and anything that gives tiles their own silhouette fights that.
>
> Isometric is out on gameplay, not cost: cards *are* coordinates, a player
> reads "Ashlands · C7" and must find C7 in about a second, and a square grid
> with row/column labels beats a diamond lattice at that decisively.
>
> Depth comes from what sits ON the board — shadows, props, lighting, and
> style-matched objects — never from reshaping the ground.

## Milestone E — Steam

- [ ] **Revisit `FixedRegion`** — B5 pins it to `eu`, and it is a project-wide
      Photon setting rather than a per-platform one, so the Steam build inherits
      it. Fine for a friend group; it puts the whole world on EU servers for a
      release. Latency barely matters at 45-second timers, but the underlying
      constraint does: **Photon rooms are per-region, so a room code only works
      inside one region.** Let clients auto-pick their best region and two
      friends on different continents type the same code and never find each
      other — the same silent failure the pin was added to prevent, at a larger
      scale. Options: keep a global pin; let players choose a region in the
      (still unbuilt) Options screen and show it beside the code; or encode the
      region into the code itself. Decide here, not by accident.
- [ ] **Prerequisites before a store page (noted 2026-11-29):**
      - Step 13, diverge from Bunny Kingdom (or license it) - the real blocker.
      - A Windows desktop build (Unity can make one; Photon works the same).
      - Rejoin after a dropped connection - strangers on Steam drop far more than friends.
      - Photon plan: the free tier caps concurrent players (CCU); check the limit and price.
      - Decide bots/solo. The North Star leaves them out of 1.0, but a multiplayer-only
        indie game with an empty lobby is hard to sell - revisit before the store page.
      - Business side: Steamworks under the sole proprietorship (tax forms), price,
        and moving Vercel to Pro if the web version stays up once the game earns money.
- [ ] Steamworks account ($100 one-time)
- [ ] Store page: capsule art, screenshots, trailer/GIFs (art pass feeds this)
- [ ] Wishlist window (a few weeks minimum before launch)
- [ ] Optional: free demo or Steam Playtest for a wider beta
- [ ] **Launch 1.0** 🔥

---

## Milestone F — Competitive

*Post-1.0 and deliberately so. Nothing here should pull work out of 1.0 — the
game has to be good before it is ranked, and a ladder on an unbalanced game just
measures who found the strongest opening first.*

**The head start.** Three properties the game already has, for free, from
decisions already made:

- The map is deterministic from a seed every client holds.
- Every board-visible action is broadcast to everyone (`CityPlaced`,
  `SpawnImps`, `AssignPlayerIdentities`), and `RevealParchments` sends all
  scoring cards to all players at the end.
- Therefore **any client can independently recompute the final score.**

That is most of a competitive integrity story already. Verification is "recompute
and compare", not a rewrite, and a match is reconstructible from its seed plus
its event stream — so replays and dispute resolution are cheap here in a way they
usually are not.

**What is actually missing** is an authority that is not a player, and identity.

- [ ] **F1. Server-authoritative scoring.** **Cheapest preparation, available now:
      write game rules as plain C# rather than MonoBehaviours.** `ParchmentEvaluator`
      already has zero `UnityEngine` references and would drop into a server unchanged;
      `DraftService` and `ConstructionService` would not. See CLAUDE.md Conventions. The prerequisite for all of it.
      Scoring is master-authoritative today: correct for friends on Discord,
      fine through 1.0, because a modified host can only win one casual game.
      A *recorded* score changes that — a host who fabricates one poisons
      everybody else's honest results too. Not fixable by changing netcode
      vendor (Fusion and NGO trust the host in host mode as well); it needs
      authority off the players' machines. **Costs money and devops forever** —
      that is the real price of a competitive mode, and it should be a decision
      rather than something discovered later.
- [ ] **F2. Identity** — Steamworks (SteamID). **Do not build an account
      system:** Milestone E already puts the game on a platform that supplies
      identity and a Leaderboards API.
- [ ] **F3. Ranked ladder + leaderboards.** After F1, never before. A leaderboard
      shipped on host-authoritative scoring is one nobody should trust, and
      withdrawing it after people have competed on it is worse than never
      having had it.
- [ ] **F4. Match records / replays.** Cheap given the head start above: seed +
      event stream is a full match. Doubles as anti-cheat evidence and as the
      thing that makes balance arguments settleable.
- [ ] **F5. Tournaments.** Sits on top of F1–F4. Furthest out.

> **What this ambition changes BEFORE 1.0 — one item, and it is already on the
> list.** Milestone C's *camp priority resolution* (lowest number wins
> simultaneous claims; currently first-come at master) stops being a wrinkle and
> becomes a fairness defect: first-come-at-master means **the host wins ties**,
> because their claim has no network latency. Tolerable between friends,
> disqualifying in a ranked game. Competitive intent promotes that from "nice to
> have" to "required", and it is far cheaper to fix now than to invalidate a
> season of results over later.
>
> Nothing else moves. Balance work (Milestone C) matters more for a competitive
> game than a casual one, but it was already there and playtests drive it either
> way.

## Parking Lot (post-1.0, or "when it hurts")

- Bots / single-player mode
- **Chat / emotes** — raised 2026-10-24, never discussed before that. Recording
  the reasoning so it is not re-derived.

  **The roadmap already assumes Discord**, in two places: room codes are "read
  aloud over Discord", and the trust model is "correct for friends on Discord".
  So the design has quietly assumed a voice channel alongside the game. Chat is
  what is needed when there is not one.

  **Chat matters at the edges, not during play.** Lobby (waiting) and the end
  screen (gg) yes; the 45s draft and 90s build no - typing against a pick timer
  is hostile. That is convenient, because the edges are where nothing else is
  competing for attention.

  **Emotes beat chat for this game.** A handful of one-click reactions - taunt,
  nice one, hurry up - because they work during a timed draft where typing
  cannot, carry no moderation surface if the itch link spreads, fit a
  hell-themed area-control game better than conversation, and are nearly free:
  an emote is one more byte event code on the existing SendToAll plumbing. No
  Photon Chat product, no extra CCU. Real chat costs a text input, a message
  list, scrollback, join history and the moderation question.

  **Decide from the playtest, not from a chair.** Four people playing answer it
  for free: if they are on Discord and never miss it, the whole feature is saved;
  if they reach for something, the moment and the kind tell you which feature it
  actually is - a lobby "ready?" is not the same thing as trash-talking a pact.
- **Mobile port** — investigated 2026-10-20 on a real phone. The original note
  here ("touch pass + UI density; architecture already ports") was right, and a
  fresh reading that called it a design change was wrong. Recording why.

  **The touch interaction already works.** `Card` implements `IPointerEnterHandler`
  but clicks go through a `Button`, and on touch those fire at different moments:

  | gesture | result |
  |---|---|
  | touch down | `OnPointerEnter` — inspector fills, tile highlights |
  | hold | stays shown |
  | release on the card | `Button.onClick` — picks it |
  | slide off, then release | `OnPointerExit`, no matching up — **no pick** |

  So hold-to-read, release-to-pick, slide-away-to-cancel all work already. The
  assumption that touch cannot read a card before committing to it is false; it
  falls out of Unity's event model rather than from design, but it holds. This
  also satisfies the C-c/C-h rule (reading always allowed, picking gated) without
  needing separate gestures.

  **What is actually left is density, not design:**
  - Discoverability — nobody knows to hold. One hint line on touch devices.
  - Text: 14px against a 1920 reference renders about 4px on a phone.
  - Touch targets: bottom-row cards land near 30px against a ~44px minimum.
  - Sidebars take 760 of 1920 and are fixed width; want narrowing or collapsing.
  - **Pinch zoom is already written** in `Utility/CameraController.cs:247`, which
    the scene does NOT use — `ModernCameraController` has single-touch pan but no
    pinch. Port those ~15 lines rather than writing them.
  - Landscape only, and move the CanvasScaler match from 0.5 toward 1.0 so UI
    scales with the short axis.

  Estimate: one or two sessions, no rework of the interaction model.

  **Update 2026-10-24 — touch input fixed, and the problem is narrower than thought.**

  Tested on a Galaxy tablet: it looks better there than on desktop. Three bugs were
  blocking the board, all mouse-only assumptions, all fixed in `a5b0114`:
  tile taps (`Mouse.current` null on touch devices), pan (`touches.Count == 1` compares
  against the count of touch CONTROLS, normally 10 - so touch pan had never worked
  anywhere), and pinch zoom (Zoom is bound to mouse scroll only; a pinch is not
  expressible as a binding and is now measured in Update).

  **Phones: the problem is orientation, not size.** With `match: 0.5` the canvas in
  reference units is screen px / scale factor:

  | Orientation | Canvas units | Sidebars (380 each) |
  |---|---|---|
  | Landscape 2340x1080 | ~2120 x 978 | 760 of 2120 = **36%** |
  | Portrait 1080x2340 | ~978 x 2120 | 760 of **978** = **78%** |

  In portrait the sidebars consume nearly the whole width, which is what "sidebars over
  the cards and map" is. A two-sidebar layout is structurally impossible on a portrait
  phone; no amount of scaling fixes it.

  **Why a single scaling lever does not work.** Dropping the reference resolution scales
  text up, but scales the sidebars up with it - at a 1280 reference they become 30% of
  the width each. Text wants to grow; panels do not. Two sizings, not one.

  **Plan, cheapest first:**

  1. **Landscape gate** - **possibly already solved by itch, no code needed.** Ticking
     "Mobile friendly" in the embed options reveals an **Orientation** dropdown; set to
     Landscape (done 2026-10-24). Verify on a real phone before building anything in
     Unity: orientation lock support varies by browser and iOS Safari historically does
     not honour it, so this may hint rather than enforce. Only build the in-game overlay
     if itch turns out not to hold it. Original plan was:
     Detect portrait, show a rotate-to-play overlay. Legitimate and
     common for a board game, and the landscape layout is already close to working.
     Small: one overlay plus an orientation check.
  2. **Text density pass in landscape.** Raise font sizes only, leaving layout alone.
     Font sizes live in the generator commands, so this is mostly numbers in one place -
     except GameScene sidebars, which were hand-tuned.
  3. **Collapsible sidebars** - only if landscape still feels cramped after 1 and 2.
     This is the one that is real work, and it may never be needed.

  **CONFIRMED 2026-10-24 on an iPhone: portrait is cramped, landscape fits normally.**
  So step 1 (landscape gate) is the fix, and steps 2 and 3 may not be needed at all.

  **Separate iPhone finding: the fullscreen button does nothing in Safari.** Not a bug
  in the build - itch fullscreen calls the Fullscreen API, and iPhone Safari support for
  it on non-video elements has been unreliable for years (Apple claimed it in 17.2;
  developers reported it not working; iPad works, iPhone does not). Nothing to fix in
  Unity. Things worth trying, cheapest first:

  - itch embed option **"Click to launch in fullscreen"** instead of "Embed in page".
    Zero code, different mechanism, may sidestep the API entirely.
  - Longer term, off itch: Unity ships a **PWA** WebGL template (`Base/PWA`, alongside
    Default and Minimal). PWA plus Add to Home Screen is the only real chrome-free
    experience on iPhone - but it needs hosting that is not an itch iframe.

  **Sequencing:** still after the 4-player desktop playtest, which is what says
  whether any polish is worth buying. But mobile widens the playtest pool a lot —
  a link works on a phone in a way it does not on a laptop nobody has open.
- Persistent identity / leaderboards / tournaments → **promoted to Milestone F.**
- True auto-tiling art (merged lakes/ranges with edge-matched variants)
- Lair sprite usage (burrow on owned tiles / capital mechanic / menu art)
- Sky-tower strict-BK rule (gate occupies building slot) — house rule stands
- Cosmetic enum renames (TileType.Water→Styx etc.) — display names already
  handled by GameLexicon; internal ids stay until a quiet moment
