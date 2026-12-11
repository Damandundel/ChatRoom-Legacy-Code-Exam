using System.Threading.Tasks;

using ChatRoom.Services.Models.ChatRoom;

namespace ChatRoom.Services.Contracts
{
    public interface IUserService
    {
        /// <summary>
        /// Returns the room with every user who is not yet a member of it,
        /// or null when the room does not exist.
        /// </summary>
        Task<UserFormModel> GetUsersToAddAsync(int chatRoomId);

        /// <summary>
        /// Returns the room with its members that can be removed (everyone except the owner),
        /// or null when the room does not exist.
        /// </summary>
        Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId);

        /// <summary>Adds <paramref name="userId"/> to the room if <paramref name="currentUserId"/> owns it.</summary>
        Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId);

        /// <summary>Removes <paramref name="userId"/> from the room if <paramref name="currentUserId"/> owns it.</summary>
        Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId);
    }
}
