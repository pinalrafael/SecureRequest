# Visão da arquitetura

SecureRequest é uma biblioteca de protocolo independente de framework HTTP. Seu objetivo é permitir que diferentes aplicações e linguagens protejam e validem mensagens segundo um contrato compartilhado.

A arquitetura separa as regras do protocolo das implementações criptográficas, do armazenamento de proteção contra replay e das integrações com frameworks e aplicações.

## Organização em camadas

1. **Protocolo:** define payload, envelope, serialização, autenticação, timestamps e regras de validação.
2. **Criptografia:** implementa os provedores criptográficos e valida os requisitos próprios de cada algoritmo.
3. **Core:** coordena configuração, seleção de chave, serialização, criptografia, descriptografia e validações.
4. **Proteção contra replay:** abstrai o armazenamento atômico dos identificadores de requisições já consumidos.
5. **Integrações:** adaptadores HTTP, middleware e filtros podem ser desenvolvidos separadamente do Core.
6. **Implementações por linguagem:** reproduzem o mesmo contrato em .NET, Java, Objective-C, PHP e JavaScript.

## Organização do repositório

- `src/`: código-fonte das bibliotecas, separado por linguagem.
- `tests/`: testes por implementação, cenários de segurança e interoperabilidade.
- `examples/`: aplicações de demonstração.
- `docs/`: especificações e documentação.

Não existe uma pasta separada `implementations`; o código de cada implementação fica em `src/`.

## Arquitetura .NET

A implementação .NET utiliza uma classe principal:

- `SecureRequestProcessor`: API genérica para criptografar e descriptografar mensagens.
- `SecureRequestOptions`: configuração compartilhada do processador.
- `ISecureRequestAlgorithm`: contrato para provedores criptográficos.
- `IReplayProtectionStore`: contrato para armazenamento de proteção contra replay.
- `SecureRequestResult<T>`: resultado tipado das operações.

Não há classes ou opções distintas para cliente e servidor.

O mesmo processador oferece `EncryptAsync` e `DecryptAsync`. As instâncias utilizadas em cada aplicação recebem configurações compatíveis com suas responsabilidades.

### Ciclo de vida do processador

`SecureRequestProcessor` foi projetado para ser reutilizado em múltiplas operações.

Quando a proteção contra replay está habilitada e nenhum `IReplayProtectionStore` é fornecido, o processador cria automaticamente uma instância de `InMemoryReplayProtectionStore`.

Essa implementação oferece proteção atômica dentro da própria instância e do processo atual.

Para aplicações que utilizam esse armazenamento automático, recomenda-se manter uma única instância compartilhada do processador, normalmente registrada como Singleton em aplicações que utilizam Dependency Injection.

Em ambientes distribuídos, com múltiplos processos ou servidores, é necessário fornecer uma implementação de `IReplayProtectionStore` que utilize armazenamento compartilhado e operações atômicas.

Consulte [Lifecycle and Dependency Injection](lifecycle-and-dependency-injection.md).

### Independência de framework

O Core não deve depender de ASP.NET Core.

Isso permite seu uso em aplicações:

- Console.
- WPF.
- WinForms.
- Serviços.
- .NET MAUI.
- ASP.NET Core.
- Outros hosts compatíveis com .NET.

Integrações específicas de ASP.NET Core devem permanecer em projeto separado, sem introduzir dependências de framework HTTP na biblioteca principal.

## Interoperabilidade

A compatibilidade entre linguagens depende dos bytes exatos produzidos em cada etapa:

- Serialização JSON.
- Codificação UTF-8.
- Codificação Base64 e Base64URL.
- Construção dos dados autenticados adicionais (AAD).
- Geração e interpretação de nonce.
- Ciphertext.
- Tag de autenticação.

Diferenças aparentemente pequenas, como ordenação de componentes, representação de timestamps, codificação de caracteres ou tratamento de padding, podem causar incompatibilidade entre implementações.

Os vetores de teste compartilhados são parte essencial do projeto e devem validar os resultados binários de cada etapa, não apenas o sucesso da descriptografia.

## Segurança e responsabilidades

SecureRequest protege a integridade e a confidencialidade das mensagens conforme o algoritmo e a configuração utilizados.

Entretanto, a biblioteca não substitui os mecanismos de segurança da aplicação.

As responsabilidades devem permanecer separadas:

- O transporte deve utilizar HTTPS.
- A aplicação deve controlar autenticação e autorização.
- O gerenciamento e a rotação de chaves devem ser realizados de forma segura.
- A proteção contra replay deve utilizar armazenamento compatível com o ambiente de execução.
- Metadados fornecidos pelo cliente não devem ser considerados prova de identidade.
- Regras de idempotência e tratamento de repetição de operações de negócio permanecem sob responsabilidade da aplicação.

## Documentação relacionada

- [Modelo de segurança](security-model.md)
- [Ciclo de vida e Dependency Injection](lifecycle-and-dependency-injection.md)
- [Referência da API .NET](dotnet-api-reference.md)
- [Especificação do protocolo v1](../protocol/specification-v1.md)