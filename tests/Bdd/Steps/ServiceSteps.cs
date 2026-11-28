using Reqnroll;
using Xunit;

namespace Sprint.Bdd;

[Binding]
public sealed class ServiceSteps : IDisposable
{
    private readonly ServiceFixture _fixture = new();
    private static readonly Dictionary<(string Operation, string Context), bool> Conditions = new()
    {
        [("registro", "correo disponible")] = true,
        [("registro", "correo ya registrado")] = false,
        [("login", "contrasena correcta")] = true,
        [("login", "contrasena incorrecta")] = false,
        [("solicitud-eliminacion", "contrasena de eliminacion correcta")] = true,
        [("solicitud-eliminacion", "contrasena de eliminacion incorrecta")] = false,
        [("estado-eliminacion", "solicitud existente")] = true,
        [("estado-eliminacion", "solicitud ausente")] = false,
        [("consulta-usuario", "usuario existente")] = true,
        [("consulta-usuario", "usuario inexistente")] = false,
        [("destinatario-interno", "destinatario existente")] = true,
        [("destinatario-interno", "destinatario inexistente")] = false,
        [("normalizacion-registro", "email en mayusculas y nombres con espacios")] = true,
        [("normalizacion-registro", "email con formato invalido")] = false,
        [("solicitud-idempotente", "solicitud previa y contrasena correcta")] = true,
        [("solicitud-idempotente", "solicitud previa y contrasena incorrecta")] = false,
    };

    [Given(@"la funcionalidad ""([^""]*)"" en el contexto ""([^""]*)""")]
    public void Prepare(string operation, string context)
    {
        Assert.True(Conditions.TryGetValue((operation, context), out var valid),
            $"Contexto desconocido: {operation} / {context}");
        _fixture.Prepare(operation, valid);
    }

    [When("ejecuto la funcionalidad")]
    public Task Execute() => _fixture.ExecuteAsync();

    [Then(@"el resultado es ""([^""]*)""")]
    public void Result(string expected) => Assert.Equal(expected, _fixture.Result);

    [Then("se verifica el contrato y las interacciones")]
    public Task Verify() => _fixture.VerifyAsync();

    public void Dispose() => _fixture.Dispose();
}

