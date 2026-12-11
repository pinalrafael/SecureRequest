# Início rápido: .NET

A implementação .NET está localizada em `src/dotnet/SecureRequest/` e utiliza uma API centralizada em `SecureRequestProcessor`.

O mesmo tipo oferece operações genéricas de criptografia e descriptografia. Não existem classes ou configurações separadas para cliente e servidor.

## Requisitos

- SDK .NET 10.
- Projeto `SecureRequest` referenciado pela aplicação.
- Uma chave compatível com o algoritmo configurado.
- Uma implementação de `IReplayProtectionStore` somente quando desejar utilizar um armazenamento externo para replay protection.

Quando `RequireReplayProtection` está habilitado e nenhum armazenamento externo é informado, o processador cria automaticamente uma instância de `InMemoryReplayProtectionStore`.

## Referência ao projeto

A partir do projeto de exemplo localizado em `examples/dotnet/SecureRequest.Example/SecureRequest.Example/`, a referência relativa é:

```xml
<ItemGroup>
    <ProjectReference Include="../../../../src/dotnet/SecureRequest/SecureRequest/SecureRequest.csproj" />
</ItemGroup>
```

## Configuração e uso

O exemplo abaixo demonstra a configuração de AES-256-GCM, uma chave fictícia e a utilização do processador único.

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

var processor = new SecureRequestProcessor(options);

var encrypted = await processor.EncryptAsync(
    new { Action = "GetUsers" });

if (!encrypted.IsSuccess)
{
    // Trate encrypted.ErrorCode e encrypted.ErrorMessage.
    return;
}

var decrypted = await processor.DecryptAsync<MyRequest>(
    encrypted.Data!);

if (!decrypted.IsSuccess)
{
    // Trate decrypted.ErrorCode e decrypted.ErrorMessage.
    return;
}

// Utilize decrypted.Data.
```

A chave apresentada é exclusivamente ilustrativa. Em produção, utilize chaves geradas adequadamente e armazenadas em um mecanismo seguro de gerenciamento de segredos.

### Armazenamento de replay protection

A proteção contra repetição está habilitada por padrão na configuração apresentada.

Quando nenhum `IReplayProtectionStore` é informado, o processador utiliza automaticamente `InMemoryReplayProtectionStore`.

Essa implementação garante o consumo atômico dos identificadores dentro da instância do armazenamento, mas não compartilha estado entre processos ou servidores.

Para aplicações distribuídas, injete uma implementação de `IReplayProtectionStore` que utilize armazenamento compartilhado e operações atômicas.

Exemplo de construção com armazenamento externo:

```csharp
var processor = new SecureRequestProcessor(
    options,
    replayStore: distributedReplayStore);
```

`distributedReplayStore` representa uma implementação de `IReplayProtectionStore` fornecida pela aplicação.

## Integração com Dependency Injection

Em aplicações ASP.NET Core, recomenda-se registrar o processador como Singleton.

```csharp
builder.Services.AddSingleton(
    new SecureRequestProcessor(options));
```

Dessa forma, as requisições da aplicação compartilham a mesma instância do processador e, consequentemente, o mesmo armazenamento automático em memória.

Registros Transient ou Scoped podem criar processadores com armazenamentos independentes, permitindo que um mesmo `requestId` seja aceito por instâncias diferentes.

Em ambientes com múltiplos processos ou réplicas, utilize um armazenamento distribuído compartilhado. O registro Singleton, isoladamente, não fornece proteção contra repetição entre servidores.

Consulte [Lifecycle and Dependency Injection](../architecture/lifecycle-and-dependency-injection.md) para mais detalhes.

## API principal

### `SecureRequestProcessor`

O processador centraliza as operações disponíveis:

- `EncryptAsync<TData>(TData data, object? meta = null, CancellationToken cancellationToken = default)`: serializa e criptografa os dados, retornando `SecureRequestResult<string>`.
- `DecryptAsync<TData>(string encodedEnvelope, CancellationToken cancellationToken = default)`: valida e descriptografa o envelope, retornando `SecureRequestResult<TData>`.

As operações são assíncronas e aceitam `CancellationToken`.

### Configuração

`SecureRequestOptions` concentra as configurações:

| Propriedade | Finalidade |
|---|---|
| `Algorithm` | Algoritmo criptográfico utilizado. |
| `EnvelopeFormat` | Formato do envelope. |
| `EnvelopeAuthentication` | Estratégia de autenticação do envelope. |
| `Keys` | Chaves disponíveis para criptografia e descriptografia. |
| `RequestLifetime` | Tempo de validade da requisição. |
| `AllowedClockSkew` | Tolerância para diferenças entre relógios. |
| `RequireReplayProtection` | Define se a proteção contra repetição é obrigatória. |
| `IncludeKeyId` | Define se o identificador da chave será incluído no envelope. |

### Provedores e armazenamento

- `ISecureRequestAlgorithm`: contrato para implementação de algoritmos criptográficos.
- `IReplayProtectionStore`: contrato para consumo atômico de identificadores de requisição.
- `InMemoryReplayProtectionStore`: implementação em memória fornecida pela biblioteca.

## Testes

Os testes .NET ficam em:

`src/dotnet/SecureRequest/SecureRequest.Tests/`

Execute a suíte com:

```bash
dotnet test src/dotnet/SecureRequest/SecureRequest.Tests/SecureRequest.Tests.csproj
```

Para compilar a biblioteca:

```bash
dotnet build src/dotnet/SecureRequest/SecureRequest/SecureRequest.csproj
```

## Segurança

- Utilize HTTPS em todas as comunicações.
- Armazene chaves fora do código-fonte.
- Não reutilize nonces com a mesma chave AES-GCM.
- Não trate metadados fornecidos pelo cliente como prova de identidade.
- Utilize armazenamento compartilhado e atômico para replay protection em ambientes distribuídos.
- Não considere a criptografia da requisição um substituto para autenticação e autorização da aplicação.

Leia também:

- [Visão geral da arquitetura](../architecture/overview.md)
- [Modelo de segurança](../architecture/security-model.md)
- [Lifecycle and Dependency Injection](../architecture/lifecycle-and-dependency-injection.md)
- [Especificação do protocolo](../protocol/specification-v1.md)