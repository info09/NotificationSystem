using Delivery.Application.Abstractions;
using Delivery.Application.DeliveryLogs;
using Delivery.Application.DeliveryLogs.GetNotificationDeliveryHistory;
using Delivery.Domain.DeliveryLogs;
using Microsoft.Extensions.Options;

namespace UnitTests.Delivery;

/// <summary>
/// Unit test cho use case lấy lịch sử gửi Thông báo.
/// </summary>
public sealed class GetNotificationDeliveryHistoryUseCaseTests
{
    /// <summary>
    /// Kiểm tra NotificationId rỗng trả về lỗi kiểm tra dữ liệu.
    /// </summary>
    [Fact]
    public async Task HandleAsync_WithEmptyNotificationId_ReturnsValidationError()
    {
        var useCase = CreateUseCase(new FakeDeliveryHistoryRepository());

        var result = await useCase.HandleAsync(
            new GetNotificationDeliveryHistoryQuery(Guid.Empty),
            CancellationToken.None);

        Assert.Equal(DeliveryHistoryAppStatus.ValidationError, result.Status);
        Assert.NotNull(result.ValidationErrors);
        Assert.True(result.ValidationErrors.ContainsKey("notificationId"));
    }

    /// <summary>
    /// Kiểm tra page hoặc pageSize không hợp lệ trả về lỗi kiểm tra dữ liệu.
    /// </summary>
    [Fact]
    public async Task HandleAsync_WithInvalidPaging_ReturnsValidationError()
    {
        var useCase = CreateUseCase(new FakeDeliveryHistoryRepository());

        var result = await useCase.HandleAsync(
            new GetNotificationDeliveryHistoryQuery(Guid.NewGuid(), Page: 0, PageSize: 101),
            CancellationToken.None);

        Assert.Equal(DeliveryHistoryAppStatus.ValidationError, result.Status);
        Assert.NotNull(result.ValidationErrors);
        Assert.True(result.ValidationErrors.ContainsKey("page"));
        Assert.True(result.ValidationErrors.ContainsKey("pageSize"));
    }

    /// <summary>
    /// Kiểm tra truy vấn hợp lệ trả về lịch sử gửi đã ánh xạ.
    /// </summary>
    [Fact]
    public async Task HandleAsync_WithValidQuery_ReturnsMappedHistory()
    {
        var notificationId = Guid.NewGuid();
        var log = NotificationDeliveryLog.Create(
            Guid.NewGuid(),
            notificationId,
            "Email",
            DeliveryAttemptResult.Success,
            null,
            0,
            "corr-1",
            DateTime.UtcNow.AddMinutes(-5));
        var attempt = DeliveryAttempt.Create(
            Guid.NewGuid(),
            notificationId,
            "Email",
            1,
            DeliveryAttemptResult.Success,
            null,
            "corr-1",
            DateTime.UtcNow.AddMinutes(-5));
        var repository = new FakeDeliveryHistoryRepository([log], [attempt], 1);
        var useCase = CreateUseCase(repository, retentionDays: 30);

        var result = await useCase.HandleAsync(
            new GetNotificationDeliveryHistoryQuery(notificationId, "Email", "Success", 2, 10),
            CancellationToken.None);

        Assert.Equal(DeliveryHistoryAppStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Single(result.Value!.Logs);
        Assert.Single(result.Value.Attempts.Items);
        Assert.Equal(1, result.Value.Attempts.TotalCount);
        Assert.Equal(2, result.Value.Attempts.Page);
        Assert.Equal(10, result.Value.Attempts.PageSize);
        Assert.Equal(notificationId, repository.LastNotificationId);
        Assert.Equal("Email", repository.LastChannel);
        Assert.Equal("Success", repository.LastResult);
        Assert.Equal(2, repository.LastPage);
        Assert.Equal(10, repository.LastPageSize);
        Assert.True(repository.LastFromUtc <= DateTime.UtcNow.AddDays(-29));
    }

    /// <summary>
    /// Kiểm tra RetentionDays không hợp lệ sẽ dùng mặc định 90 ngày.
    /// </summary>
    [Fact]
    public async Task HandleAsync_WithInvalidRetentionDays_UsesDefaultRetention()
    {
        var repository = new FakeDeliveryHistoryRepository();
        var useCase = CreateUseCase(repository, retentionDays: 0);

        var result = await useCase.HandleAsync(
            new GetNotificationDeliveryHistoryQuery(Guid.NewGuid()),
            CancellationToken.None);

        Assert.Equal(DeliveryHistoryAppStatus.Ok, result.Status);
        Assert.True(repository.LastFromUtc <= DateTime.UtcNow.AddDays(-89));
        Assert.True(repository.LastFromUtc >= DateTime.UtcNow.AddDays(-91));
    }

    private static GetNotificationDeliveryHistoryUseCase CreateUseCase(
        IDeliveryHistoryRepository repository,
        int retentionDays = 90)
    {
        return new GetNotificationDeliveryHistoryUseCase(
            repository,
            Options.Create(new DeliveryHistoryOptions { RetentionDays = retentionDays }));
    }

    private sealed class FakeDeliveryHistoryRepository : IDeliveryHistoryRepository
    {
        private readonly IReadOnlyList<NotificationDeliveryLog> _logs;
        private readonly IReadOnlyList<DeliveryAttempt> _attempts;
        private readonly int _totalCount;

        public FakeDeliveryHistoryRepository(
            IReadOnlyList<NotificationDeliveryLog>? logs = null,
            IReadOnlyList<DeliveryAttempt>? attempts = null,
            int totalCount = 0)
        {
            _logs = logs ?? [];
            _attempts = attempts ?? [];
            _totalCount = totalCount;
        }

        public Guid LastNotificationId { get; private set; }
        public DateTime LastFromUtc { get; private set; }
        public string? LastChannel { get; private set; }
        public string? LastResult { get; private set; }
        public int LastPage { get; private set; }
        public int LastPageSize { get; private set; }

        public Task<IReadOnlyList<NotificationDeliveryLog>> GetLogsByNotificationIdAsync(
            Guid notificationId,
            DateTime fromUtc,
            CancellationToken cancellationToken)
        {
            LastNotificationId = notificationId;
            LastFromUtc = fromUtc;
            return Task.FromResult(_logs);
        }

        public Task<(IReadOnlyList<DeliveryAttempt> Items, int TotalCount)> GetAttemptsByNotificationIdAsync(
            Guid notificationId,
            DateTime fromUtc,
            string? channel,
            string? result,
            int page,
            int pageSize,
            CancellationToken cancellationToken)
        {
            LastNotificationId = notificationId;
            LastFromUtc = fromUtc;
            LastChannel = channel;
            LastResult = result;
            LastPage = page;
            LastPageSize = pageSize;
            return Task.FromResult((_attempts, _totalCount));
        }
    }
}
