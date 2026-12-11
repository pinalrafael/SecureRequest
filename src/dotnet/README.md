
# Implementação .NET

A implementação .NET do SecureRequest fica em `src/dotnet/SecureRequest/`.

O Core deve permanecer independente de ASP.NET Core, permitindo integração em aplicações Console, WPF, WinForms, serviços, MAUI e outros hosts .NET. Adaptadores de ASP.NET Core, quando criados, devem ficar em projetos separados.

## API central

A API utiliza:
- `SecureRequestProcessor`: processador único para operações genéricas de criptografia e descriptografia.
- `SecureRequestOptions`: configuração compartilhada.
- `ISecureRequestAlgorithm`: abstração para algoritmo criptográfico.
- `IReplayProtectionStore`: abstração para armazenamento de replay.
- `SecureRequestResult<T>`: resultado tipado.

Não criar classes separadas de cliente e servidor nem opções distintas para cada lado. O mesmo processador disponibiliza:

```csharp
ValueTask<SecureRequestResult<string>> EncryptAsync<TData>(
    TData data,
    object? meta = null,
    CancellationToken cancellationToken = default);

ValueTask<SecureRequestResult<TData>> DecryptAsync<TData>(
    string encodedEnvelope,
    CancellationToken cancellationToken = default);
```

## Configuração

`SecureRequestOptions` reúne:
- algoritmo;
- formato do envelope;
- mecanismo de autenticação;
- lista de chaves;
- tempo de vida da requisição;
- tolerância de relógio;
- exigência de replay protection;
- inclusão do `keyId` externo.

O algoritmo é definido localmente e não é informado no envelope.

## Algoritmos

O perfil inicial utiliza AES-256-GCM. Provedores personalizados implementam `ISecureRequestAlgorithm` e declaram os nomes dos componentes que produzem e consomem.

Os requisitos de tamanho de chave, nonce e tag pertencem a cada algoritmo. Não imponha limites criptográficos globais que invalidem provedores legítimos.

## Replay protection

`IReplayProtectionStore` deve oferecer consumo atômico de `requestId`. A implementação em memória serve para testes e demonstrações locais, não para implantação distribuída.

## Testes

A suíte de testes está organizada em:

`src/dotnet/SecureRequest/SecureRequest.Tests/`

Execute:

```bash
dotnet test src/dotnet/SecureRequest/SecureRequest.Tests/SecureRequest.Tests.csproj
```

## Exemplo

Consulte `examples/dotnet/README.md` para o fluxo Console demonstrativo.
