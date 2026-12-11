using System.Threading.Tasks;

using ChatRoom.Services.Models.Home;

namespace ChatRoom.Services.Contracts
{
    public interface IHomeService
    {
        /// <summary>Returns the chat rooms the given user is a member of.</summary>
        Task<HomeViewModel> GetUserChatRoomsAsync(string userId);
    }
}
