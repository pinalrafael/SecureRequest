
# Visão da arquitetura

SecureRequest é uma biblioteca de protocolo independente de framework HTTP. Seu objetivo é permitir que diferentes aplicações e linguagens protejam e validem mensagens segundo o mesmo contrato.

## Organização em camadas

1. **Protocolo:** define payload, envelope, serialização, autenticação, timestamps e regras de validação.
2. **Criptografia:** implementa os provedores criptográficos e valida os requisitos próprios de cada algoritmo.
3. **Core:** coordena configuração, seleção de chave, serialização, criptografia, descriptografia e validações.
4. **Proteção contra replay:** abstrai o armazenamento atômico dos identificadores já consumidos.
5. **Integrações:** adaptadores HTTP, middleware e filtros podem ser desenvolvidos separadamente do Core.
6. **Implementações por linguagem:** reproduzem o mesmo contrato em .NET, Java, Objective-C, PHP e JavaScript.

## Organização do repositório

- `src/`: código-fonte das bibliotecas, separado por linguagem.
- `tests/`: testes por implementação, cenários, segurança e interoperabilidade.
- `examples/`: aplicações de demonstração.
- `docs/`: especificação e documentação.

Não existe uma pasta separada `implementations`; o código de cada implementação fica em `src/`.

## Arquitetura .NET

A implementação .NET utiliza uma classe principal:

- `SecureRequestProcessor`: API genérica para criptografar e descriptografar mensagens.
- `SecureRequestOptions`: configuração compartilhada do processador.
- `ISecureRequestAlgorithm`: contrato para provedores criptográficos.
- `IReplayProtectionStore`: contrato para armazenamento de proteção contra replay.
- `SecureRequestResult<T>`: resultado tipado das operações.

Não há classes ou opções distintas para cliente e servidor. O mesmo processador oferece `EncryptAsync` e `DecryptAsync`; as instâncias usadas em cada aplicação recebem configurações compatíveis com suas responsabilidades.

O Core não deve depender de ASP.NET Core. Isso permite seu uso em aplicações Console, WPF, WinForms, serviços, MAUI e outros hosts .NET. Integrações específicas de ASP.NET Core devem permanecer em projeto separado.

## Interoperabilidade

A compatibilidade entre linguagens depende dos bytes exatos produzidos em cada etapa: JSON, UTF-8, Base64URL, AAD, nonce, ciphertext e tag. Os vetores de teste compartilhados são parte essencial do projeto.
