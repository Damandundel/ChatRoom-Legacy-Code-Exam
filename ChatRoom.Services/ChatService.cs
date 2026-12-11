using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;
using ChatRoom.Services.Models.Message;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class ChatService : IChatService
    {
        private readonly ApplicationDbContext dbContext;

        public ChatService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<string> GetOwnerIdAsync(int chatRoomId)
            => await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => c.OwnerId)
                .FirstOrDefaultAsync();

        public async Task<bool> IsMemberAsync(int chatRoomId, string userId)
            => await this.dbContext.ChatRoomsUsers
                .AnyAsync(cru => cru.ChatRoomId == chatRoomId && cru.ChatUserId == userId);

        public async Task<ChatRoomViewModel> GetChatDetailsAsync(int chatRoomId, string currentUserId)
        {
            string currentUserName = await this.dbContext.Users
                .Where(u => u.Id == currentUserId)
                .Select(u => u.UserName)
                .FirstOrDefaultAsync();

            return await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => new ChatRoomViewModel
                {
                    Id = c.Id,
                    CurrentUser = currentUserName,
                    OwnerId = c.OwnerId,
                    Messages = c.Messages
                        .OrderBy(m => m.Id)
                        .Select(m => new MessageViewModel
                        {
                            Content = m.Content,
                            Owner = m.Owner.UserName,
                        })
                        .ToList(),
                    Members = c.Members
                        .Select(m => m.ChatUser.UserName)
                        .ToList(),
                })
                .FirstOrDefaultAsync();
        }

        public async Task<ChatRoomModel> GetChatRoomAsync(int chatRoomId)
            => await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => new ChatRoomModel
                {
                    Id = c.Id,
                    Name = c.Name,
                    Owner = c.Owner.UserName,
                })
                .FirstOrDefaultAsync();

        public async Task<int> SaveChatRoomAsync(string name, string ownerId)
        {
            Data.ChatRoom room = new Data.ChatRoom
            {
                Name = name,
                OwnerId = ownerId,
            };

            room.Members.Add(new ChatRoomUser
            {
                ChatUserId = ownerId,
            });

            await this.dbContext.ChatRooms.AddAsync(room);
            await this.dbContext.SaveChangesAsync();

            return room.Id;
        }

        public async Task<bool> DeleteChatRoomAsync(int chatRoomId)
        {
            // Load the dependents so they are removed with the room on any provider,
            // not only where the database itself cascades the delete.
            Data.ChatRoom room = await this.dbContext.ChatRooms
                .Include(c => c.Members)
                .Include(c => c.Messages)
                .FirstOrDefaultAsync(c => c.Id == chatRoomId);
            if (room == null)
            {
                return false;
            }

            this.dbContext.ChatRooms.Remove(room);
            await this.dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> EditChatRoomAsync(int chatRoomId, string name)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            if (room == null)
            {
                return false;
            }

            room.Name = name;
            await this.dbContext.SaveChangesAsync();

            return true;
        }
    }
}
