using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IChatService
    {
        /// <summary>Returns the owner's user id, or null when the room does not exist.</summary>
        Task<string> GetOwnerIdAsync(int chatRoomId);

        Task<bool> IsMemberAsync(int chatRoomId, string userId);

        /// <summary>Returns the room's messages and members, or null when the room does not exist.</summary>
        Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId);

        /// <summary>Returns the room's id, name and owner username, or null when the room does not exist.</summary>
        Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId);

        /// <summary>Creates a room owned by <paramref name="ownerId"/>, who also becomes its first member.</summary>
        Task<int> SaveChatRoomAsync(string name, string ownerId);

        Task<bool> DeleteChatRoomAsync(int chatRoomId);

        Task<bool> EditChatRoomAsync(int chatRoomId, string name);
    }
}
