using Photon.Pun;
using Photon.Realtime;
using System;
using System.Collections.Generic;
using System.Linq;
using _Project.Scripts.Utility;
using ExitGames.Client.Photon;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Photon-based implementation of INetworkService.
/// Encapsulates all Photon-specific code behind a clean interface.
/// </summary>
public class NetworkService : MonoBehaviourPunCallbacks, INetworkService, IOnEventCallback
{
    [Header("Connection Settings")]
    [SerializeField] private string gameVersion = "1.0";
    [SerializeField] private byte maxPlayersPerRoom = 4;
    [SerializeField] private bool autoConnect = true;
    [SerializeField] private string lobbySceneName = "GameRoom";

    /// <summary>A taken code is vanishingly unlikely; this only stops a runaway loop.</summary>
    private const int MaxCreateAttempts = 5;

    private bool _pendingRoomIsPublic;

    private const int RejoinWindowMs = 300000;
    private bool _leavingOnPurpose;   // LeaveRoom was asked for: a drop is anything else
    private bool _rejoining;
    private bool _wasMasterBeforeDrop;
    private int _createAttempts;

    // Cached player list for interface

    // ============================================
    // SINGLETON & LIFECYCLE
    // ============================================

    private static NetworkService _instance;

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            DontDestroyOnLoad(gameObject);
            ServiceLocator.RegisterService<INetworkService>(this);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        if (autoConnect)
        {
            Connect();
        }
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            ServiceLocator.UnregisterService<INetworkService>();
            _instance = null;
        }
    }

    // ============================================
    // INetworkService - CONNECTION STATE
    // ============================================

    public bool IsConnected => PhotonNetwork.IsConnected;
    public bool IsMasterClient => PhotonNetwork.IsMasterClient;
    public int LocalPlayerId => PhotonNetwork.LocalPlayer?.ActorNumber ?? -1;
    public string LocalPlayerName => PhotonNetwork.LocalPlayer?.NickName ?? string.Empty;
    public int PlayerCount => PhotonNetwork.CurrentRoom?.PlayerCount ?? 0;
    public string CurrentRoomName => PhotonNetwork.CurrentRoom?.Name;

    // Photon always gives a room's creator actor number 1.
    public string AwayHostName =>
        PhotonNetwork.CurrentRoom != null
        && PhotonNetwork.CurrentRoom.Players.TryGetValue(1, out var host)
        && host.IsInactive
            ? (string.IsNullOrWhiteSpace(host.NickName) ? "the host" : host.NickName)
            : null;
    public bool IsInRoom => PhotonNetwork.InRoom;

    // ============================================
    // INetworkService - PLAYER INFO
    // ============================================

    public IReadOnlyList<int> GetPlayerIds()
    {
        // A fresh list every call. It used to be one shared list, cleared and
        // refilled on each call - so anything that asked for the players while
        // someone else was looping over them (the Covet pact does, during final
        // scoring) broke that loop, and the game hung before the final scores.
        var ids = new List<int>();
        if (PhotonNetwork.CurrentRoom != null)
        {
            foreach (var player in PhotonNetwork.PlayerList)
                if (!player.IsInactive) // stepped out (PlayerTtl): not at the table right now
                    ids.Add(player.ActorNumber);
        }
        return ids;
    }

    public string GetPlayerName(int actorNumber)
    {
        if (PhotonNetwork.CurrentRoom == null) return null;

        var player = PhotonNetwork.CurrentRoom.GetPlayer(actorNumber);
        return player?.NickName;
    }

    public bool IsPlayerMaster(int actorNumber)
    {
        if (PhotonNetwork.CurrentRoom == null) return false;

        var player = PhotonNetwork.CurrentRoom.GetPlayer(actorNumber);
        return player != null && player.IsMasterClient;
    }

    // ============================================
    // INetworkService - EVENTS
    // ============================================

    public event Action OnConnectedToServer;
    public event Action<string> OnDisconnectedFromServer;
    public event Action<int, string> OnPlayerJoined;
    public event Action<int, string> OnPlayerLeft;
    public event Action<int, string> OnMasterClientChanged;
    public event Action<bool> OnRejoining;
    public event Action<byte, object, int> OnEventReceived;
    public event Action OnRoomJoined;
    public event Action OnRoomLeft;
    public event Action<string> OnRoomJoinFailed;

    // ============================================
    // INetworkService - SENDING
    // ============================================

    public void SendToAll(byte eventCode, object data)
    {
        if (!IsConnected)
        {
            Debug.LogWarning("[NetworkService] Cannot send event: not connected");
            return;
        }

        try
        {
            PhotonNetwork.RaiseEvent(eventCode, data,
                new RaiseEventOptions { Receivers = ReceiverGroup.All },
                SendOptions.SendReliable);

            Debug.Log($"[NetworkService] Sent event {eventCode} to all");
        }
        catch (Exception e)
        {
            Debug.LogError($"[NetworkService] Failed to send event {eventCode}: {e.Message}");
        }
    }

    public void SendToPlayers(byte eventCode, object data, int[] targetActorIds)
    {
        if (!IsConnected)
        {
            Debug.LogWarning("[NetworkService] Cannot send event: not connected");
            return;
        }

        if (targetActorIds == null || targetActorIds.Length == 0)
        {
            Debug.LogWarning("[NetworkService] Cannot send event: no target actors");
            return;
        }

        try
        {
            PhotonNetwork.RaiseEvent(eventCode, data,
                new RaiseEventOptions { TargetActors = targetActorIds },
                SendOptions.SendReliable);

            Debug.Log($"[NetworkService] Sent event {eventCode} to actors: {string.Join(", ", targetActorIds)}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[NetworkService] Failed to send event {eventCode}: {e.Message}");
        }
    }

    public void SendToMaster(byte eventCode, object data)
    {
        if (!IsConnected)
        {
            Debug.LogWarning("[NetworkService] Cannot send event: not connected");
            return;
        }

        try
        {
            PhotonNetwork.RaiseEvent(eventCode, data,
                new RaiseEventOptions { Receivers = ReceiverGroup.MasterClient },
                SendOptions.SendReliable);

            Debug.Log($"[NetworkService] Sent event {eventCode} to master");
        }
        catch (Exception e)
        {
            Debug.LogError($"[NetworkService] Failed to send event {eventCode}: {e.Message}");
        }
    }

    // ============================================
    // INetworkService - CONNECTION MANAGEMENT
    // ============================================

    public void Connect()
    {
        if (IsConnected)
        {
            Debug.Log("[NetworkService] Already connected");
            return;
        }

        PhotonNetwork.AutomaticallySyncScene = true;

        if (string.IsNullOrEmpty(PhotonNetwork.NickName))
        {
            PhotonNetwork.NickName = "Player_" + UnityEngine.Random.Range(1000, 9999);
        }

        PhotonNetwork.GameVersion = gameVersion;
        PhotonNetwork.ConnectUsingSettings();

        Debug.Log("[NetworkService] Connecting to Photon...");
    }

    public void Disconnect()
    {
        if (IsConnected)
        {
            PhotonNetwork.Disconnect();
            Debug.Log("[NetworkService] Disconnecting from Photon");
        }
    }

    public void LoadScene(string sceneName)
    {
        if (!IsConnected)
        {
            Debug.LogWarning("[NetworkService] Cannot load scene: not connected");
            return;
        }

        if (!IsMasterClient)
        {
            Debug.LogWarning("[NetworkService] Only master client can load scenes");
            return;
        }

        try
        {
            PhotonNetwork.LoadLevel(sceneName);
            Debug.Log($"[NetworkService] Loading scene: {sceneName}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[NetworkService] Failed to load scene {sceneName}: {e.Message}");
        }
    }

    public void SetPlayerName(string nickname)
    {
        PhotonNetwork.NickName = nickname;
        Debug.Log($"[NetworkService] Set player name to: {nickname}");
    }

    // ============================================
    // INetworkService - ROOMS
    // ============================================

    public void QuickPlay()
    {
        if (!EnsureConnected("quick play", QuickPlay)) return;

        Debug.Log("[NetworkService] Quick Play: looking for an open game");
        PhotonNetwork.JoinRandomRoom();
    }

    public void CreateRoom(bool isPublic)
    {
        if (!EnsureConnected("create a room", () => CreateRoom(isPublic))) return;

        _pendingRoomIsPublic = isPublic;
        _createAttempts = 0;
        TryCreateRoom();
    }

    public void JoinRoom(string code)
    {
        if (!EnsureConnected("join a room", () => JoinRoom(code))) return;

        string normalized = RoomCode.Normalize(code);

        if (!RoomCode.IsValid(normalized))
        {
            OnRoomJoinFailed?.Invoke($"Enter a {RoomCode.Length}-letter code");
            return;
        }

        Debug.Log($"[NetworkService] Joining room by code: {normalized}");
        PhotonNetwork.JoinRoom(normalized);
    }

    public void LeaveRoom()
    {
        if (!PhotonNetwork.InRoom) return;

        Debug.Log("[NetworkService] Leaving room");
        _leavingOnPurpose = true;
        // false: someone who chose to leave is gone for good, not "away" holding a
        // seat for PlayerTtl.
        PhotonNetwork.LeaveRoom(false);
    }

    public void SetRoomOpen(bool open)
    {
        if (PhotonNetwork.CurrentRoom == null) return;

        if (!IsMasterClient)
        {
            Debug.LogWarning("[NetworkService] Only the master client can open/close the room");
            return;
        }

        PhotonNetwork.CurrentRoom.IsOpen = open;
        Debug.Log($"[NetworkService] Room {(open ? "opened" : "closed")} to new players");
    }

    private void TryCreateRoom()
    {
        _createAttempts++;
        string code = RoomCode.Generate();

        Debug.Log($"[NetworkService] Creating {(_pendingRoomIsPublic ? "public" : "private")} room: {code}");
        PhotonNetwork.CreateRoom(code, BuildRoomOptions(_pendingRoomIsPublic), TypedLobby.Default);
    }

    /// <summary>
    /// The map seed is baked in at CREATION time: room properties set here are
    /// delivered to every client as part of joining, so they are guaranteed present
    /// before any scene loads. (Setting them later via SetCustomProperties races the
    /// scene switch - learned the hard way.)
    /// </summary>
    private RoomOptions BuildRoomOptions(bool isPublic) => new RoomOptions
    {
        MaxPlayers = maxPlayersPerRoom,
        IsOpen = true,

        // Visibility is the only difference between the two kinds of room: public
        // ones are what Quick Play matches against, private ones can only be reached
        // by someone who was told the code.
        IsVisible = isPublic,

        // A phone that leaves the browser (to send the invite link) stops running the
        // game, and Photon drops it after ~10 s. Without these the host's room died
        // with it. Now a dropped player keeps their place for 5 minutes, and a room
        // whose only player stepped out stays up for 5 minutes (Photon Cloud's cap),
        // so the host can come back - and friends can already join meanwhile.
        PlayerTtl = RejoinWindowMs,
        EmptyRoomTtl = RejoinWindowMs,

        CustomRoomProperties = new Hashtable
        {
            { "mapSeed", UnityEngine.Random.Range(int.MinValue, int.MaxValue) }
        }
    };

    // A menu click that arrives while Photon is still on its way to the master
    // server (the first second or two after launch). Photon refuses operations
    // until then, which used to leave the menu stuck on "Creating game...".
    private System.Action _pendingAction;

    private bool EnsureConnected(string action, System.Action retry = null)
    {
        if (PhotonNetwork.IsConnectedAndReady && PhotonNetwork.Server == ServerConnection.MasterServer) return true;

        if (retry != null && PhotonNetwork.NetworkClientState != ClientState.Disconnected)
        {
            Debug.Log($"[NetworkService] Still connecting - will {action} once connected");
            _pendingAction = retry;
            return false;
        }

        Debug.LogWarning($"[NetworkService] Cannot {action}: not connected");
        OnRoomJoinFailed?.Invoke("Not connected");
        return false;
    }

    public void SetRoomProperty(string key, object value)
    {
        if (PhotonNetwork.CurrentRoom == null)
        {
            Debug.LogWarning($"[NetworkService] Cannot set room property '{key}' - not in a room");
            return;
        }

        PhotonNetwork.CurrentRoom.SetCustomProperties(new Hashtable { { key, value } });
        Debug.Log($"[NetworkService] Room property set: {key} = {value}");
    }

    public object GetRoomProperty(string key)
    {
        var props = PhotonNetwork.CurrentRoom?.CustomProperties;
        if (props != null && props.TryGetValue(key, out var value))
            return value;
        return null;
    }

    // ============================================
    // PHOTON CALLBACKS
    // ============================================

    public override void OnConnectedToMaster()
    {
        Debug.Log("[NetworkService] Connected to Master Server");
        OnConnectedToServer?.Invoke();

        var pending = _pendingAction;
        _pendingAction = null;
        pending?.Invoke();

        // Deliberately no room join here. Connecting and joining used to be one step,
        // which is what forced every client into the same hardcoded room. The player
        // now chooses Quick Play / Create / Join from the menu and we sit here until
        // they do.
    }

    public override void OnJoinRandomFailed(short returnCode, string message)
    {
        // Nobody to join, so host instead. This fallback IS Quick Play's matchmaking:
        // whoever presses first hosts a public room and everyone after them matches
        // into it.
        Debug.Log($"[NetworkService] No open game found ({message}) - hosting one instead");
        CreateRoom(isPublic: true);
    }

    public override void OnLeftRoom()
    {
        bool onPurpose = _leavingOnPurpose;
        _leavingOnPurpose = false;

        // Photon reports a dropped connection as "left room" first, then
        // OnDisconnected. In the lobby that is not the end: OnDisconnected rejoins.
        if (!onPurpose && InLobbyScene())
        {
            Debug.Log("[NetworkService] Dropped out of the lobby room - will rejoin");
            _wasMasterBeforeDrop = PhotonNetwork.LocalPlayer != null && PhotonNetwork.LocalPlayer.IsMasterClient;
            _rejoining = true;
            return;
        }

        Debug.Log("[NetworkService] Left room");
        OnRoomLeft?.Invoke();
    }

    private bool InLobbyScene() =>
        !string.IsNullOrEmpty(lobbySceneName) && SceneManager.GetActiveScene().name == lobbySceneName;

    /// <summary>Gives up on rejoining: back to the menu, the same way as leaving.</summary>
    private void RejoinFailed(string why)
    {
        Debug.LogWarning($"[NetworkService] Rejoin failed: {why}");
        _rejoining = false;
        OnRejoining?.Invoke(false);
        OnRoomLeft?.Invoke();
    }

    public override void OnJoinedRoom()
    {
        Debug.Log($"[NetworkService] Joined room: {PhotonNetwork.CurrentRoom.Name}");

        if (_rejoining)
        {
            _rejoining = false;
            _rejoinTries = 0;
            OnRejoining?.Invoke(false);

            // The game started without us while we were away: there is no seat to
            // come back to in a running game yet (that is the bigger reconnect job).
            if (!PhotonNetwork.CurrentRoom.IsOpen)
            {
                Debug.LogWarning("[NetworkService] Rejoined, but the game has already started - leaving");
                LeaveRoom();
                return;
            }

            // A friend may have inherited the host role while we were gone. The host
            // who made the room takes it back, so the Start button is where they expect.
            if (_wasMasterBeforeDrop && !PhotonNetwork.IsMasterClient)
                PhotonNetwork.CurrentRoom.SetMasterClient(PhotonNetwork.LocalPlayer);
        }

        foreach (var player in PhotonNetwork.PlayerList)
        {
            Debug.Log($"[NetworkService] Player in room: {player.NickName} (Actor: {player.ActorNumber})");
        }

        OnRoomJoined?.Invoke();

        // Everyone loads the lobby themselves, host or not. PUN's AutomaticallySyncScene
        // only carries scenes loaded through PhotonNetwork.LoadLevel, and this hop
        // deliberately is not one - so the host loading the lobby brings nobody along,
        // and a joiner arriving later still needs to get there under their own steam.
        if (!string.IsNullOrEmpty(lobbySceneName))
        {
            SceneManager.LoadScene(lobbySceneName);
        }
    }

    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        Debug.LogError($"[NetworkService] Failed to join room: {message} (Code: {returnCode})");

        if (_rejoining)
        {
            RejoinFailed(message);
            return;
        }

        // Photon's own text is written for a log, not for someone who just mistyped
        // four letters.
        string friendly = message;
        if (returnCode == ErrorCode.GameDoesNotExist) friendly = "No game with that code";
        else if (returnCode == ErrorCode.GameFull) friendly = "That game is full";
        else if (returnCode == ErrorCode.GameClosed) friendly = "That game has already started";

        OnRoomJoinFailed?.Invoke(friendly);
    }

    public override void OnCreateRoomFailed(short returnCode, string message)
    {
        // Someone else is already using the code we rolled. Roll another.
        if (returnCode == ErrorCode.GameIdAlreadyExists && _createAttempts < MaxCreateAttempts)
        {
            Debug.Log($"[NetworkService] Room code taken, retrying ({_createAttempts}/{MaxCreateAttempts})");
            TryCreateRoom();
            return;
        }

        Debug.LogError($"[NetworkService] Failed to create room: {message} (Code: {returnCode})");
        OnRoomJoinFailed?.Invoke("Could not create a game");
    }

    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        Debug.Log($"[NetworkService] Player joined: {newPlayer.NickName} (Actor: {newPlayer.ActorNumber})");
        OnPlayerJoined?.Invoke(newPlayer.ActorNumber, newPlayer.NickName);
    }

    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        Debug.Log($"[NetworkService] Player left: {otherPlayer.NickName} (Actor: {otherPlayer.ActorNumber})");
        OnPlayerLeft?.Invoke(otherPlayer.ActorNumber, otherPlayer.NickName);
    }

    public override void OnMasterClientSwitched(Player newMasterClient)
    {
        Debug.Log($"[NetworkService] Master client switched to: {newMasterClient.NickName}");
        OnMasterClientChanged?.Invoke(newMasterClient.ActorNumber, newMasterClient.NickName);
    }

    public override void OnDisconnected(DisconnectCause cause)
    {
        Debug.Log($"[NetworkService] Disconnected: {cause}");

        if (_rejoining)
        {
            // First drop: try to get back into the same room with the same seat.
            // A failed attempt lands here again with the peer still disconnected,
            // and ReconnectAndRejoin refuses a second time only if nothing is left
            // to rejoin - so allow a few tries, then give up.
            if (_rejoinTries < MaxRejoinTries && PhotonNetwork.ReconnectAndRejoin())
            {
                _rejoinTries++;
                Debug.Log($"[NetworkService] Rejoining the lobby room (try {_rejoinTries})");
                OnRejoining?.Invoke(true);
                return;
            }
            _rejoinTries = 0;
            RejoinFailed(cause.ToString());
        }

        OnDisconnectedFromServer?.Invoke(cause.ToString());
    }

    private const int MaxRejoinTries = 3;
    private int _rejoinTries;

    // ============================================
    // PHOTON EVENT CALLBACK
    // ============================================

    public void OnEvent(EventData photonEvent)
    {
        Debug.Log($"[NetworkService] Received event {photonEvent.Code} from actor {photonEvent.Sender}");
        OnEventReceived?.Invoke(photonEvent.Code, photonEvent.CustomData, photonEvent.Sender);
    }
}
