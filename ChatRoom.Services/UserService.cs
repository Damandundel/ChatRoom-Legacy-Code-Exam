using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

namespace ChatRoom.Services
{
    public class UserService : IUserService
    {
        private readonly ApplicationDbContext dbContext;

        public UserService(ApplicationDbContext context)
        {
            this.dbContext = context;
        }

        public async Task<UserFormModel> GetUsersToAddAsync(int chatRoomId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            if (room == null)
            {
                return null;
            }

            var users = await this.dbContext.Users
                .Where(u => !this.dbContext.ChatRoomsUsers
                    .Any(cru => cru.ChatRoomId == chatRoomId && cru.ChatUserId == u.Id))
                .OrderBy(u => u.UserName)
                .Select(u => new UserModel
                {
                    Id = u.Id,
                    UserName = u.UserName,
                })
                .ToListAsync();

            return new UserFormModel
            {
                Id = room.Id,
                RoomName = room.Name,
                Users = users,
            };
        }

        public async Task<UserFormModel> GetUsersToRemoveAsync(int chatRoomId)
        {
            Data.ChatRoom room = await this.dbContext.ChatRooms.FindAsync(chatRoomId);
            if (room == null)
            {
                return null;
            }

            var users = await this.dbContext.ChatRoomsUsers
                .Where(cru => cru.ChatRoomId == chatRoomId && cru.ChatUserId != room.OwnerId)
                .OrderBy(cru => cru.ChatUser.UserName)
                .Select(cru => new UserModel
                {
                    Id = cru.ChatUserId,
                    UserName = cru.ChatUser.UserName,
                })
                .ToListAsync();

            return new UserFormModel
            {
                Id = room.Id,
                RoomName = room.Name,
                Users = users,
            };
        }

        public async Task<MembershipResult> AddUserToRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult check = await this.ValidateAsync(chatRoomId, userId, currentUserId);
            if (check != MembershipResult.Success)
            {
                return check;
            }

            if (await this.IsMemberAsync(chatRoomId, userId))
            {
                return MembershipResult.AlreadyMember;
            }

            await this.dbContext.ChatRoomsUsers.AddAsync(new ChatRoomUser
            {
                ChatRoomId = chatRoomId,
                ChatUserId = userId,
            });
            await this.dbContext.SaveChangesAsync();

            return MembershipResult.Success;
        }

        public async Task<MembershipResult> RemoveUserFromRoomAsync(int chatRoomId, string userId, string currentUserId)
        {
            MembershipResult check = await this.ValidateAsync(chatRoomId, userId, currentUserId);
            if (check != MembershipResult.Success)
            {
                return check;
            }

            if (userId == currentUserId)
            {
                return MembershipResult.CannotRemoveOwner;
            }

            ChatRoomUser membership = await this.dbContext.ChatRoomsUsers
                .FirstOrDefaultAsync(cru => cru.ChatRoomId == chatRoomId && cru.ChatUserId == userId);
            if (membership == null)
            {
                return MembershipResult.NotMember;
            }

            this.dbContext.ChatRoomsUsers.Remove(membership);
            await this.dbContext.SaveChangesAsync();

            return MembershipResult.Success;
        }

        // Shared checks: the room exists, the caller owns it, and the target user exists.
        private async Task<MembershipResult> ValidateAsync(int chatRoomId, string userId, string currentUserId)
        {
            string ownerId = await this.dbContext.ChatRooms
                .Where(c => c.Id == chatRoomId)
                .Select(c => c.OwnerId)
                .FirstOrDefaultAsync();
            if (ownerId == null)
            {
                return MembershipResult.RoomNotFound;
            }

            if (ownerId != currentUserId)
            {
                return MembershipResult.NotOwner;
            }

            if (string.IsNullOrEmpty(userId) || !await this.dbContext.Users.AnyAsync(u => u.Id == userId))
            {
                return MembershipResult.UserNotFound;
            }

            return MembershipResult.Success;
        }

        private Task<bool> IsMemberAsync(int chatRoomId, string userId)
            => this.dbContext.ChatRoomsUsers
                .AnyAsync(cru => cru.ChatRoomId == chatRoomId && cru.ChatUserId == userId);
    }
}
