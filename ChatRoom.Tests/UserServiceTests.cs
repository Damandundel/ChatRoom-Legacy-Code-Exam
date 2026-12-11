using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    public class UserServiceTests : UnitTestsBase
    {
        private IUserService userService;

        [SetUp]
        public void SetUp()
        {
            this.userService = new UserService(this.dbContext);
        }

        // --- Candidate lists ---

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsCorrectUsers()
        {
            // London has GuestUser and GuestUserTwo, so only Maria can be added.
            UserFormModel model = await this.userService.GetUsersToAddAsync(this.testDb.LondonChatRoom.Id);

            Assert.That(model, Is.Not.Null);
            Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.UserMaria.Id }));
            Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.UserMaria.UserName));
        }

        [Test]
        public async Task Test_GetUsersToAdd_ReturnsNullForMissingRoom()
        {
            Assert.That(await this.userService.GetUsersToAddAsync(999), Is.Null);
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsCorrectUsers()
        {
            // London is owned by GuestUser; the owner is not offered for removal.
            UserFormModel model = await this.userService.GetUsersToRemoveAsync(this.testDb.LondonChatRoom.Id);

            Assert.That(model, Is.Not.Null);
            Assert.That(model.Id, Is.EqualTo(this.testDb.LondonChatRoom.Id));
            Assert.That(model.RoomName, Is.EqualTo(this.testDb.LondonChatRoom.Name));
            Assert.That(model.Users.Select(u => u.Id), Is.EqualTo(new[] { this.testDb.GuestUserTwo.Id }));
            Assert.That(model.Users.Single().UserName, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
        }

        [Test]
        public async Task Test_GetUsersToRemove_ReturnsNullForMissingRoom()
        {
            Assert.That(await this.userService.GetUsersToRemoveAsync(999), Is.Null);
        }

        // --- Adding ---

        [Test]
        public async Task Test_AddUserToRoom_AddsCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string mariaId = this.testDb.UserMaria.Id;

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, mariaId, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            using var verifyContext = this.testDb.CreateDbContext();
            Assert.That(await verifyContext.ChatRoomsUsers
                .AnyAsync(cru => cru.ChatRoomId == roomId && cru.ChatUserId == mariaId), Is.True);
            Assert.That(await verifyContext.ChatRoomsUsers.CountAsync(cru => cru.ChatRoomId == roomId), Is.EqualTo(3));

            UserFormModel toAdd = await this.userService.GetUsersToAddAsync(roomId);
            Assert.That(toAdd.Users, Is.Empty, "Maria must no longer be a candidate.");
        }

        [Test]
        public async Task Test_AddUserToRoom_DuplicateIsRejected()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            int membersBefore = await this.dbContext.ChatRoomsUsers.CountAsync(cru => cru.ChatRoomId == roomId);

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.AlreadyMember));
            Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(cru => cru.ChatRoomId == roomId),
                Is.EqualTo(membersBefore));
        }

        [Test]
        public async Task Test_AddUserToRoom_MissingRoomIsRejected()
        {
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(999, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
        }

        [Test]
        public async Task Test_AddUserToRoom_MissingUserIsRejected()
        {
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(this.testDb.LondonChatRoom.Id, "no-such-user", this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
        }

        [Test]
        public async Task Test_AddUserToRoom_NonOwnerIsRejected()
        {
            // GuestUserTwo is a member of London, but GuestUser owns it.
            int roomId = this.testDb.LondonChatRoom.Id;
            string mariaId = this.testDb.UserMaria.Id;

            MembershipResult result = await this.userService
                .AddUserToRoomAsync(roomId, mariaId, this.testDb.GuestUserTwo.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.dbContext.ChatRoomsUsers
                .AnyAsync(cru => cru.ChatRoomId == roomId && cru.ChatUserId == mariaId), Is.False);
        }

        // --- Removing ---

        [Test]
        public async Task Test_RemoveUserFromRoom_RemovesCorrectly()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string guestTwoId = this.testDb.GuestUserTwo.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, guestTwoId, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.Success));
            using var verifyContext = this.testDb.CreateDbContext();
            Assert.That(await verifyContext.ChatRoomsUsers
                .AnyAsync(cru => cru.ChatRoomId == roomId && cru.ChatUserId == guestTwoId), Is.False);
            Assert.That(await verifyContext.ChatRoomsUsers
                .AnyAsync(cru => cru.ChatRoomId == roomId && cru.ChatUserId == this.testDb.GuestUser.Id), Is.True,
                "The owner must stay a member.");
            Assert.That(await verifyContext.ChatRoomsUsers
                .AnyAsync(cru => cru.ChatRoomId == this.testDb.UniChatRoom.Id && cru.ChatUserId == guestTwoId), Is.True,
                "Membership in other rooms must not change.");
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NonMemberIsRejected()
        {
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(this.testDb.LondonChatRoom.Id, this.testDb.UserMaria.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotMember));
            Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_OwnerCannotBeRemoved()
        {
            int roomId = this.testDb.LondonChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;

            MembershipResult result = await this.userService.RemoveUserFromRoomAsync(roomId, ownerId, ownerId);

            Assert.That(result, Is.EqualTo(MembershipResult.CannotRemoveOwner));
            Assert.That(await this.dbContext.ChatRoomsUsers
                .AnyAsync(cru => cru.ChatRoomId == roomId && cru.ChatUserId == ownerId), Is.True);
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_MissingRoomOrUserIsRejected()
        {
            int membershipsBefore = await this.dbContext.ChatRoomsUsers.CountAsync();

            MembershipResult missingRoom = await this.userService
                .RemoveUserFromRoomAsync(999, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);
            MembershipResult missingUser = await this.userService
                .RemoveUserFromRoomAsync(this.testDb.LondonChatRoom.Id, "no-such-user", this.testDb.GuestUser.Id);

            Assert.That(missingRoom, Is.EqualTo(MembershipResult.RoomNotFound));
            Assert.That(missingUser, Is.EqualTo(MembershipResult.UserNotFound));
            Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(), Is.EqualTo(membershipsBefore));
        }

        [Test]
        public async Task Test_RemoveUserFromRoom_NonOwnerIsRejected()
        {
            // GuestUser is a member of Uni, but GuestUserTwo owns it.
            int roomId = this.testDb.UniChatRoom.Id;

            MembershipResult result = await this.userService
                .RemoveUserFromRoomAsync(roomId, this.testDb.GuestUserTwo.Id, this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MembershipResult.NotOwner));
            Assert.That(await this.dbContext.ChatRoomsUsers.CountAsync(cru => cru.ChatRoomId == roomId), Is.EqualTo(2));
        }
    }
}
