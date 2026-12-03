using Notification.Application.Notifications;
using Notification.Application.Notifications.CreateNotification;
using System.Linq.Expressions;
using DomainNotification = global::Notification.Domain.Notification;
using NotificationChannel = global::Notification.Domain.NotificationChannel;
using NotificationStatus = global::Notification.Domain.NotificationStatus;
using Recipient = global::Notification.Domain.Recipient;
using BuildingBlocks.SharedKernel.Application;
using Notification.Application.Notifications.Abstractions;

namespace UnitTests.Notification.Application;

public sealed class CreateNotificationUseCaseTests
{
    [Fact]
    public async Task HandleAsync_WithValidRequest_PersistsNotificationAndReturnsCreatedResult()
    {
        var repository = new FakeNotificationRepository();
        var outboxWriter = new FakeNotificationOutboxWriter();
        var useCase = new CreateNotificationUseCase(repository, outboxWriter);
        var request = new CreateNotificationAppRequest(
            IdempotencyKey: "idem-key-1",
            Recipient: "user@example.com",
            Channel: "email",
            Content: "Xin chao",
            NotificationTemplateId: null,
            Caller: new NotificationCallerContext("integration-client-1", ["IntegrationClient"]));

        var result = await useCase.HandleAsync(request, CancellationToken.None);

        Assert.Equal(AppStatus.Created, result.Status);
        Assert.NotNull(result.Value);
        Assert.NotEqual(Guid.Empty, result.Value!.NotificationId);
        Assert.Equal("Pending", result.Value.Status);
        Assert.NotNull(repository.AddedNotification);
        Assert.Equal(result.Value.NotificationId, repository.AddedNotification!.Id);
        Assert.Equal(1, repository.SaveChangesCallCount);
        Assert.Single(outboxWriter.AddedNotifications);
        Assert.Equal(result.Value.NotificationId, outboxWriter.AddedNotifications[0].Id);
    }

    [Fact]
    public async Task HandleAsync_WithExistingIdempotencyKey_ReturnsExistingNotificationWithoutCreatingDuplicate()
    {
        var existingNotification = DomainNotification.Create(
            Guid.NewGuid(),
            new Recipient("user@example.com"),
            NotificationChannel.Email,
            "Xin chao",
            null,
            "integration-client-1",
            "idem-key-1");
        var repository = new FakeNotificationRepository(existingNotification);
        var outboxWriter = new FakeNotificationOutboxWriter();
        var useCase = new CreateNotificationUseCase(repository, outboxWriter);
        var request = new CreateNotificationAppRequest(
            IdempotencyKey: "idem-key-1",
            Recipient: "user@example.com",
            Channel: "email",
            Content: "Xin chao",
            NotificationTemplateId: null,
            Caller: new NotificationCallerContext("integration-client-1", ["IntegrationClient"]));

        var result = await useCase.HandleAsync(request, CancellationToken.None);

        Assert.Equal(AppStatus.Ok, result.Status);
        Assert.NotNull(result.Value);
        Assert.Equal(existingNotification.Id, result.Value!.NotificationId);
        Assert.Null(repository.AddedNotification);
        Assert.Equal(0, repository.SaveChangesCallCount);
        Assert.Empty(outboxWriter.AddedNotifications);
    }

    [Fact]
    public async Task HandleAsync_WithNullRequest_ReturnsValidationError()
    {
        var repository = new FakeNotificationRepository();
        var useCase = new CreateNotificationUseCase(repository);

        var result = await useCase.HandleAsync(null, CancellationToken.None);

        Assert.Equal(AppStatus.ValidationError, result.Status);
        Assert.NotNull(result.ValidationErrors);
        Assert.Contains("request", result.ValidationErrors!.Keys);
    }

    [Fact]
    public async Task HandleAsync_WithInvalidFields_ReturnsValidationErrors()
    {
        var repository = new FakeNotificationRepository();
        var useCase = new CreateNotificationUseCase(repository);
        var request = new CreateNotificationAppRequest(
            IdempotencyKey: "",
            Recipient: "",
            Channel: "sms",
            Content: null,
            NotificationTemplateId: null,
            Caller: new NotificationCallerContext("integration-client-1", ["IntegrationClient"]));

        var result = await useCase.HandleAsync(request, CancellationToken.None);

        Assert.Equal(AppStatus.ValidationError, result.Status);
        Assert.NotNull(result.ValidationErrors);
        Assert.Contains("idempotencyKey", result.ValidationErrors!.Keys);
        Assert.Contains("recipient", result.ValidationErrors.Keys);
        Assert.Contains("channel", result.ValidationErrors.Keys);
        Assert.Contains("content", result.ValidationErrors.Keys);
    }

    [Fact]
    public async Task HandleAsync_WithMissingCallerScope_ReturnsValidationError()
    {
        var repository = new FakeNotificationRepository();
        var useCase = new CreateNotificationUseCase(repository);
        var request = new CreateNotificationAppRequest(
            IdempotencyKey: "idem-key-1",
            Recipient: "user@example.com",
            Channel: "email",
            Content: "Xin chao",
            NotificationTemplateId: null,
            Caller: new NotificationCallerContext(null, ["IntegrationClient"]));

        var result = await useCase.HandleAsync(request, CancellationToken.None);

        Assert.Equal(AppStatus.ValidationError, result.Status);
        Assert.NotNull(result.ValidationErrors);
        Assert.Contains("idempotencyScope", result.ValidationErrors!.Keys);
    }

    [Fact]
    public async Task HandleAsync_WithInAppChannel_ParsesChannelAndCreatesNotification()
    {
        var repository = new FakeNotificationRepository();
        var useCase = new CreateNotificationUseCase(repository);
        var request = new CreateNotificationAppRequest(
            IdempotencyKey: "idem-key-2",
            Recipient: "user-1",
            Channel: "inapp",
            Content: "Hello",
            NotificationTemplateId: null,
            Caller: new NotificationCallerContext("integration-client-1", ["IntegrationClient"]));

        var result = await useCase.HandleAsync(request, CancellationToken.None);

        Assert.Equal(AppStatus.Created, result.Status);
        Assert.NotNull(repository.AddedNotification);
        Assert.Equal(NotificationChannel.InApp, repository.AddedNotification!.Channel);
    }

    private sealed class FakeNotificationOutboxWriter : INotificationOutboxWriter
    {
        public List<DomainNotification> AddedNotifications { get; } = [];

        public void AddNotificationCreated(DomainNotification notification)
        {
            AddedNotifications.Add(notification);
        }
    }

    private sealed class FakeNotificationRepository : INotificationRepository
    {
        private readonly IReadOnlyList<DomainNotification> _existingNotifications;

        public FakeNotificationRepository(params DomainNotification[] existingNotifications)
        {
            _existingNotifications = existingNotifications;
        }

        public DomainNotification? AddedNotification { get; private set; }

        public int SaveChangesCallCount { get; private set; }

        public Task<(IReadOnlyList<DomainNotification> Items, int TotalCount)> GetPagedAsync(
            NotificationStatus? status,
            NotificationChannel? channel,
            DateTime? createdFromUtc,
            DateTime? createdToUtc,
            int page,
            int pageSize,
            string? scopeRestriction,
            CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task<DomainNotification?> GetByIdForScopeAsync(Guid id, string? scopeRestriction, CancellationToken cancellationToken)
            => throw new NotImplementedException();

        public Task<IReadOnlyDictionary<NotificationStatus, int>> GetStatusCountsAsync(string? scopeRestriction, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyDictionary<NotificationStatus, int>>(new Dictionary<NotificationStatus, int>());

        public Task<DomainNotification> AddAsync(DomainNotification entity, CancellationToken cancellationToken = default)
        {
            AddedNotification = entity;
            return Task.FromResult(entity);
        }

        public Task DeleteAsync(DomainNotification entity, CancellationToken cancellationToken = default)
            => throw new NotImplementedException();

        public Task<IEnumerable<DomainNotification>> FindAsync(Expression<Func<DomainNotification, bool>> predicate, CancellationToken cancellationToken = default)
        {
            var compiled = predicate.Compile();
            return Task.FromResult(_existingNotifications.Where(compiled));
        }

        public Task<IEnumerable<DomainNotification>> GetAllAsync(CancellationToken cancellationToken = default)
            => throw new NotImplementedException();

        public Task<DomainNotification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
            => Task.FromResult(_existingNotifications.FirstOrDefault(n => n.Id == id));

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesCallCount++;
            return Task.FromResult(1);
        }

        public Task UpdateAsync(DomainNotification entity, CancellationToken cancellationToken = default)
            => throw new NotImplementedException();

        public void Detach(DomainNotification entity)
        {
            throw new NotImplementedException();
        }
    }
}
