using Administration.Domain;

namespace UnitTests.Administration;

/// <summary>
/// Unit test cho thực thể Nhật ký kiểm toán.
/// </summary>
public sealed class AuditLogRecordTests
{
    /// <summary>
    /// Kiểm tra tạo bản ghi hợp lệ gán đúng giá trị và chuẩn hóa chuỗi.
    /// </summary>
    [Fact]
    public void Create_WithValidData_ReturnsRecord()
    {
        var occurredAtUtc = new DateTime(2026, 4, 28, 10, 0, 0, DateTimeKind.Utc);

        var record = AuditLogRecord.Create(
            " admin-1 ",
            " SystemAdministrator ",
            " CreateNotificationTemplate ",
            " NotificationTemplate ",
            " target-1 ",
            " Success ",
            " reason ",
            " corr-1 ",
            """{"key":"value"}""",
            occurredAtUtc);

        Assert.NotEqual(Guid.Empty, record.Id);
        Assert.Equal("admin-1", record.ActorUserId);
        Assert.Equal("SystemAdministrator", record.ActorRole);
        Assert.Equal("CreateNotificationTemplate", record.Action);
        Assert.Equal("NotificationTemplate", record.TargetType);
        Assert.Equal("target-1", record.TargetId);
        Assert.Equal("Success", record.Result);
        Assert.Equal("reason", record.Reason);
        Assert.Equal("corr-1", record.CorrelationId);
        Assert.Equal("""{"key":"value"}""", record.MetadataJson);
        Assert.Equal(occurredAtUtc, record.OccurredAtUtc);
    }

    /// <summary>
    /// Kiểm tra trường tùy chọn rỗng được chuẩn hóa thành null.
    /// </summary>
    [Fact]
    public void Create_WithOptionalWhitespace_NormalizesToNull()
    {
        var record = AuditLogRecord.Create(
            "admin-1",
            " ",
            "ResendDeadLetterMessage",
            "DeadLetterQueue",
            "msg-1",
            "Success",
            " ",
            " ",
            " ");

        Assert.Equal(string.Empty, record.ActorRole);
        Assert.Null(record.Reason);
        Assert.Null(record.CorrelationId);
        Assert.Null(record.MetadataJson);
    }

    /// <summary>
    /// Kiểm tra thiếu trường bắt buộc sẽ ném ngoại lệ.
    /// </summary>
    [Theory]
    [InlineData("", "Role", "Action", "TargetType", "TargetId", "Result", "actorUserId")]
    [InlineData("actor", "Role", "", "TargetType", "TargetId", "Result", "action")]
    [InlineData("actor", "Role", "Action", "", "TargetId", "Result", "targetType")]
    [InlineData("actor", "Role", "Action", "TargetType", "", "Result", "targetId")]
    [InlineData("actor", "Role", "Action", "TargetType", "TargetId", "", "result")]
    public void Create_WithMissingRequiredField_ThrowsArgumentException(
        string actorUserId,
        string actorRole,
        string action,
        string targetType,
        string targetId,
        string result,
        string expectedParamName)
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            AuditLogRecord.Create(actorUserId, actorRole, action, targetType, targetId, result));

        Assert.Equal(expectedParamName, exception.ParamName);
    }
}
