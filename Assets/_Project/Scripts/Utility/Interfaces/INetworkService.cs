using System;
using System.Collections.Generic;

/// <summary>
/// Interface for network service abstraction.
/// Hides Photon implementation details behind a clean API.
/// All parameters use primitives or simple types - no Photon types exposed.
/// </summary>
public interface INetworkService
{
    // ============================================
    // CONNECTION STATE
    // ============================================

    /// <summary>
    /// Whether the client is connected to the network.
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// Whether this client is the master/host client.
    /// </summary>
    bool IsMasterClient { get; }

    /// <summary>
    /// Local player's actor number (unique ID in room).
    /// </summary>
    int LocalPlayerId { get; }

    /// <summary>
    /// Local player's nickname.
    /// </summary>
    string LocalPlayerName { get; }

    /// <summary>
    /// Number of players currently in the room.
    /// </summary>
    int PlayerCount { get; }

    /// <summary>
    /// Current room name, or null if not in a room. For rooms created through
    /// <see cref="CreateRoom"/> or <see cref="QuickPlay"/> this is the room code.
    /// </summary>
    string CurrentRoomName { get; }

    /// <summary>
    /// The name of the player who created this room, while they have stepped out
    /// (dropped, seat still held); null when they are here or gone for good.
    /// </summary>
    string AwayHostName { get; }

    /// <summary>
    /// Whether the client is in a room. Being connected is not the same thing:
    /// after B2 a client sits connected on the main menu without a room.
    /// </summary>
    bool IsInRoom { get; }

    // ============================================
    // PLAYER INFO
    // ============================================

    /// <summary>
    /// Gets all player actor numbers in the room.
    /// </summary>
    IReadOnlyList<int> GetPlayerIds();

    /// <summary>
    /// Gets a player's nickname by actor number.
    /// </summary>
    /// <param name="actorNumber">Player's actor number</param>
    /// <returns>Nickname or null if not found</returns>
    string GetPlayerName(int actorNumber);

    /// <summary>
    /// Checks if a player is the master client.
    /// </summary>
    /// <param name="actorNumber">Player's actor number</param>
    /// <returns>True if player is master client</returns>
    bool IsPlayerMaster(int actorNumber);

    // ============================================
    // EVENTS - SENDING
    // ============================================

    /// <summary>
    /// Sends data to all players in the room.
    /// </summary>
    /// <param name="eventCode">Event code</param>
    /// <param name="data">Serializable data</param>
    void SendToAll(byte eventCode, object data);

    /// <summary>
    /// Sends data to specific players.
    /// </summary>
    /// <param name="eventCode">Event code</param>
    /// <param name="data">Serializable data</param>
    /// <param name="targetActorIds">Target player actor numbers</param>
    void SendToPlayers(byte eventCode, object data, int[] targetActorIds);

    /// <summary>
    /// Sends data to the master client.
    /// </summary>
    /// <param name="eventCode">Event code</param>
    /// <param name="data">Serializable data</param>
    void SendToMaster(byte eventCode, object data);

    // ============================================
    // CONNECTION MANAGEMENT
    // ============================================

    /// <summary>
    /// Connects to the network.
    /// </summary>
    void Connect();

    /// <summary>
    /// Disconnects from the network.
    /// </summary>
    void Disconnect();

    /// <summary>
    /// Loads a scene for all players (master client only).
    /// </summary>
    /// <param name="sceneName">Scene name to load</param>
    void LoadScene(string sceneName);

    // ============================================
    // ROOMS
    // ============================================

    /// <summary>
    /// Joins any open public room, hosting a new one if none is found. This is the
    /// whole of matchmaking: first player in becomes the host, the rest land on them.
    /// </summary>
    void QuickPlay();

    /// <summary>
    /// Creates a room under a freshly generated code, retrying if the code is taken.
    /// Read the code back from <see cref="CurrentRoomName"/> once joined.
    /// </summary>
    /// <param name="isPublic">
    /// True to make the room findable by <see cref="QuickPlay"/>. False for a private
    /// room reachable only by someone who was given the code.
    /// </param>
    void CreateRoom(bool isPublic);

    /// <summary>
    /// Joins an existing room by code. Input is normalised, so case and stray
    /// characters are the caller's convenience, not the caller's problem.
    /// Failures arrive on <see cref="OnRoomJoinFailed"/> with a readable message.
    /// </summary>
    void JoinRoom(string code);

    /// <summary>
    /// Leaves the current room but stays connected, ready to join another.
    /// </summary>
    void LeaveRoom();

    /// <summary>
    /// Opens or closes the room to new players (master client only). Closing on game
    /// start is what stops a late joiner being dragged into a game already running.
    /// </summary>
    void SetRoomOpen(bool open);

    /// <summary>
    /// Sets the local player's nickname.
    /// </summary>
    /// <param name="nickname">New nickname</param>
    void SetPlayerName(string nickname);

    /// <summary>
    /// Sets a room-wide shared property (e.g. the map seed), synced to all clients.
    /// </summary>
    void SetRoomProperty(string key, object value);

    /// <summary>
    /// Reads a room-wide shared property (null if absent or not in a room).
    /// </summary>
    object GetRoomProperty(string key);

    // ============================================
    // EVENTS - CALLBACKS
    // ============================================

    /// <summary>
    /// Fired when connected to the server.
    /// </summary>
    event Action OnConnectedToServer;

    /// <summary>
    /// Fired when disconnected from the server.
    /// </summary>
    event Action<string> OnDisconnectedFromServer;

    /// <summary>
    /// Fired when a player joins the room.
    /// Parameters: actorNumber, nickname
    /// </summary>
    event Action<int, string> OnPlayerJoined;

    /// <summary>
    /// Fired when a player leaves the room.
    /// Parameters: actorNumber, nickname
    /// </summary>
    event Action<int, string> OnPlayerLeft;

    /// <summary>
    /// Fired when the master client changes.
    /// Parameters: new master actorNumber, new master nickname
    /// </summary>
    event Action<int, string> OnMasterClientChanged;

    /// <summary>
    /// True while the connection dropped in the lobby and we are rejoining the same
    /// room (a phone that left the browser to send the invite link). False when the
    /// attempt ended either way.
    /// </summary>
    event Action<bool> OnRejoining;

    /// <summary>
    /// Fired when a network event is received.
    /// Parameters: eventCode, data, senderActorNumber
    /// </summary>
    event Action<byte, object, int> OnEventReceived;

    /// <summary>
    /// Fired when joined a room.
    /// </summary>
    event Action OnRoomJoined;

    /// <summary>
    /// Fired when the local client leaves a room but stays connected.
    /// </summary>
    event Action OnRoomLeft;

    /// <summary>
    /// Fired when failed to join or create a room.
    /// Parameters: error message, already phrased for display
    /// </summary>
    event Action<string> OnRoomJoinFailed;
}
