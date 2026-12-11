
# Início rápido: .NET

A implementação .NET está localizada em `src/dotnet/SecureRequest/` e utiliza uma API centralizada em `SecureRequestProcessor`.

O mesmo tipo oferece operações genéricas de criptografia e descriptografia. Não existem classes ou configurações separadas para cliente e servidor.

> O exemplo abaixo representa a API definida para a implementação em desenvolvimento. Confira os namespaces e tipos existentes no código do checkout antes de copiar o exemplo para uma aplicação.

## Requisitos

- SDK .NET 10.
- Projeto `SecureRequest` referenciado pela aplicação.
- Uma chave compatível com o algoritmo configurado.
- Um `IReplayProtectionStore` quando `RequireReplayProtection` estiver habilitado.

## Referência ao projeto

A partir de um projeto de exemplo em `examples/dotnet/SecureRequest.Example/`, a referência relativa esperada é:

```xml
<ItemGroup>
  <ProjectReference Include="../../../src/dotnet/SecureRequest/SecureRequest.csproj" />
</ItemGroup>
```

## Configuração e uso

O exemplo conceitual abaixo demonstra a configuração de AES-256-GCM, uma chave fictícia e o processador único:

```csharp
var options = new SecureRequestOptions
{
    Algorithm = SecureRequestAlgorithmType.Aes256Gcm,
    EnvelopeFormat = EnvelopeFormatType.NamedComponents,
    EnvelopeAuthentication = EnvelopeAuthenticationType.Aad,
    IncludeKeyId = true,
    RequireReplayProtection = true,
    RequestLifetime = TimeSpan.FromMinutes(5),
    AllowedClockSkew = TimeSpan.FromSeconds(30),
    Keys =
    [
        new SecureRequestKey
        {
            Id = "EXAMPLE_KEY_01",
            Value = Convert.FromHexString(
                "00112233445566778899AABBCCDDEEFF" +
                "00112233445566778899AABBCCDDEEFF")
        }
    ]
};

var processor = new SecureRequestProcessor(
    options,
    replayStore: replayStore);

var encrypted = await processor.EncryptAsync(
    new { Action = "GetUsers" });

if (!encrypted.IsSuccess)
{
    // Trate encrypted.ErrorCode e encrypted.ErrorMessage.
}

var decrypted = await processor.DecryptAsync<MyRequest>(
    encrypted.Data!);

if (!decrypted.IsSuccess)
{
    // Trate decrypted.ErrorCode e decrypted.ErrorMessage.
}
```

`replayStore` deve implementar `IReplayProtectionStore`. A implementação em memória destina-se a testes e demonstrações locais; em ambientes distribuídos, utilize um armazenamento atômico compartilhado.

## API principal

### `SecureRequestProcessor`

- `EncryptAsync<TData>(TData data, object? meta = null, CancellationToken cancellationToken = default)`: serializa e criptografa os dados, retornando `SecureRequestResult<string>`.
- `DecryptAsync<TData>(string encodedEnvelope, CancellationToken cancellationToken = default)`: valida e descriptografa o envelope, retornando `SecureRequestResult<TData>`.

### Configuração

`SecureRequestOptions` concentra algoritmo, formato do envelope, autenticação, chaves, validade, tolerância de relógio, inclusão de `keyId` e exigência de replay protection.

### Provedores e armazenamento

- `ISecureRequestAlgorithm`: contrato de criptografia customizada.
- `IReplayProtectionStore`: contrato para consumo atômico de `requestId`.

## Testes

Os testes .NET ficam em:

`src/dotnet/SecureRequest/SecureRequest.Tests/`

Execute a suíte com:

```bash
dotnet test src/dotnet/SecureRequest/SecureRequest.Tests/SecureRequest.Tests.csproj
```

## Segurança

Use HTTPS, armazene chaves fora do código-fonte e não trate metadados do cliente como prova de identidade. Leia também o [modelo de segurança](../architecture/security-model.md) e a [especificação do protocolo](../protocol/specification-v1.md).
