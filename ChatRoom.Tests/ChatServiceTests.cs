using System.Linq;
using System.Threading.Tasks;

using ChatRoom.Data;
using ChatRoom.Services;
using ChatRoom.Services.Contracts;
using ChatRoom.Services.Models.ChatRoom;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    [TestFixture]
    public class ChatServiceTests : UnitTestsBase
    {
        private IChatService chatService;

        [SetUp]
        public void SetUp()
        {
            this.chatService = new ChatService(this.dbContext);
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsCorrectInfo()
        {
            // Arrange
            var room = this.testDb.LondonChatRoom;
            this.dbContext.Messages.AddRange(
                new Message { Content = "First", ChatRoomId = room.Id, OwnerId = this.testDb.GuestUser.Id },
                new Message { Content = "Second", ChatRoomId = room.Id, OwnerId = this.testDb.GuestUserTwo.Id });
            await this.dbContext.SaveChangesAsync();

            // Act
            ChatRoomViewModel details = await this.chatService
                .GetChatDetailsAsync(room.Id, this.testDb.GuestUserTwo.Id);

            // Assert
            Assert.That(details, Is.Not.Null);
            Assert.That(details.Id, Is.EqualTo(room.Id));
            Assert.That(details.OwnerId, Is.EqualTo(this.testDb.GuestUser.Id));
            Assert.That(details.CurrentUser, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
            Assert.That(details.Messages.Select(m => m.Content), Is.EqualTo(new[] { "First", "Second" }));
            Assert.That(details.Messages.Select(m => m.Owner),
                Is.EqualTo(new[] { this.testDb.GuestUser.UserName, this.testDb.GuestUserTwo.UserName }));
            Assert.That(details.Members, Is.EquivalentTo(new[]
            {
                this.testDb.GuestUser.UserName,
                this.testDb.GuestUserTwo.UserName,
            }));
        }

        [Test]
        public async Task Test_GetChatDetails_ReturnsNullForMissingRoom()
        {
            ChatRoomViewModel details = await this.chatService
                .GetChatDetailsAsync(999, this.testDb.GuestUser.Id);

            Assert.That(details, Is.Null);
        }

        [Test]
        public async Task Test_GetChatRoom_ReturnsNameAndOwner()
        {
            ChatRoomModel room = await this.chatService.GetChatRoomAsync(this.testDb.UniChatRoom.Id);

            Assert.That(room, Is.Not.Null);
            Assert.That(room.Id, Is.EqualTo(this.testDb.UniChatRoom.Id));
            Assert.That(room.Name, Is.EqualTo(this.testDb.UniChatRoom.Name));
            Assert.That(room.Owner, Is.EqualTo(this.testDb.GuestUserTwo.UserName));
        }

        [Test]
        public async Task Test_GetOwnerIdAndIsMember_ReturnCorrectValues()
        {
            int roomId = this.testDb.LondonChatRoom.Id;

            Assert.That(await this.chatService.GetOwnerIdAsync(roomId), Is.EqualTo(this.testDb.GuestUser.Id));
            Assert.That(await this.chatService.GetOwnerIdAsync(999), Is.Null);
            Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.GuestUserTwo.Id), Is.True);
            Assert.That(await this.chatService.IsMemberAsync(roomId, this.testDb.UserMaria.Id), Is.False);
        }

        [Test]
        public async Task Test_SaveChatRoom_AddsCorrectly()
        {
            // Arrange
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();
            string ownerId = this.testDb.UserMaria.Id;

            // Act
            int newRoomId = await this.chatService.SaveChatRoomAsync("Maria's Room", ownerId);

            // Assert
            using var verifyContext = this.testDb.CreateDbContext();
            Assert.That(await verifyContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore + 1));

            Data.ChatRoom saved = await verifyContext.ChatRooms.FindAsync(newRoomId);
            Assert.That(saved, Is.Not.Null);
            Assert.That(saved.Name, Is.EqualTo("Maria's Room"));
            Assert.That(saved.OwnerId, Is.EqualTo(ownerId));

            var members = await verifyContext.ChatRoomsUsers
                .Where(cru => cru.ChatRoomId == newRoomId)
                .Select(cru => cru.ChatUserId)
                .ToListAsync();
            Assert.That(members, Is.EqualTo(new[] { ownerId }), "The owner should be the only member.");
        }

        [Test]
        public async Task Test_DeleteChatRoom_RemovesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.LondonChatRoom.Id;
            this.dbContext.Messages.Add(new Message
            {
                Content = "Bye",
                ChatRoomId = roomId,
                OwnerId = this.testDb.GuestUser.Id,
            });
            await this.dbContext.SaveChangesAsync();
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();

            // Act
            bool deleted = await this.chatService.DeleteChatRoomAsync(roomId);

            // Assert
            Assert.That(deleted, Is.True);
            using var verifyContext = this.testDb.CreateDbContext();
            Assert.That(await verifyContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore - 1));
            Assert.That(await verifyContext.ChatRooms.FindAsync(roomId), Is.Null);
            Assert.That(await verifyContext.Messages.AnyAsync(m => m.ChatRoomId == roomId), Is.False);
            Assert.That(await verifyContext.ChatRoomsUsers.AnyAsync(cru => cru.ChatRoomId == roomId), Is.False);
            Assert.That(await verifyContext.ChatRooms.FindAsync(this.testDb.UniChatRoom.Id), Is.Not.Null,
                "Other rooms must not be affected.");
        }

        [Test]
        public async Task Test_DeleteChatRoom_ReturnsFalseForMissingRoom()
        {
            int roomsBefore = await this.dbContext.ChatRooms.CountAsync();

            bool deleted = await this.chatService.DeleteChatRoomAsync(999);

            Assert.That(deleted, Is.False);
            Assert.That(await this.dbContext.ChatRooms.CountAsync(), Is.EqualTo(roomsBefore));
        }

        [Test]
        public async Task Test_EditChatRoom_ChangesCorrectly()
        {
            // Arrange
            int roomId = this.testDb.UniChatRoom.Id;

            // Act
            bool edited = await this.chatService.EditChatRoomAsync(roomId, "Renamed Group");

            // Assert
            Assert.That(edited, Is.True);
            using var verifyContext = this.testDb.CreateDbContext();
            Data.ChatRoom room = await verifyContext.ChatRooms.FindAsync(roomId);
            Assert.That(room.Name, Is.EqualTo("Renamed Group"));
            Assert.That(room.OwnerId, Is.EqualTo(this.testDb.GuestUserTwo.Id), "Owner must not change.");
        }

        [Test]
        public async Task Test_EditChatRoom_ReturnsFalseForMissingRoom()
        {
            bool edited = await this.chatService.EditChatRoomAsync(999, "Nothing");

            Assert.That(edited, Is.False);
        }
    }
}
