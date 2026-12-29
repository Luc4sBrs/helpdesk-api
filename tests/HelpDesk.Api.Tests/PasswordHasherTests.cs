using HelpDesk.Api.Services;
using Xunit;

namespace HelpDesk.Api.Tests;

public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void Hash_NaoArmazenaSenhaEmTextoPlano_EVerificaCorretamente()
    {
        var hash = _hasher.Hash("senhaSegura123");

        Assert.NotEqual("senhaSegura123", hash);
        Assert.StartsWith("v1.", hash);
        Assert.True(_hasher.Verify("senhaSegura123", hash));
        Assert.False(_hasher.Verify("outraSenha", hash));
    }

    [Fact]
    public void Hash_GeraSalDiferenteParaMesmaSenha()
    {
        Assert.NotEqual(_hasher.Hash("senhaSegura123"), _hasher.Hash("senhaSegura123"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("v1.invalido")]
    public void Verify_RetornaFalsoParaHashMalformado(string hash)
    {
        Assert.False(_hasher.Verify("senha", hash));
    }
}
