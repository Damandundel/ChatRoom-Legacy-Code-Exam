namespace ChatRoom.Services
{
    /// <summary>
    /// Outcome of an attempt to post a message to a chat room.
    /// </summary>
    public enum MessageResult
    {
        Success,
        RoomNotFound,
        NotMember,
    }
}
