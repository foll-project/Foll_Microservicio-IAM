using System.Reflection;
using foll_iam.IAM.Application.Internal.CommandServices;
using foll_iam.IAM.Application.Internal.QueryServices;
using foll_iam.IAM.Application.OutboundServices;
using foll_iam.IAM.Domain.Model.Entities;
using foll_iam.IAM.Domain.Repositories;
using foll_iam.IAM.Domain.Services;
using foll_iam.IAM.Infrastructure.Hashing;
using foll_iam.IAM.Interfaces.REST;
using foll_iam.Shared.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace Sprint.Bdd;

public sealed class ServiceFixture : ScenarioFixture
{
    private readonly Mock<IUserRepository> _users = new(MockBehavior.Strict);
    private readonly Mock<IUnitOfWork> _unit = new(MockBehavior.Strict);
    private readonly Mock<IUserEventService> _events = new(MockBehavior.Strict);
    private readonly Mock<ITokenService> _tokens = new(MockBehavior.Strict);
    private readonly BcryptHashingService _hashing = new();
    private User? _stored;
    private AccountDeletionRequest? _deletion;
    private int _saves;
    private int _published;
    protected override Assembly ControllerAssembly => typeof(AuthenticationController).Assembly;

    protected override void Register(IServiceCollection services)
    {
        services.AddSingleton<IUserCommandService>(new UserCommandService(_users.Object, _hashing, _unit.Object, _events.Object));
        services.AddSingleton<IUserQueryService>(new UserQueryService(_users.Object, _hashing, _tokens.Object));
    }

    public override void Prepare(string operation, bool valid)
    {
        _stored = new User("ana@example.com", _hashing.HashPassword("CorrectPassword!"), "Ana", "Perez", "999999999");
        typeof(User).GetProperty(nameof(User.UserId))!.SetValue(_stored, 7L);
        _users.Setup(r => r.FindByIdAsync(It.IsAny<long>())).ReturnsAsync((long id) => id == 7 ? _stored : null);
        _users.Setup(r => r.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync((string email) => email == _stored?.Email ? _stored : null);
        _users.Setup(r => r.ExistsByEmailAsync(It.IsAny<string>())).ReturnsAsync((string email) => email == _stored?.Email);
        _users.Setup(r => r.AddAsync(It.IsAny<User>())).Callback<User>(u => _stored = u).Returns(Task.CompletedTask);
        _users.Setup(r => r.FindAccountDeletionRequestByUserIdAsync(It.IsAny<long>())).ReturnsAsync((long id) => id == 7 ? _deletion : null);
        _users.Setup(r => r.AddAccountDeletionRequestAsync(It.IsAny<AccountDeletionRequest>())).Callback<AccountDeletionRequest>(r => _deletion = r).Returns(Task.CompletedTask);
        _unit.Setup(u => u.CompleteAsync()).Callback(() => _saves++).Returns(Task.CompletedTask);
        _events.Setup(e => e.AccountDeletionRequestedAsync(It.IsAny<foll_iam.IAM.Application.IntegrationEvents.AccountDeletionRequestedIntegrationEvent>()))
            .Callback(() => _published++).Returns(Task.CompletedTask);
        _tokens.Setup(t => t.GenerateToken(It.IsAny<User>())).Returns("bdd-issued-token");

        switch (operation)
        {
            case "registro":
            case "normalizacion-registro":
                Method = HttpMethod.Post; Path = "/api/iam/auth/register"; Authenticate = false;
                var email = operation == "registro" ? (valid ? "new@example.com" : "ana@example.com") : (valid ? "NEW@EXAMPLE.COM" : "not-an-email");
                Body = new { email, password = "CorrectPassword!", firstName = "  Nueva  ", lastName = "  Persona  ", phoneNumber = " 988888888 " };
                VerifyDependencies = () =>
                {
                    Assert.Equal(valid ? 1 : 0, _saves);
                    Assert.Equal(0, _published);
                    if (valid)
                    {
                        Assert.Equal("new@example.com", _stored!.Email);
                        Assert.Equal("Nueva", _stored.FirstName);
                        Assert.Equal("Persona", _stored.LastName);
                        Assert.True(_hashing.VerifyPassword("CorrectPassword!", _stored.PasswordHash));
                        Assert.NotEqual("CorrectPassword!", _stored.PasswordHash);
                    }
                    else Assert.Equal("ana@example.com", _stored!.Email);
                };
                break;
            case "login":
                Method = HttpMethod.Post; Path = "/api/iam/auth/login"; Authenticate = false;
                Body = new { email = "ana@example.com", password = valid ? "CorrectPassword!" : "WrongPassword!" };
                Contract = valid ? json =>
                {
                    Assert.Equal(7, json.GetProperty("userId").GetInt64());
                    Assert.Equal("bdd-issued-token", json.GetProperty("token").GetString());
                    Assert.False(json.TryGetProperty("passwordHash", out _));
                } : json => Assert.True(json.TryGetProperty("message", out _));
                VerifyDependencies = () =>
                {
                    _tokens.Verify(t => t.GenerateToken(It.IsAny<User>()), valid ? Times.Once() : Times.Never());
                    Assert.Equal(0, _saves);
                };
                break;
            case "solicitud-eliminacion":
            case "solicitud-idempotente":
                Method = HttpMethod.Delete; Path = "/api/iam/auth";
                if (operation == "solicitud-idempotente") _deletion = AccountDeletionRequest.Create(7);
                var original = _deletion;
                Body = new { password = valid ? "CorrectPassword!" : "WrongPassword!" };
                Contract = valid ? json =>
                {
                    Assert.Equal(_deletion!.OperationId, json.GetProperty("operationId").GetGuid());
                    Assert.Equal("PendingPublication", json.GetProperty("status").GetString());
                } : json => Assert.True(json.TryGetProperty("message", out _));
                VerifyDependencies = () =>
                {
                    var writes = valid && original is null ? 1 : 0;
                    Assert.Equal(writes, _saves); Assert.Equal(writes, _published);
                    if (original is not null) Assert.Same(original, _deletion);
                    Assert.NotNull(_stored);
                };
                break;
            case "estado-eliminacion":
                Path = "/api/iam/auth/account-deletion";
                if (valid) _deletion = AccountDeletionRequest.Create(7);
                Contract = valid ? json => Assert.Equal(_deletion!.OperationId, json.GetProperty("operationId").GetGuid())
                    : json => Assert.True(json.TryGetProperty("message", out _));
                VerifyDependencies = () =>
                {
                    _users.Verify(r => r.FindAccountDeletionRequestByUserIdAsync(7), Times.Once());
                    Assert.Equal(0, _saves);
                };
                break;
            case "consulta-usuario":
            case "destinatario-interno":
                Path = operation == "consulta-usuario" ? "/api/iam/users/7" : "/internal/iam/users/7/notification-recipient";
                UseServiceKey = operation == "destinatario-interno"; Authenticate = !UseServiceKey;
                if (!valid) _stored = null;
                if (valid) Contract = json =>
                {
                    Assert.Equal(7, json.GetProperty("userId").GetInt64());
                    Assert.Equal("Ana", json.GetProperty("firstName").GetString());
                    Assert.False(json.TryGetProperty("passwordHash", out _));
                    if (UseServiceKey) Assert.False(json.TryGetProperty("email", out _));
                };
                VerifyDependencies = () => { _users.Verify(r => r.FindByIdAsync(7), Times.Once()); Assert.Equal(0, _saves); };
                break;
            default: throw new ArgumentOutOfRangeException(nameof(operation), operation, "Funcionalidad desconocida");
        }
    }
}
