using Administration.Domain;

namespace UnitTests.Administration;

/// <summary>
/// Unit test cho thực thể bản ghi yêu cầu Gửi lại Hàng đợi thư chết.
/// </summary>
public sealed class DeadLetterResendRequestRecordTests
{
    /// <summary>
    /// Kiểm tra tạo bản ghi hợp lệ gán đúng giá trị và trạng thái hoàn tất.
    /// </summary>
    [Fact]
    public void Create_WithValidData_ReturnsCompletedRecord()
    {
        var createdAtUtc = new DateTime(2026, 4, 28, 10, 0, 0, DateTimeKind.Utc);

        var record = DeadLetterResendRequestRecord.Create(
            " idem-1 ",
            " admin-1 ",
            " notifications.email.dlq ",
            " msg-1 ",
            createdAtUtc);

        Assert.NotEqual(Guid.Empty, record.Id);
        Assert.Equal("idem-1", record.IdempotencyKey);
        Assert.Equal("admin-1", record.ActorUserId);
        Assert.Equal("notifications.email.dlq", record.QueueName);
        Assert.Equal("msg-1", record.MessageId);
        Assert.Equal("Completed", record.Status);
        Assert.Equal(createdAtUtc, record.CreatedAtUtc);
        Assert.Equal(createdAtUtc, record.CompletedAtUtc);
        Assert.Null(record.ResultMessageId);
    }

    /// <summary>
    /// Kiểm tra thiếu trường bắt buộc sẽ ném ngoại lệ.
    /// </summary>
    [Theory]
    [InlineData("", "actor", "queue", "msg", "idempotencyKey")]
    [InlineData("idem", "", "queue", "msg", "actorUserId")]
    [InlineData("idem", "actor", "", "msg", "queueName")]
    [InlineData("idem", "actor", "queue", "", "messageId")]
    public void Create_WithMissingRequiredField_ThrowsArgumentException(
        string idempotencyKey,
        string actorUserId,
        string queueName,
        string messageId,
        string expectedParamName)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            DeadLetterResendRequestRecord.Create(idempotencyKey, actorUserId, queueName, messageId));

        Assert.Equal(expectedParamName, exception.ParamName);
    }

    /// <summary>
    /// Kiểm tra MarkCompleted cập nhật trạng thái và mã Thông điệp mới.
    /// </summary>
    [Fact]
    public void MarkCompleted_WithResultMessageId_UpdatesRecord()
    {
        var record = DeadLetterResendRequestRecord.Create("idem-1", "admin-1", "notifications.email.dlq", "msg-1");
        var resultMessageId = Guid.NewGuid();
        var completedAtUtc = new DateTime(2026, 4, 28, 11, 0, 0, DateTimeKind.Utc);

        record.MarkCompleted(resultMessageId, completedAtUtc);

        Assert.Equal("Completed", record.Status);
        Assert.Equal(resultMessageId, record.ResultMessageId);
        Assert.Equal(completedAtUtc, record.CompletedAtUtc);
    }
}
