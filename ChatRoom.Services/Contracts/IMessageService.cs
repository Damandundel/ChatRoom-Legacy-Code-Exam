using System.Threading.Tasks;

namespace ChatRoom.Services.Contracts
{
    public interface IMessageService
    {
        /// <summary>
        /// Saves a message from <paramref name="ownerId"/> in the given room.
        /// Only members of the room may post.
        /// </summary>
        Task<MessageResult> CreateMessageAsync(int chatRoomId, string content, string ownerId);
    }
}
