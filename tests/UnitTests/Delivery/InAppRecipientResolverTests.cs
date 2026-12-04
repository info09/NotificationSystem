using BuildingBlocks.SharedKernel.Application;
using BuildingBlocks.SharedKernel.EndUserProfiles;
using Delivery.Application.InAppNotifications.Access;

namespace UnitTests.Delivery;

/// <summary>
/// Unit test phân giải Người nhận Thông báo trong ứng dụng từ Định danh chủ thể Keycloak (FR-25, ST-P14-07).
/// </summary>
public sealed class InAppRecipientResolverTests
{
    [Fact]
    public async Task ResolveExternalUserId_WithLinkedActiveProfile_ReturnsExternalUserId()
    {
        var provider = new FakeReferenceProvider(
            new EndUserProfileReference("ext-user-1", "User 1", "Active", null, null),
            forKeycloakSubject: "kc-sub-1");
        var resolver = new InAppRecipientResolver(provider);

        var result = await resolver.ResolveExternalUserIdAsync("kc-sub-1", CancellationToken.None);

        Assert.Equal(AppStatus.Ok, result.Status);
        Assert.Equal("ext-user-1", result.Value);
    }

    [Fact]
    public async Task ResolveExternalUserId_WithoutSubject_ReturnsUnauthorized()
    {
        var resolver = new InAppRecipientResolver(new FakeReferenceProvider(null, null));

        var result = await resolver.ResolveExternalUserIdAsync("  ", CancellationToken.None);

        Assert.Equal(AppStatus.Unauthorized, result.Status);
    }

    [Fact]
    public async Task ResolveExternalUserId_WhenSubjectNotLinked_ReturnsForbidden()
    {
        var resolver = new InAppRecipientResolver(new FakeReferenceProvider(null, "kc-sub-1"));

        var result = await resolver.ResolveExternalUserIdAsync("kc-sub-unknown", CancellationToken.None);

        Assert.Equal(AppStatus.Forbidden, result.Status);
    }

    [Fact]
    public async Task ResolveExternalUserId_WhenProfileLocked_ReturnsForbidden()
    {
        var provider = new FakeReferenceProvider(
            new EndUserProfileReference("ext-user-1", "User 1", "Locked", null, null),
            forKeycloakSubject: "kc-sub-1");
        var resolver = new InAppRecipientResolver(provider);

        var result = await resolver.ResolveExternalUserIdAsync("kc-sub-1", CancellationToken.None);

        Assert.Equal(AppStatus.Forbidden, result.Status);
    }

    private sealed class FakeReferenceProvider : IEndUserProfileReferenceProvider
    {
        private readonly EndUserProfileReference? _reference;
        private readonly string? _forKeycloakSubject;

        public FakeReferenceProvider(EndUserProfileReference? reference, string? forKeycloakSubject)
        {
            _reference = reference;
            _forKeycloakSubject = forKeycloakSubject;
        }

        public Task<EndUserProfileReference?> GetByExternalUserIdAsync(string externalUserId, CancellationToken cancellationToken) =>
            Task.FromResult<EndUserProfileReference?>(null);

        public Task<EndUserProfileReference?> GetByKeycloakSubjectAsync(string keycloakSubject, CancellationToken cancellationToken) =>
            Task.FromResult(string.Equals(keycloakSubject, _forKeycloakSubject, StringComparison.Ordinal) ? _reference : null);
    }
}
