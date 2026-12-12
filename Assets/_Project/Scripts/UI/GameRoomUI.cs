using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using _Project.Scripts.Utility;
using Core.Events;
using Config;

/// <summary>
/// UI controller for the GameRoom scene (lobby).
/// All layout is configured in the Editor — this script manages player list,
/// start button visibility, and status text via events.
/// </summary>
public class GameRoomUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private Transform playerListParent;
    [SerializeField] private GameObject playerEntryPrefab;
    [SerializeField] private Button startButton;
    [SerializeField] private Button leaveButton;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text roomNameText;

    [Tooltip("Scene to return to when leaving the room.")]
    [SerializeField] private string mainMenuScene = "Launcher";

    private IEventBus _eventBus;
    private INetworkService _networkService;
    private PlayerColorPalette _palette;
    private TMP_Text _copyLabel;
    private float _copiedUntil;
    private string _idleCopyText = "COPY LINK";

    private void Start()
    {
        _networkService = ServiceLocator.GetService<INetworkService>();
        ServiceLocator.TryGetService(out _eventBus);
        _palette = Resources.Load<PlayerColorPalette>("PlayerColorPalette");
        BuildCopyButton();

        if (_eventBus != null)
        {
            _eventBus.Subscribe<PlayerJoinedEvent>(OnPlayerJoined);
            _eventBus.Subscribe<PlayerLeftEvent>(OnPlayerLeft);
            _eventBus.Subscribe<ShowStatusEvent>(OnShowStatus);
        }

        // The EventBus player events come from PlayerService, which does NOT exist in
        // the lobby scene - so subscribe to the network layer directly. These fire
        // straight off Photon's callbacks and work regardless of what else is loaded.
        if (_networkService != null)
        {
            _networkService.OnPlayerJoined += OnNetworkPlayerJoined;
            _networkService.OnPlayerLeft += OnNetworkPlayerLeft;
            _networkService.OnMasterClientChanged += OnMasterChanged;
            _networkService.OnRoomLeft += OnRoomLeft;
            _networkService.OnRejoining += OnRejoining;
        }

        if (startButton != null)
        {
            startButton.onClick.AddListener(OnStartClicked);
        }

        if (leaveButton != null)
        {
            leaveButton.onClick.AddListener(OnLeaveClicked);
        }

        UpdateUI();
    }

    private void OnDestroy()
    {
        if (_eventBus != null)
        {
            _eventBus.Unsubscribe<PlayerJoinedEvent>(OnPlayerJoined);
            _eventBus.Unsubscribe<PlayerLeftEvent>(OnPlayerLeft);
            _eventBus.Unsubscribe<ShowStatusEvent>(OnShowStatus);
        }

        if (_networkService != null)
        {
            _networkService.OnPlayerJoined -= OnNetworkPlayerJoined;
            _networkService.OnPlayerLeft -= OnNetworkPlayerLeft;
            _networkService.OnMasterClientChanged -= OnMasterChanged;
            _networkService.OnRoomLeft -= OnRoomLeft;
            _networkService.OnRejoining -= OnRejoining;
        }
    }

    private void OnLeaveClicked()
    {
        // Disable immediately: leaving is a round trip and a second click during it
        // would ask Photon to leave a room we are already leaving.
        if (leaveButton != null) leaveButton.interactable = false;
        if (statusText != null) statusText.text = "Leaving...";

        _networkService?.LeaveRoom();
    }

    /// <summary>
    /// Change scene only once Photon confirms. Loading the menu straight from the click
    /// would arrive there still holding a room we had not finished leaving, and the
    /// menu's own cleanup would then be racing this one.
    /// </summary>
    private void OnRoomLeft() => SceneManager.LoadScene(mainMenuScene);

    /// <summary>Back from another app: the connection dropped and we are getting our seat back.</summary>
    private void OnRejoining(bool active)
    {
        if (active && statusText != null) statusText.text = "Reconnecting...";
        if (startButton != null && active) startButton.interactable = false;
    }

    private void OnNetworkPlayerJoined(int actorNumber, string nickname)
    {
        UpdateUI();
        if (statusText != null && !string.IsNullOrEmpty(nickname))
            statusText.text = $"{nickname} joined";
    }

    private void OnNetworkPlayerLeft(int actorNumber, string nickname)
    {
        UpdateUI();
        if (statusText != null && !string.IsNullOrEmpty(nickname))
            statusText.text = $"{nickname} left";
    }

    /// <summary>Host migration: whoever inherits master gets the Start button.</summary>
    private void OnMasterChanged(int actorNumber, string nickname) => UpdateUI();

    private void OnPlayerJoined(PlayerJoinedEvent evt)
    {
        BuildPlayerList();
        UpdateStartButton();
    }

    private void OnPlayerLeft(PlayerLeftEvent evt)
    {
        BuildPlayerList();
        UpdateStartButton();
    }

    private void OnShowStatus(ShowStatusEvent evt)
    {
        if (statusText != null)
            statusText.text = evt.Message;
    }

    private void UpdateUI()
    {
        // Room code. Sized up in rich text rather than in the scene: the host reads
        // this out loud for other people to type, so it has to carry at a glance, and
        // this keeps the change to the one element that needs it.
        if (roomNameText != null && _networkService != null)
        {
            // The generator gives the code its own large element with a separate
            // "ROOM CODE" label above it, so the rich-text wrapper that used to
            // size it up here is no longer needed.
            roomNameText.text = _networkService.CurrentRoomName ?? "----";
        }

        // Status: what this player should do next.
        if (statusText != null)
        {
            bool isMaster = _networkService?.IsMasterClient ?? false;
            int count = _networkService?.GetPlayerIds()?.Count ?? 1;
            string awayHost = _networkService?.AwayHostName;
            statusText.text = awayHost != null
                ? $"Waiting for {awayHost} to come back..."
                : !isMaster
                ? "Waiting for the host to start..."
                : count < 2
                    ? "Share the room code with your friends to invite them"
                    : "Start when everyone is in";
        }

        BuildPlayerList();
        UpdateStartButton();
    }

    private void BuildPlayerList()
    {
        if (playerListParent == null || playerEntryPrefab == null) return;

        // Clear existing entries
        foreach (Transform child in playerListParent)
            Destroy(child.gameObject);

        if (_networkService == null) return;

        var playerIds = _networkService.GetPlayerIds();

        // Each player's imp. PlayerService hands the colours out at game start in
        // actor-number order (AssignPlayerIdentities), so the same order here shows
        // everyone the imp they are about to play.
        var colorIds = _palette != null ? _palette.GetAllColorIds() : null;
        var byJoin = new System.Collections.Generic.List<int>(playerIds);
        byJoin.Sort();
        foreach (var actorNumber in playerIds)
        {
            GameObject entry = Instantiate(playerEntryPrefab, playerListParent);
            TMP_Text text = entry.GetComponentInChildren<TMP_Text>();
            if (text != null)
            {
                string label = _networkService.GetPlayerName(actorNumber) ?? $"Player {actorNumber}";
            
                // Who you are, and who can start the game. Those are the two questions
                // this screen exists to answer, and a column of bare names answers neither.
                if (actorNumber == _networkService.LocalPlayerId) label += "  (you)";
                if (_networkService.IsPlayerMaster(actorNumber)) label += "  · HOST";
            
                text.text = label;
            }

            int slot = byJoin.IndexOf(actorNumber);
            string colorId = colorIds != null && slot >= 0 && slot < colorIds.Length ? colorIds[slot] : null;
            DressEntry(entry, colorId);
        }

        // Empty seats, so "how many more can join" is visible at a glance.
        int max = MaxPlayers();
        for (int i = playerIds.Count; i < max; i++)
        {
            GameObject entry = Instantiate(playerEntryPrefab, playerListParent);
            var seatText = entry.GetComponentInChildren<TMP_Text>();
            if (seatText != null)
            {
                seatText.text = "waiting for a player...";
                seatText.fontStyle = FontStyles.Italic;
            }
            DressEntry(entry, null);
            entry.AddComponent<CanvasGroup>().alpha = 0.45f;
        }

        // "PLAYERS 2 / 4"
        var header = playerListParent.parent != null ? playerListParent.parent.Find("PlayersHeader") : null;
        if (header != null && header.TryGetComponent<TMP_Text>(out var headerText))
            headerText.text = $"PLAYERS  {playerIds.Count} / {max}";
    }

    /// <summary>
    /// The imp's portrait at the left of a row, and the accent strip in its colour.
    /// A null colour (an empty seat) gets an empty frame.
    /// </summary>
    private void DressEntry(GameObject entry, string colorId)
    {
        const float size = 40f;
        var color = Color.white;
        Sprite portrait = null;
        if (_palette != null && !string.IsNullOrEmpty(colorId))
        {
            var info = _palette.GetColorById(colorId);
            if (info != null) color = info.primaryColor;
            portrait = _palette.GetPortrait(colorId);
        }

        var accent = entry.transform.Find("Accent");
        if (accent != null && accent.TryGetComponent<Image>(out var strip) && !string.IsNullOrEmpty(colorId))
            strip.color = color;

        var go = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
        var rt = (RectTransform)go.transform;
        rt.SetParent(entry.transform, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = new Vector2(14f, 0f);
        var image = go.GetComponent<Image>();
        image.raycastTarget = false;
        image.preserveAspect = true;
        if (portrait != null) image.sprite = portrait;
        else
        {
            var icons = UI.UIIconSet.Instance;
            image.sprite = icons != null ? icons.portraitRing : null;
            image.color = new Color(1f, 1f, 1f, 0.35f);
            if (image.sprite == null) image.enabled = false;
        }

        // Push the name past the portrait.
        var name = entry.transform.Find("Name") as RectTransform;
        if (name != null) name.offsetMin = new Vector2(14f + size + 12f, name.offsetMin.y);
    }

    private static int MaxPlayers()
    {
        var room = Photon.Pun.PhotonNetwork.CurrentRoom;
        return room != null && room.MaxPlayers > 0 ? room.MaxPlayers : 4;
    }

    /// <summary>
    /// A COPY button to the right of the room code. On a phone the code otherwise
    /// has to be typed into a chat by hand.
    /// </summary>
    private void BuildCopyButton()
    {
        if (roomNameText == null) return;
        var icons = UI.UIIconSet.Instance;

        var go = new GameObject("CopyCodeButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UI.WebClipboard));
        var rt = (RectTransform)go.transform;
        rt.SetParent(roomNameText.transform.parent, false);
        var code = roomNameText.rectTransform;
        rt.anchorMin = rt.anchorMax = code.anchorMin;
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(130f, 52f);
        // To the right of the centred code, level with its middle.
        float codeMiddle = code.anchoredPosition.y - code.sizeDelta.y * (code.pivot.y - 0.5f);
        rt.anchoredPosition = new Vector2(code.anchoredPosition.x + 150f, codeMiddle - 4f);

        var image = go.GetComponent<Image>();
        if (icons != null && icons.button != null)
        {
            image.sprite = icons.button;
            image.type = Image.Type.Sliced;
        }
        else image.color = new Color(0.78f, 0.28f, 0.16f, 1f);

        // The link, not just the code: the friend taps it and lands in this room.
        var clip = go.GetComponent<UI.WebClipboard>();
        clip.Text = () => UI.InviteLink.For(_networkService?.CurrentRoomName);
        // On a phone the same tap also opens the share sheet (and still copies).
        clip.Share = true;
        _idleCopyText = UI.WebClipboard.CanShare ? "SHARE LINK" : "COPY LINK";
        go.GetComponent<Button>().onClick.AddListener(() => _copiedUntil = Time.unscaledTime + 1.6f);

        var labelGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
        var lrt = (RectTransform)labelGo.transform;
        lrt.SetParent(rt, false);
        lrt.anchorMin = Vector2.zero;
        lrt.anchorMax = Vector2.one;
        lrt.offsetMin = new Vector2(6f, 10f);   // the button art has a lip along its bottom edge
        lrt.offsetMax = new Vector2(-6f, -4f);
        _copyLabel = labelGo.GetComponent<TextMeshProUGUI>();
        if (icons != null && icons.displayFont != null) _copyLabel.font = icons.displayFont;
        _copyLabel.text = _idleCopyText;
        _copyLabel.enableAutoSizing = true;
        _copyLabel.fontSizeMax = 20f;
        _copyLabel.fontSizeMin = 12f;
        _copyLabel.alignment = TextAlignmentOptions.Center;
        _copyLabel.color = new Color(0.96f, 0.91f, 0.83f, 1f);
        _copyLabel.raycastTarget = false;
    }

    private void Update()
    {
        if (_copyLabel != null)
            _copyLabel.text = Time.unscaledTime < _copiedUntil ? "COPIED" : _idleCopyText;
    }

    private void UpdateStartButton()
    {
        if (startButton == null) return;

        bool isMaster = _networkService?.IsMasterClient ?? false;
        // While the room's creator has only stepped out (sending the invite link),
        // whoever inherited master must not start the game without them.
        if (_networkService?.AwayHostName != null) isMaster = false;
        startButton.gameObject.SetActive(isMaster);
        startButton.interactable = isMaster;
    }

    private void OnStartClicked()
    {
        if (_networkService?.IsMasterClient == true && _networkService.AwayHostName == null)
        {
            // Close the room before loading. Once the host is in GameScene, PUN's scene
            // sync would drag any late joiner straight into a running game holding no
            // state of their own; a closed room turns that into a clean refusal at the
            // menu instead.
            _networkService.SetRoomOpen(false);

            // Map seed lives in the room's creation properties (see NetworkService) -
            // setting it here would race the scene switch and desync the maps.
            _networkService.LoadScene("GameScene");
        }
    }
}
