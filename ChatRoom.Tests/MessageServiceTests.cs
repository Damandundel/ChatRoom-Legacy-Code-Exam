using System.Threading.Tasks;

using ChatRoom.Services;
using ChatRoom.Services.Contracts;

using Microsoft.EntityFrameworkCore;

using NUnit.Framework;

namespace ChatRoom.Tests
{
    public class MessageServiceTests : UnitTestsBase
    {
        private IMessageService messageService;

        [SetUp]
        public void SetUp()
        {
            this.messageService = new MessageService(this.dbContext);
        }

        [Test]
        public async Task Test_SaveComment_AddsCorrectly()
        {
            // Arrange
            int roomId = this.testDb.UniChatRoom.Id;
            string ownerId = this.testDb.GuestUser.Id;
            int messagesBefore = await this.dbContext.Messages.CountAsync();

            // Act
            MessageResult result = await this.messageService.CreateMessageAsync(roomId, "Hi all!", ownerId);

            // Assert
            Assert.That(result, Is.EqualTo(MessageResult.Success));
            using var verifyContext = this.testDb.CreateDbContext();
            Assert.That(await verifyContext.Messages.CountAsync(), Is.EqualTo(messagesBefore + 1));

            var saved = await verifyContext.Messages.SingleAsync(m => m.Content == "Hi all!");
            Assert.That(saved.ChatRoomId, Is.EqualTo(roomId));
            Assert.That(saved.OwnerId, Is.EqualTo(ownerId));
        }

        [Test]
        public async Task Test_SaveComment_RejectsNonMember()
        {
            int messagesBefore = await this.dbContext.Messages.CountAsync();

            MessageResult result = await this.messageService
                .CreateMessageAsync(this.testDb.LondonChatRoom.Id, "Let me in", this.testDb.UserMaria.Id);

            Assert.That(result, Is.EqualTo(MessageResult.NotMember));
            Assert.That(await this.dbContext.Messages.CountAsync(), Is.EqualTo(messagesBefore));
        }

        [Test]
        public async Task Test_SaveComment_RejectsMissingRoom()
        {
            int messagesBefore = await this.dbContext.Messages.CountAsync();

            MessageResult result = await this.messageService
                .CreateMessageAsync(999, "Anyone?", this.testDb.GuestUser.Id);

            Assert.That(result, Is.EqualTo(MessageResult.RoomNotFound));
            Assert.That(await this.dbContext.Messages.CountAsync(), Is.EqualTo(messagesBefore));
        }
    }
}
