using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class MessageService : IMessageService
    {
        private readonly ApplicationDbContext dbContext;

        public MessageService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<MessageResult> CreateMessageAsync(int chatRoomId, string content, string ownerId)
        {
            if (!await this.dbContext.ChatRooms.AnyAsync(c => c.Id == chatRoomId))
            {
                return MessageResult.RoomNotFound;
            }

            bool isMember = await this.dbContext.ChatRoomsUsers
                .AnyAsync(cru => cru.ChatRoomId == chatRoomId && cru.ChatUserId == ownerId);
            if (!isMember)
            {
                return MessageResult.NotMember;
            }

            Message message = new Message
            {
                Content = content,
                ChatRoomId = chatRoomId,
                OwnerId = ownerId,
            };

            await this.dbContext.Messages.AddAsync(message);
            await this.dbContext.SaveChangesAsync();

            return MessageResult.Success;
        }
    }
}
