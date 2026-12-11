
# Exemplo .NET

O exemplo Console demonstra o fluxo básico da biblioteca .NET: configurar o processador, criptografar um objeto, descriptografar o envelope e verificar a rejeição de uma mensagem repetida.

## Estrutura esperada

```text
examples/
└── dotnet/
    └── SecureRequest.Example/
        ├── SecureRequest.Example.csproj
        └── Program.cs
```

## Requisitos

- SDK .NET 10.
- Projeto Core em `src/dotnet/SecureRequest/SecureRequest.csproj`.

## Referência ao Core

O projeto de exemplo deve referenciar a biblioteca diretamente:

```xml
<ItemGroup>
  <ProjectReference Include="../../../src/dotnet/SecureRequest/SecureRequest.csproj" />
</ItemGroup>
```

## Fluxo demonstrado

1. Configurar AES-256-GCM.
2. Configurar uma chave fictícia e seu `keyId`.
3. Configurar `RequestLifetime`, `AllowedClockSkew` e replay protection.
4. Criar uma instância de `SecureRequestProcessor`.
5. Chamar `EncryptAsync` com um objeto de aplicação e metadados opcionais.
6. Receber o envelope codificado.
7. Chamar `DecryptAsync<TData>` e recuperar os dados.
8. Enviar novamente o mesmo envelope e verificar `ReplayDetected`.

## API

A API utiliza uma classe principal para os dois sentidos:

```csharp
var processor = new SecureRequestProcessor(
    options,
    replayStore: replayStore);

var encrypted = await processor.EncryptAsync(request, metadata);
var decrypted = await processor.DecryptAsync<ExampleRequest>(
    encrypted.Data!);
```

O exemplo deve verificar `IsSuccess` antes de utilizar `Data` e tratar `ErrorCode`/`ErrorMessage` quando houver falha.

## Proteção contra replay

Um armazenamento em memória é apropriado apenas para demonstração local. Em produção distribuída, todas as instâncias receptoras devem utilizar um armazenamento compartilhado com operação atômica.

## Executar

Na raiz do repositório:

```bash
dotnet run --project examples/dotnet/SecureRequest.Example
```

> O exemplo Console deve conter os arquivos `SecureRequest.Example.csproj` e `Program.cs`. Confira a presença desses arquivos no checkout de código antes de executar.
